using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Newtonsoft.Json.Linq;
using static OpenCampus.DIY.AvatarGeometry;

namespace OpenCampus.DIY
{
    /// <summary>Source-space measurements and VRM metadata. Contains no image data or scene objects.</summary>
    public sealed class AvatarImportReport
    {
        public string Error { get; internal set; } = "";
        public string Warning => string.Join(" ", warnings);
        public string Format { get; private set; } = "glTF 2.0";
        public int TriangleCount { get; internal set; }
        public float SourceHeight { get; internal set; }
        public float SourceFloor { get; internal set; }
        public bool HasSkin { get; internal set; }
        public IReadOnlyList<SpringJoint> Springs => springs;
        public int ExpressionBindingCount => Bindings.Count;

        // VRM 0.x defines chains by root, VRM 1.0 lists every joint explicitly.
        public readonly struct SpringJoint
        {
            public readonly int Group, Node, Center;
            public readonly float Stiffness, DragForce, HitRadius, GravityPower;
            public readonly Vector3 GravityDirection;

            internal SpringJoint(int group, int node, int center, JObject joint, bool legacy)
            {
                Group = group;
                Node = node;
                Center = center;
                Stiffness = Parameter(joint[legacy ? "stiffiness" : "stiffness"], 1f);
                DragForce = Parameter(joint["dragForce"], 0.4f);
                HitRadius = Parameter(joint["hitRadius"], 0f);
                GravityPower = Parameter(joint["gravityPower"], 0f);
                GravityDirection = -Vector3.UnitY;
                JToken dir = joint["gravityDir"];
                if (!IsNull(dir))
                {
                    if (legacy)
                        GravityDirection = new Vector3(Number(dir["x"], "gravity x"), Number(dir["y"], "gravity y"), Number(dir["z"], "gravity z"));
                    else if (dir is JArray xyz && xyz.Count == 3)
                        GravityDirection = new Vector3(Number(xyz[0], "gravity x"), Number(xyz[1], "gravity y"), Number(xyz[2], "gravity z"));
                    else throw new InvalidDataException("Invalid spring gravity direction.");
                }
                if (DragForce > 1f) throw new InvalidDataException("Invalid spring drag.");
            }

            static float Parameter(JToken token, float fallback)
            {
                float value = IsNull(token) ? fallback : Number(token, "spring parameter");
                return value >= 0 ? value : throw new InvalidDataException("Negative spring parameter.");
            }
        }

        internal readonly Dictionary<string, int> Bones = new Dictionary<string, int>(StringComparer.Ordinal);
        internal readonly List<(string preset, int node, int index, float weight, bool binary, bool blockBlink)> Bindings = new();
        readonly List<SpringJoint> springs = new();
        readonly List<string> warnings = new();

        internal void Warn(string message)
        {
            if (!warnings.Contains(message)) warnings.Add(message);
        }

        internal void ReadMetadata(JObject doc, Matrix4x4[] world, bool[] active, List<int>[] instances, int[] morphCounts)
        {
            var extensions = doc["extensions"];
            var vrm0 = extensions?["VRM"];
            var vrm1 = extensions?["VRMC_vrm"];
            if (vrm0 != null && vrm1 != null) throw new InvalidDataException("Conflicting VRM versions.");
            int Node(JToken value)
            {
                int id = Integer(value, "VRM node", active.Length);
                return active[id] ? id : throw new InvalidDataException("VRM node outside the selected scene.");
            }

            var assigned = new HashSet<int>();
            void Bone(string key, JToken entry)
            {
                int index = Node(entry["node"]);
                if (string.IsNullOrWhiteSpace(key) || !Bones.TryAdd(key, index) || !assigned.Add(index))
                    throw new InvalidDataException("Invalid or duplicate humanoid bone.");
            }

            void Expression(string name, JToken expression, bool legacy)
            {
                bool binary = (bool?)expression["isBinary"] ?? false;
                bool block = (string)expression["overrideBlink"] is "block" or "blend";
                if (Entries(expression["materialValues"]).Count != 0 || Entries(expression["materialColorBinds"]).Count != 0 ||
                    Entries(expression["textureTransformBinds"]).Count != 0)
                    Warn("Only morph expressions are mapped. Material animation is omitted.");
                foreach (var bind in Entries(expression[legacy ? "binds" : "morphTargetBinds"]))
                {
                    float weight = Number(bind["weight"], "morph weight") / (legacy ? 100f : 1f);
                    if (weight < 0f || weight > 1f) throw new InvalidDataException("Invalid VRM morph weight.");
                    void Add(int node)
                    {
                        int mesh = Integer(doc["nodes"][node]["mesh"], "morph mesh", morphCounts.Length);
                        int index = Integer(bind["index"], "morph target", morphCounts[mesh]);
                        if (Bindings.Count >= 4096) throw new InvalidDataException("Too many VRM morph bindings.");
                        Bindings.Add((name, node, index, weight, binary, block));
                    }
                    if (legacy)
                    {
                        int mesh = Integer(bind["mesh"], "VRM blend shape mesh", instances.Length);
                        if (instances[mesh].Count == 0) throw new InvalidDataException("Missing VRM mesh instance.");
                        foreach (int node in instances[mesh]) Add(node);
                    }
                    else Add(Node(bind["node"]));
                }
            }

            if (vrm0 != null)
            {
                Format = "VRM 0.x";
                foreach (var entry in Rows(vrm0["humanoid"]?["humanBones"], "VRM bones"))
                    Bone(entry["bone"]?.Type == JTokenType.String ? (string)entry["bone"] : null, entry);
                foreach (var item in Entries(vrm0["blendShapeMaster"]?["blendShapeGroups"]))
                {
                    string preset = (string)item["presetName"] ?? (string)item["name"];
                    Expression(preset?.ToLowerInvariant() switch
                    {
                        "joy" => "happy", "sorrow" => "sad", "fun" => "relaxed",
                        "blink_l" => "blinkLeft", "blink_r" => "blinkRight", "a" => "aa",
                        "i" => "ih", "u" => "ou", "e" => "ee", "o" => "oh",
                        "lookleft" => "lookLeft", "lookright" => "lookRight",
                        "lookup" => "lookUp", "lookdown" => "lookDown",
                        _ => preset?.ToLowerInvariant()
                    }, item, true);
                }
                if (vrm0["materialProperties"] != null) Warn("VRM 0.x shader properties use the glTF material fallback.");
            }
            else if (vrm1 != null)
            {
                if ((string)vrm1["specVersion"] != "1.0" || vrm1["humanoid"]?["humanBones"] is not JObject bones)
                    throw new InvalidDataException("Expected VRMC_vrm 1.0 humanoid metadata.");
                Format = "VRM 1.0";
                foreach (var entry in bones) Bone(entry.Key, entry.Value);
                var presets = vrm1["expressions"]?["preset"];
                if (presets != null)
                {
                    if (presets is not JObject expressions) throw new InvalidDataException("Invalid VRM expressions.");
                    foreach (var entry in expressions) Expression(entry.Key, entry.Value, false);
                }
            }

            if (vrm0 != null || vrm1 != null)
            {
                if (!Bones.TryGetValue("hips", out int hips) || !Bones.TryGetValue("head", out int head) ||
                    world[head].Translation.Y <= world[hips].Translation.Y)
                    throw new InvalidDataException("Expected a standing VRM skeleton with head above hips.");
                foreach (string bone in new[] { "leftUpperArm", "rightUpperArm", "leftUpperLeg", "rightUpperLeg" })
                    if (!Bones.ContainsKey(bone)) Warn("Incomplete humanoid limbs. Some sockets may use fallback positions.");
            }
            if (!HasSkin) Warn("Static mesh. Using the glTF facing convention and fallback locomotion.");

            bool legacySpring = vrm0 != null;
            var groups = legacySpring ? vrm0["secondaryAnimation"]?["boneGroups"] : extensions?["VRMC_springBone"]?["springs"];
            int number = 0;
            foreach (var group in Entries(groups))
            {
                var center = group["center"];
                int anchor = IsNull(center) || (legacySpring && (int)center == -1) ? -1 : Node(center);
                JArray items = legacySpring ? Entries(group["bones"]) : Rows(group["joints"], "spring joints");
                foreach (var item in items)
                {
                    int joint = Node(legacySpring ? item : item["node"]);
                    springs.Add(new SpringJoint(number, joint, anchor, (JObject)(legacySpring ? group : item), legacySpring));
                }
                number++;
            }
            if (springs.Count > 0) Warn("Spring settings retained without secondary motion simulation.");
        }

        static bool IsNull(JToken token) => token == null || token.Type == JTokenType.Null;

        static JArray Entries(JToken rows) =>
            IsNull(rows) ? new JArray() : rows as JArray ?? throw new InvalidDataException("Expected a VRM array.");
    }
}
