// Run with -batchmode -executeMethod AvatarImportAudit.Check -avatarFixtures <generated directory>.
// The async entry point exits explicitly after all glTFast jobs have completed.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GLTFast;
using OpenCampus.DIY;
using OpenCampus.Embodiment;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AvatarImportAudit
{
    const float Height = 1.6f;

    public static async void Check()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run the audit in batch mode.");
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-avatarFixtures");
            Require(arg >= 0 && arg + 1 < args.Length, "Missing -avatarFixtures.");
            string directory = Path.GetFullPath(args[arg + 1]);
            await CheckValidation(directory);
            foreach (string family in new[] { "vrm0", "vrm1", "mixamo", "rigify" })
            {
                string extension = family.StartsWith("vrm", StringComparison.Ordinal) ? "vrm" : "glb";
                for (int variant = 0; variant < 2; variant++)
                    await CheckRig(Path.Combine(directory, $"{family}_{variant}.{extension}"), family);
            }
            Debug.Log("AvatarImportAudit passed.");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static async Task CheckValidation(string directory)
    {
        var config = DiyConfig.LoadFromResources();
        using var loader = new DiyGlbLoader(config, new UninterruptedDeferAgent());
        Require(!DiyGlbLoader.TryValidateAvatar(null, out _), "Accepted null bytes.");
        string[] invalid = Directory.GetFiles(Path.Combine(directory, "reject"), "*.glb");
        Require(invalid.Length >= 26, "Missing malformed fixtures.");
        foreach (string file in invalid)
        {
            Require(!DiyGlbLoader.TryValidateAvatar(File.ReadAllBytes(file), out var report) &&
                    !string.IsNullOrWhiteSpace(report.Error), $"Missing generation error for {file}.");
            try
            {
                await loader.LoadGlbFileAsync(file, null, Height, 65000, true, expectAvatar: true);
                throw new Exception($"Manual import accepted {file}.");
            }
            catch (InvalidDataException) { }
        }

        var scan = new DiyValidator(config, Path.Combine(directory, "manual")).ScanAll();
        Require(scan.Avatars.Count == 2 && scan.InvalidReports.Count == 0, "Unexpected static package scan.");
        loader.ApplyScanYawOffsets(scan);
        foreach (var package in scan.AllReports)
        {
            bool pole = package.packageSlug == "pole";
            byte[] bytes = File.ReadAllBytes(package.glbAbsolutePath);
            Require(DiyGlbLoader.TryValidateAvatar(bytes, out _) == !pole, "Incorrect strict pole policy.");
            Require(package.importWarning.Contains("1 zero-area") == pole, "Incorrect pole diagnostic.");
            var root = await loader.LoadGlbFileAsync(package.glbAbsolutePath, null, Height, 65000, true, expectAvatar: true);
            var rig = root.GetComponent<ImportedAvatarRig>();
            Require(!rig.Report.HasSkin && !rig.HasExpressions && Mathf.Approximately(rig.YawDegrees, 180f),
                    "Expected static mesh fallback.");
        }

        var face = await loader.LoadGlbFileAsync(Path.Combine(directory, "manual", "binary.vrm"), null, Height, 65000, true, expectAvatar: true);
        var driver = face.GetComponent<ImportedAvatarRig>();
        var renderer = face.GetComponentInChildren<SkinnedMeshRenderer>();
        foreach (var (preset, blink, expected) in new[] { ("neutral", .5f, 0f), ("neutral", .51f, 1f),
                                                         ("happy", 1f, 0f), ("angry", 1f, 0f) })
        {
            driver.ApplyExpression(preset, blink);
            Require(renderer.GetBlendShapeWeight(3) == expected, "Incorrect binary blink or override.");
        }
    }

    static async Task CheckRig(string path, string family)
    {
        byte[] bytes = File.ReadAllBytes(path);
        Require(DiyGlbLoader.TryValidateAvatar(bytes, out var preflight), preflight.Error);
        Require(!DiyGlbLoader.TryValidateAvatar(bytes, out _, preflight.TriangleCount - 1), "Budget bypass.");
        var actor = new GameObject("AuditActor");
        var visual = new GameObject("Visual").transform;
        visual.SetParent(actor.transform, false);
        var mesh = new Mesh();
        try
        {
            using var loader = new DiyGlbLoader(null, new UninterruptedDeferAgent());
            var root = await loader.LoadGlbFileAsync(path, visual, Height, 65000, true, expectAvatar: true);
            var rig = root.GetComponent<ImportedAvatarRig>();
            var bones = UniversalRigMapper.TryDetect(root.transform);
            Require(bones.IsRecognizedHumanoid && bones.MatchedBoneCount == 18, $"Incomplete bone map in {path}.");
            Vector3 across = bones.LeftUpperArm.position - bones.RightUpperArm.position;
            Require(across.x > 0f && Mathf.Abs(across.z) < .001f, "Incorrect heading.");
            CheckArm(bones.LeftUpperArm, bones.LeftLowerArm);
            CheckArm(bones.RightUpperArm, bones.RightLowerArm);

            var renderer = root.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.BakeMesh(mesh, useScale: false);
            var t = renderer.transform;
            float[] y = mesh.vertices.Select(p => (t.rotation * p + t.position).y).ToArray();
            Require(Mathf.Abs(y.Min()) < .002f && Mathf.Abs(y.Max() - Height) < .002f,
                $"Incorrect height or floor in {Path.GetFileName(path)}: min={y.Min():F6} max={y.Max():F6} pos={t.position} scale={t.lossyScale}.");
            Require(UniversalRigMapper.SynthesizeSocketsIfMissing(root.transform, bones, Height) == 6 &&
                    UniversalRigMapper.SynthesizeSocketsIfMissing(root.transform, bones, Height) == 0,
                    "Wrong or duplicate sockets.");

            int springs = family == "vrm0" ? 1 : family == "vrm1" ? 2 : 0;
            Require(rig.Report.Springs.Count == springs && rig.HasExpressions == (springs > 0), "VRM metadata mismatch.");
            if (rig.HasExpressions)
            {
                Require(Mathf.Approximately(rig.Report.Springs[0].Stiffness, .7f), "Incorrect spring stiffness.");
                var moods = new[] { NaiwaExpressionMood.BellyLaugh, NaiwaExpressionMood.PuffedAngry, NaiwaExpressionMood.ShockPanic };
                for (int i = 0; i < moods.Length; i++)
                {
                    rig.ApplyExpression(moods[i], .65f);
                    for (int j = 0; j < 4; j++)
                        Require(Mathf.Abs(renderer.GetBlendShapeWeight(j) - (j == i ? .8f : j == 3 ? .65f : 0f)) < .001f,
                                "Incorrect mood or blink.");
                }
                rig.ApplyExpression(NaiwaExpressionMood.Neutral, 0f);
                for (int j = 0; j < 4; j++) Require(renderer.GetBlendShapeWeight(j) == 0f, "Morph did not reset.");
            }

            var locomotion = new CreatureLocomotion3D(actor.transform, visual, LocomotionKind.HumanoidStylized, Height);
            locomotion.BindLoadedHierarchy(root.transform, bones);
            Require(locomotion.IsHumanoidRig && !locomotion.HasTPoseArmRelaxation, "Double arm correction.");
            var nodes = root.GetComponentsInChildren<Transform>(true);
            for (int frame = 0; frame < 120; frame++)
            {
                var pose = new ActorPoseFrame { roomScale = 1f, seated = frame >= 90 ? 1f : 0f,
                                                travel = new Vector3(0, 0, frame < 40 ? 0 : -.04f) };
                locomotion.Step(in pose, 1f / 60);
                Require(nodes.All(n => float.IsFinite(n.position.sqrMagnitude)), "Non-finite pose.");
            }
            Debug.Log($"{Path.GetFileName(path)} · {preflight.TriangleCount} tris · yaw {rig.YawDegrees:F1} · Y {y.Min():F6} to {y.Max():F6}");
        }
        finally
        {
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(actor);
        }
    }

    static void CheckArm(Transform shoulder, Transform elbow)
    {
        Vector3 d = elbow.position - shoulder.position;
        float angle = Mathf.Atan2(-d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg;
        Require(Mathf.Abs(angle - 58f) < .1f, "Incorrect rest pose.");
    }

    static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
