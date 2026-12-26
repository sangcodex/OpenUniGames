// Module responsibility: Curved 3D vinyl facial expression overlay and procedural anti-aliased RGBA expression textures for the Naiwa family.
// Adjacent modules: EmbodiedActor owns overlay lifetime and drives SetMood per frame; ActorSockets supplies calibrated Face socket geometry.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Attaches a bounds-calibrated curved ellipsoidal expression patch to a Naiwa family character's
    /// <see cref="SocketSlot.Face"/> socket and switches between cached 256x256 anti-aliased RGBA
    /// mood sheets matched to each family member's vinyl skin tone.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var root = new GameObject("NaiwaTestRoot");
    /// var sockets = new ActorSockets(root.transform, 0.72f);
    /// using var overlay = new NaiwaExpressionOverlay("naiwa.naidan", sockets, layer: 0);
    /// overlay.SetMood(NaiwaExpressionMood.WinkTongue);
    /// Debug.Log($"{overlay.CurrentMood}, visible={overlay.IsOverlayVisible}");
    /// </code>
    /// </example>
    public sealed class NaiwaExpressionOverlay : IDisposable
    {
        const int TextureResolution = 256;
        const int PatchCols = 14;
        const int PatchRows = 10;
        const string OverlayShaderResource = "NaiwaFaceOverlay";
        const string OverlayShaderName = "OpenCampus/NaiwaFaceOverlay";

        readonly struct SkinPalette
        {
            internal readonly string Key;
            internal readonly Color32 BaseSkin;
            internal readonly Color32 Blush;

            internal SkinPalette(string key, Color32 baseSkin, Color32 blush)
            {
                Key = key;
                BaseSkin = baseSkin;
                Blush = blush;
            }
        }

        readonly struct PatchCalibration
        {
            internal readonly float HalfWidth;
            internal readonly float HalfHeight;
            internal readonly float OffsetY;
            internal readonly float OffsetZ;
            internal readonly float CurveZ;
            internal readonly float TopSlopeZ;

            internal PatchCalibration(
                float halfWidth,
                float halfHeight,
                float offsetY,
                float offsetZ,
                float curveZ,
                float topSlopeZ)
            {
                HalfWidth = halfWidth;
                HalfHeight = halfHeight;
                OffsetY = offsetY;
                OffsetZ = offsetZ;
                CurveZ = curveZ;
                TopSlopeZ = topSlopeZ;
            }
        }

        readonly struct TextureCacheKey : IEquatable<TextureCacheKey>
        {
            internal readonly string PaletteKey;
            internal readonly NaiwaExpressionMood Mood;

            internal TextureCacheKey(string paletteKey, NaiwaExpressionMood mood)
            {
                PaletteKey = paletteKey;
                Mood = mood;
            }

            public bool Equals(TextureCacheKey other)
            {
                return Mood == other.Mood &&
                       string.Equals(PaletteKey, other.PaletteKey, StringComparison.Ordinal);
            }

            public override bool Equals(object obj) => obj is TextureCacheKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = PaletteKey != null ? StringComparer.Ordinal.GetHashCode(PaletteKey) : 0;
                    return (hash * 397) ^ (int)Mood;
                }
            }
        }

        static readonly Dictionary<TextureCacheKey, Texture2D> TextureCache =
            new Dictionary<TextureCacheKey, Texture2D>();

        static Shader _cachedShader;

        readonly SkinPalette _palette;
        readonly GameObject _patchObject;
        readonly Mesh _patchMesh;
        readonly Material _patchMaterial;
        readonly MeshRenderer _patchRenderer;
        NaiwaExpressionMood _currentMood = NaiwaExpressionMood.Neutral;
        bool _disposed;

        public NaiwaExpressionMood CurrentMood => _currentMood;
        public bool IsOverlayVisible => !_disposed && _patchRenderer != null && _patchRenderer.enabled;
        public Mesh PatchMesh => _patchMesh;

        public static bool SupportsActor(string actorId)
        {
            return !string.IsNullOrWhiteSpace(actorId) &&
                   actorId.Trim().StartsWith("naiwa.", StringComparison.OrdinalIgnoreCase);
        }

        public NaiwaExpressionOverlay(string actorId, ActorSockets sockets, int layer = 0)
        {
            if (sockets == null)
            {
                throw new ArgumentNullException(nameof(sockets));
            }

            string normalizedId = (actorId ?? string.Empty).Trim().ToLowerInvariant();
            _palette = ResolveSkinPalette(normalizedId);

            Transform faceSocket = sockets.GetSocket(SocketSlot.Face);
            PatchCalibration calibration = ResolveCalibration(normalizedId, sockets, faceSocket);
            _patchMesh = BuildCurvedFacePatchMesh(calibration);

            Shader shader = LoadOverlayShader();
            _patchMaterial = new Material(shader)
            {
                name = $"NaiwaExpressionOverlayMat_{_palette.Key}"
            };
            if (_patchMaterial.HasProperty("_Color"))
            {
                _patchMaterial.SetColor("_Color", Color.white);
            }
            if (_patchMaterial.HasProperty("_Opacity"))
            {
                _patchMaterial.SetFloat("_Opacity", 1f);
            }

            _patchObject = new GameObject("NaiwaExpressionOverlay");
            _patchObject.layer = layer;
            Transform patchTransform = _patchObject.transform;
            patchTransform.SetParent(faceSocket, worldPositionStays: false);
            Vector3 modelScale = sockets.ModelRoot != null ? sockets.ModelRoot.lossyScale : Vector3.one;
            Vector3 socketScale = faceSocket != null ? faceSocket.lossyScale : Vector3.one;
            Vector3 relativeScale = new Vector3(
                Mathf.Abs(socketScale.x) > 1e-4f ? modelScale.x / socketScale.x : 1f,
                Mathf.Abs(socketScale.y) > 1e-4f ? modelScale.y / socketScale.y : 1f,
                Mathf.Abs(socketScale.z) > 1e-4f ? modelScale.z / socketScale.z : 1f);
            Quaternion alignedRot = sockets.GetActorAlignedLocalRotation(SocketSlot.Face, Vector3.zero);
            Vector3 modelSpaceOffset = new Vector3(0f, calibration.OffsetY, calibration.OffsetZ);
            patchTransform.localPosition = Vector3.Scale(alignedRot * modelSpaceOffset, relativeScale);
            patchTransform.localRotation = alignedRot;
            patchTransform.localScale = relativeScale;

            var meshFilter = _patchObject.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = _patchMesh;

            _patchRenderer = _patchObject.AddComponent<MeshRenderer>();
            _patchRenderer.sharedMaterial = _patchMaterial;
            _patchRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _patchRenderer.receiveShadows = false;
            _patchRenderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            _patchRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _patchRenderer.enabled = false;
        }

        public void SetMood(NaiwaExpressionMood mood)
        {
            if (_disposed || _patchRenderer == null)
            {
                return;
            }

            _currentMood = mood;
            if (mood == NaiwaExpressionMood.Neutral || !Enum.IsDefined(typeof(NaiwaExpressionMood), mood))
            {
                if (_patchRenderer.enabled)
                {
                    _patchRenderer.enabled = false;
                }
                return;
            }

            Texture2D sheet = GetOrCreateExpressionTexture(_palette, mood);
            if (_patchMaterial != null && _patchMaterial.mainTexture != sheet)
            {
                _patchMaterial.mainTexture = sheet;
            }

            if (!_patchRenderer.enabled)
            {
                _patchRenderer.enabled = true;
            }
        }

        public void SetLayer(int layer)
        {
            if (_disposed || _patchObject == null)
            {
                return;
            }

            _patchObject.layer = layer;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            if (_patchObject != null)
            {
                _patchObject.SetActive(false);
                EmbodimentUnityObject.DestroySafe(_patchObject);
            }

            if (_patchMaterial != null)
            {
                EmbodimentUnityObject.DestroySafe(_patchMaterial);
            }

            if (_patchMesh != null)
            {
                EmbodimentUnityObject.DestroySafe(_patchMesh);
            }
        }

        static SkinPalette ResolveSkinPalette(string normalizedActorId)
        {
            // DIY actors can have any skin tone. Paint only the expression strokes.
            if (!SupportsActor(normalizedActorId))
                return new SkinPalette("diy", new Color32(0, 0, 0, 0), new Color32(242, 130, 116, 215));

            if (string.Equals(normalizedActorId, "naiwa.naifen", StringComparison.Ordinal))
            {
                return new SkinPalette(
                    "naifen",
                    new Color32(0xF1, 0xA8, 0xB8, 0xFF),
                    new Color32(0xE3, 0x68, 0x85, 0xFF));
            }

            if (string.Equals(normalizedActorId, "naiwa.naidan", StringComparison.Ordinal))
            {
                return new SkinPalette(
                    "naidan",
                    new Color32(0xF6, 0xC6, 0x46, 0xFF),
                    new Color32(0xF0, 0x7C, 0x76, 0xFF));
            }

            if (string.Equals(normalizedActorId, "naiwa.youth", StringComparison.Ordinal))
            {
                return new SkinPalette(
                    "youth",
                    new Color32(0xF6, 0xBF, 0x3D, 0xFF),
                    new Color32(0xF0, 0x7C, 0x76, 0xFF));
            }

            return new SkinPalette(
                "golden",
                new Color32(0xF5, 0xBC, 0x3A, 0xFF),
                new Color32(0xEE, 0x7D, 0x72, 0xFF));
        }

        static PatchCalibration ResolveCalibration(string normalizedActorId, ActorSockets sockets, Transform faceSocket)
        {
            float hw = Mathf.Clamp(sockets.HeadHalfWidth, 0.075f, 0.24f);
            float hd = Mathf.Clamp(sockets.HeadHalfDepth, 0.075f, 0.24f);
            float boundsHeight = Mathf.Max(0.2f, sockets.CombinedLocalBounds.size.y);

            // Inspect Socket_Face in model-root space so vertical calibration stays proportional to actor scale.
            float faceYRatio = 0.76f;
            if (sockets.ModelRoot != null && faceSocket != null)
            {
                Vector3 faceLocal = sockets.ModelRoot.InverseTransformPoint(faceSocket.position);
                faceYRatio = Mathf.Clamp01((faceLocal.y - sockets.CombinedLocalBounds.min.y) / boundsHeight);
            }

            if (string.Equals(normalizedActorId, "naiwa.naidan", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.72f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 0.98f, 0.198f),
                    halfHeight: Mathf.Min(hw * 0.60f, 0.132f),
                    offsetY: 0.014f * hScale,
                    offsetZ: -0.010f * hScale,
                    curveZ: hd * 0.36f,
                    topSlopeZ: 0.022f * hScale);
            }

            if (string.Equals(normalizedActorId, "naiwa.youth", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.76f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 1.06f, 0.215f),
                    halfHeight: Mathf.Min(hw * 0.64f, 0.138f),
                    offsetY: 0.012f * hScale,
                    offsetZ: -0.014f * hScale,
                    curveZ: hd * 0.38f,
                    topSlopeZ: 0.008f * hScale);
            }

            if (string.Equals(normalizedActorId, "naiwa.naidou", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.62f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 0.82f, 0.165f),
                    halfHeight: Mathf.Min(hw * 0.52f, 0.112f),
                    offsetY: -0.048f * hScale,
                    offsetZ: -0.015f * hScale,
                    curveZ: hd * 0.28f,
                    topSlopeZ: 0.014f * hScale);
            }

            if (string.Equals(normalizedActorId, "naiwa.classic", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.92f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 1.04f, 0.215f),
                    halfHeight: Mathf.Min(hw * 0.64f, 0.142f),
                    offsetY: 0.012f * hScale,
                    offsetZ: -0.012f * hScale,
                    curveZ: hd * 0.36f,
                    topSlopeZ: 0.012f * hScale);
            }

            if (string.Equals(normalizedActorId, "naiwa.naifen", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.92f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 1.04f, 0.215f),
                    halfHeight: Mathf.Min(hw * 0.64f, 0.142f),
                    offsetY: 0.012f * hScale,
                    offsetZ: -0.012f * hScale,
                    curveZ: hd * 0.36f,
                    topSlopeZ: 0.012f * hScale);
            }

            if (string.Equals(normalizedActorId, "naiwa.dapper", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.94f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 0.88f, 0.195f),
                    halfHeight: Mathf.Min(hw * 0.58f, 0.128f),
                    offsetY: -0.014f * hScale,
                    offsetZ: -0.008f * hScale,
                    curveZ: hd * 0.34f,
                    topSlopeZ: 0.008f * hScale);
            }

            if (string.Equals(normalizedActorId, "naiwa.naishu", StringComparison.Ordinal))
            {
                float hScale = Mathf.Clamp(boundsHeight / 0.72f, 0.5f, 1.8f);
                return new PatchCalibration(
                    halfWidth: Mathf.Min(hw * 0.68f, 0.156f),
                    halfHeight: Mathf.Min(hw * 0.44f, 0.100f),
                    offsetY: -0.050f * hScale,
                    offsetZ: -0.013f * hScale,
                    curveZ: hd * 0.28f,
                    topSlopeZ: 0.008f * hScale);
            }

            return new PatchCalibration(
                halfWidth: Mathf.Min(hw * 0.86f, 0.165f),
                halfHeight: Mathf.Min(hw * 0.54f, 0.115f),
                offsetY: 0f,
                offsetZ: -0.011f,
                curveZ: hd * 0.36f,
                topSlopeZ: 0f);
        }

        static Mesh BuildCurvedFacePatchMesh(PatchCalibration cal)
        {
            int stride = PatchCols + 1;
            int vertCount = stride * (PatchRows + 1);
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[PatchCols * PatchRows * 6];

            // OpenCampus actors face local -Z. From a viewer at -Z looking toward +Z,
            // screen left is -X (u = 0), screen right is +X (u = 1), up is +Y (v = 1).
            for (int iy = 0; iy <= PatchRows; iy++)
            {
                float v = (float)iy / PatchRows;
                float ny = v * 2f - 1f;
                float topRamp = Mathf.Max(0f, ny);
                float dTopRampDny = ny > 0f ? 1f : 0f;

                for (int ix = 0; ix <= PatchCols; ix++)
                {
                    float u = (float)ix / PatchCols;
                    float nx = u * 2f - 1f;

                    float x = nx * cal.HalfWidth;
                    float y = ny * cal.HalfHeight;
                    float z = cal.CurveZ * (nx * nx + 0.55f * ny * ny) + cal.TopSlopeZ * topRamp;

                    Vector3 dpDnx = new Vector3(cal.HalfWidth, 0f, 2f * cal.CurveZ * nx);
                    Vector3 dpDny = new Vector3(0f, cal.HalfHeight, 1.10f * cal.CurveZ * ny + cal.TopSlopeZ * dTopRampDny);
                    Vector3 normal = Vector3.Cross(dpDny, dpDnx).normalized;
                    if (Vector3.Dot(normal, Vector3.back) < 0f)
                    {
                        normal = -normal;
                    }

                    int idx = iy * stride + ix;
                    verts[idx] = new Vector3(x, y, z);
                    norms[idx] = normal;
                    uvs[idx] = new Vector2(u, v);
                }
            }

            int triCursor = 0;
            for (int iy = 0; iy < PatchRows; iy++)
            {
                for (int ix = 0; ix < PatchCols; ix++)
                {
                    int i0 = iy * stride + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    EmitOutwardTriangle(tris, ref triCursor, verts, norms, i0, i2, i1);
                    EmitOutwardTriangle(tris, ref triCursor, verts, norms, i1, i2, i3);
                }
            }

            var mesh = new Mesh
            {
                name = "NaiwaExpressionPatchMesh",
                vertices = verts,
                normals = norms,
                uv = uvs,
                triangles = tris
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        static void EmitOutwardTriangle(
            int[] tris,
            ref int cursor,
            Vector3[] verts,
            Vector3[] norms,
            int a,
            int b,
            int c)
        {
            Vector3 expected = norms[a] + norms[b] + norms[c];
            Vector3 actual = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(actual, expected) >= 0f)
            {
                tris[cursor++] = a;
                tris[cursor++] = b;
                tris[cursor++] = c;
            }
            else
            {
                tris[cursor++] = a;
                tris[cursor++] = c;
                tris[cursor++] = b;
            }
        }

        static Shader LoadOverlayShader()
        {
            if (_cachedShader == null)
            {
                _cachedShader = Resources.Load<Shader>(OverlayShaderResource);
                if (_cachedShader == null)
                {
                    _cachedShader = Shader.Find(OverlayShaderName);
                }
                if (_cachedShader == null)
                {
                    _cachedShader = Shader.Find("Sprites/Default");
                }
            }
            return _cachedShader;
        }

        static Texture2D GetOrCreateExpressionTexture(SkinPalette palette, NaiwaExpressionMood mood)
        {
            var key = new TextureCacheKey(palette.Key, mood);
            if (TextureCache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D generated = BuildExpressionTexture(palette, mood);
            TextureCache[key] = generated;
            return generated;
        }

        static Texture2D BuildExpressionTexture(SkinPalette palette, NaiwaExpressionMood mood)
        {
            var canvas = new Color[TextureResolution * TextureResolution];
            Color baseSkin = palette.BaseSkin;
            Color blush = palette.Blush;

            const float aa = 1.35f / TextureResolution;

            // Step 1: Opaque elliptical vinyl skin base with radial feathering over the outer 26% border.
            for (int py = 0; py < TextureResolution; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                float dy = (v - 0.50f) / 0.480f;
                float topLift = (v - 0.50f) * 0.045f;

                for (int px = 0; px < TextureResolution; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float dx = (u - 0.50f) / 0.490f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float maskAlpha = 1f - SmoothStep(0.80f, 1.00f, r);
                    float shade = 1f + topLift - r * r * 0.035f;

                    canvas[py * TextureResolution + px] = new Color(
                        Mathf.Clamp01(baseSkin.r * shade),
                        Mathf.Clamp01(baseSkin.g * shade),
                        Mathf.Clamp01(baseSkin.b * shade),
                        maskAlpha * baseSkin.a);
                }
            }

            // Step 2: Paint crisp anti-aliased expression features inside the opaque inner core.
            switch (mood)
            {
                case NaiwaExpressionMood.SideGlance:
                    PaintSideGlance(canvas, baseSkin, aa);
                    break;
                case NaiwaExpressionMood.BellyLaugh:
                    PaintBellyLaugh(canvas, blush, aa);
                    break;
                case NaiwaExpressionMood.MartialFocus:
                    PaintMartialFocus(canvas, baseSkin, aa);
                    break;
                case NaiwaExpressionMood.ShockPanic:
                    PaintShockPanic(canvas, aa);
                    break;
                case NaiwaExpressionMood.WinkTongue:
                    PaintWinkTongue(canvas, blush, aa);
                    break;
                case NaiwaExpressionMood.PuffedAngry:
                    PaintPuffedAngry(canvas, baseSkin, blush, aa);
                    break;
            }

            // Re-apply outer feather mask so no accent stroke ever leaves a hard rectangular border.
            var pixels = new Color32[canvas.Length];
            for (int py = 0; py < TextureResolution; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                float dy = (v - 0.50f) / 0.480f;
                int row = py * TextureResolution;
                for (int px = 0; px < TextureResolution; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float dx = (u - 0.50f) / 0.490f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edgeMask = 1f - SmoothStep(0.74f, 1.00f, r);

                    Color c = canvas[row + px];
                    c.a = Mathf.Clamp01(c.a * edgeMask);
                    pixels[row + px] = c;
                }
            }

            var tex = new Texture2D(TextureResolution, TextureResolution, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                name = $"NaiwaExpr_{palette.Key}_{mood}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        // Canonical Naiwa palette tokens used across expressions.
        static readonly Color OliveRingColor = new Color32(0x76, 0xA8, 0x5A, 0xFF);
        static readonly Color OliveOutlineColor = new Color32(0x4C, 0x73, 0x38, 0xFF);
        static readonly Color ScleraWhite = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        static readonly Color ScleraLidTint = new Color32(0xE4, 0xEB, 0xE0, 0xFF);
        static readonly Color PupilBlack = new Color32(0x1A, 0x17, 0x15, 0xFF);
        static readonly Color BrowInk = new Color32(0x33, 0x1E, 0x13, 0xFF);
        static readonly Color MouthDark = new Color32(0x3A, 0x1D, 0x14, 0xFF);
        static readonly Color CrimsonMouth = new Color32(0x9E, 0x2B, 0x22, 0xFF);
        static readonly Color LaughTonguePink = new Color32(0xF4, 0x88, 0x82, 0xFF);
        static readonly Color WinkTonguePink = new Color32(0xF4, 0x7A, 0x8D, 0xFF);
        static readonly Color WinkTongueHighlight = new Color32(0xFF, 0xAD, 0xBC, 0xFF);
        static readonly Color WinkTongueOutline = new Color32(0xB8, 0x38, 0x4A, 0xFF);
        static readonly Color SweatBlueFill = new Color32(0x73, 0xCC, 0xF7, 0xFF);
        static readonly Color SweatBlueEdge = new Color32(0x2E, 0x7A, 0xAD, 0xFF);
        static readonly Color AngerRed = new Color32(0xDC, 0x2A, 0x2A, 0xFF);
        static readonly Color AngerHalo = new Color32(0xFF, 0xD2, 0xCE, 0xFF);

        // Mood 1: Calm olive-green-rimmed eyes glancing sideways, flat upper lids, wry side smirk.
        static void PaintSideGlance(Color[] canvas, Color baseSkin, float aa)
        {
            Vector2 leftCenter = new Vector2(0.30f, 0.59f);
            Vector2 rightCenter = new Vector2(0.70f, 0.59f);

            PaintOliveRimmedEye(
                canvas, leftCenter, 0.110f, 0.118f,
                pupilOffset: new Vector2(0.030f, -0.006f), pupilRadius: 0.047f,
                highlightOffset: new Vector2(-0.014f, 0.016f), highlightRadius: 0.015f,
                secondaryHighlight: true, aa: aa);

            PaintOliveRimmedEye(
                canvas, rightCenter, 0.110f, 0.118f,
                pupilOffset: new Vector2(0.030f, -0.006f), pupilRadius: 0.047f,
                highlightOffset: new Vector2(-0.014f, 0.016f), highlightRadius: 0.015f,
                secondaryHighlight: true, aa: aa);

            // Calm flat upper eyelids slicing cleanly across top third of both eyes.
            PaintFlatUpperLid(canvas, leftCenter, 0.125f, lidY: 0.646f, slope: -0.04f, baseSkin, aa);
            PaintFlatUpperLid(canvas, rightCenter, 0.125f, lidY: 0.646f, slope: 0.04f, baseSkin, aa);

            // Subtle relaxed eyebrows above.
            PaintQuadBezierStroke(canvas, new Vector2(0.21f, 0.742f), new Vector2(0.30f, 0.758f), new Vector2(0.39f, 0.742f), 0.011f, BrowInk, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.61f, 0.742f), new Vector2(0.70f, 0.758f), new Vector2(0.79f, 0.742f), 0.011f, BrowInk, aa);

            // Wry side smirk shifted gently toward viewer's right.
            PaintQuadBezierStroke(canvas, new Vector2(0.41f, 0.298f), new Vector2(0.53f, 0.278f), new Vector2(0.63f, 0.336f), 0.014f, MouthDark, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.618f, 0.320f), new Vector2(0.638f, 0.338f), new Vector2(0.642f, 0.354f), 0.008f, MouthDark, aa);
        }

        // Mood 2: Bold ^ ^ laughing eye arches, warm rosy cheeks, wide open crimson mouth with pink tongue.
        static void PaintBellyLaugh(Color[] canvas, Color blush, float aa)
        {
            // Big warm rosy cheek ovals.
            PaintSoftCheekBlush(canvas, new Vector2(0.23f, 0.44f), 0.098f, 0.056f, blush, 0.78f);
            PaintSoftCheekBlush(canvas, new Vector2(0.77f, 0.44f), 0.098f, 0.056f, blush, 0.78f);

            // Joyful ^ ^ closed laughing eye arches.
            PaintQuadBezierStroke(canvas, new Vector2(0.19f, 0.555f), new Vector2(0.305f, 0.735f), new Vector2(0.415f, 0.568f), 0.024f, BrowInk, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.585f, 0.568f), new Vector2(0.695f, 0.735f), new Vector2(0.81f, 0.555f), 0.024f, BrowInk, aa);

            // Raised cheerful brows.
            PaintQuadBezierStroke(canvas, new Vector2(0.22f, 0.745f), new Vector2(0.305f, 0.795f), new Vector2(0.385f, 0.760f), 0.011f, BrowInk, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.615f, 0.760f), new Vector2(0.695f, 0.795f), new Vector2(0.78f, 0.745f), 0.011f, BrowInk, aa);

            // Wide happy open D-shaped crimson mouth with tooth strip and plump pink tongue.
            Color toothWhite = new Color32(0xFF, 0xFC, 0xF4, 0xFF);
            Color tongueGleam = new Color32(0xFF, 0xB8, 0xB2, 0xFF);

            for (int py = 0; py < TextureResolution; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                if (v < 0.14f || v > 0.49f)
                {
                    continue;
                }
                int row = py * TextureResolution;
                for (int px = 0; px < TextureResolution; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    if (u < 0.28f || u > 0.72f)
                    {
                        continue;
                    }

                    float topLipY = 0.418f - 0.08f * (u - 0.50f) * (u - 0.50f);
                    float dTop = v - topLipY;
                    float dBowl = SdEllipse(new Vector2(u - 0.50f, v - 0.415f), 0.175f, 0.215f);
                    float dMouth = Mathf.Max(dTop, dBowl);

                    float outerAlpha = 1f - SmoothStep(-aa, aa, dMouth - 0.014f);
                    if (outerAlpha <= 0.001f)
                    {
                        continue;
                    }

                    float innerAlpha = 1f - SmoothStep(-aa, aa, dMouth);
                    Color mouthCol = MouthDark;
                    if (innerAlpha > 0.001f)
                    {
                        Color inside = CrimsonMouth;
                        // Upper tooth highlight band.
                        float toothMask = 1f - SmoothStep(-aa, aa, (topLipY - 0.036f) - v);
                        inside = Color.Lerp(inside, toothWhite, toothMask * 0.92f);

                        // Plump pink tongue nestled in lower open mouth.
                        float dTongue = SdEllipse(new Vector2(u - 0.50f, v - 0.235f), 0.125f, 0.075f);
                        float tongueMask = 1f - SmoothStep(-aa, aa, dTongue);
                        if (tongueMask > 0.001f)
                        {
                            float dGleam = SdEllipse(new Vector2(u - 0.475f, v - 0.265f), 0.045f, 0.018f);
                            float gleamMask = 1f - SmoothStep(-aa * 2f, aa * 2f, dGleam);
                            Color tCol = Color.Lerp(LaughTonguePink, tongueGleam, gleamMask * 0.65f);
                            inside = Color.Lerp(inside, tCol, tongueMask);
                        }

                        mouthCol = Color.Lerp(MouthDark, inside, innerAlpha);
                    }

                    canvas[row + px] = BlendOverRgb(canvas[row + px], mouthCol, outerAlpha);
                }
            }
        }

        // Mood 3: Slanted determined \ / eyebrows, focused olive-green-rimmed eyes, firm small mouth.
        static void PaintMartialFocus(Color[] canvas, Color baseSkin, float aa)
        {
            Vector2 leftCenter = new Vector2(0.31f, 0.575f);
            Vector2 rightCenter = new Vector2(0.69f, 0.575f);

            PaintOliveRimmedEye(
                canvas, leftCenter, 0.106f, 0.112f,
                pupilOffset: new Vector2(0.006f, 0.000f), pupilRadius: 0.048f,
                highlightOffset: new Vector2(-0.016f, 0.018f), highlightRadius: 0.017f,
                secondaryHighlight: true, aa: aa);

            PaintOliveRimmedEye(
                canvas, rightCenter, 0.106f, 0.112f,
                pupilOffset: new Vector2(-0.006f, 0.000f), pupilRadius: 0.048f,
                highlightOffset: new Vector2(-0.016f, 0.018f), highlightRadius: 0.017f,
                secondaryHighlight: true, aa: aa);

            // Slightly narrowed determined upper lids following inward brow slant.
            PaintFlatUpperLid(canvas, leftCenter, 0.126f, lidY: 0.642f, slope: -0.22f, baseSkin, aa);
            PaintFlatUpperLid(canvas, rightCenter, 0.126f, lidY: 0.642f, slope: 0.22f, baseSkin, aa);

            // Crisp slanted determined eyebrows (\ /).
            PaintSegmentStroke(canvas, new Vector2(0.185f, 0.768f), new Vector2(0.425f, 0.680f), 0.022f, BrowInk, aa);
            PaintSegmentStroke(canvas, new Vector2(0.815f, 0.768f), new Vector2(0.575f, 0.680f), 0.022f, BrowInk, aa);

            // Firm concentrated small mouth and tiny chin determination crease.
            PaintQuadBezierStroke(canvas, new Vector2(0.425f, 0.296f), new Vector2(0.500f, 0.312f), new Vector2(0.575f, 0.296f), 0.015f, MouthDark, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.472f, 0.252f), new Vector2(0.500f, 0.244f), new Vector2(0.528f, 0.252f), 0.007f, new Color(MouthDark.r, MouthDark.g, MouthDark.b, 0.55f), aa);
        }

        // Mood 4: Oversized wide-open eyes with pinprick trembling pupils, anime sweatdrop, tall screaming O mouth.
        static void PaintShockPanic(Color[] canvas, float aa)
        {
            Vector2 leftCenter = new Vector2(0.32f, 0.585f);
            Vector2 rightCenter = new Vector2(0.68f, 0.585f);

            PaintOliveRimmedEye(
                canvas, leftCenter, 0.114f, 0.128f,
                pupilOffset: Vector2.zero, pupilRadius: 0.022f,
                highlightOffset: new Vector2(-0.008f, 0.009f), highlightRadius: 0.008f,
                secondaryHighlight: false, aa: aa);

            PaintOliveRimmedEye(
                canvas, rightCenter, 0.114f, 0.128f,
                pupilOffset: Vector2.zero, pupilRadius: 0.022f,
                highlightOffset: new Vector2(-0.008f, 0.009f), highlightRadius: 0.008f,
                secondaryHighlight: false, aa: aa);

            // Concentric shock tremor rings inside sclera around pinprick pupils.
            PaintRingStroke(canvas, leftCenter, 0.046f, 0.006f, new Color(PupilBlack.r, PupilBlack.g, PupilBlack.b, 0.42f), aa);
            PaintRingStroke(canvas, rightCenter, 0.046f, 0.006f, new Color(PupilBlack.r, PupilBlack.g, PupilBlack.b, 0.42f), aa);

            // High panicked arched eyebrows.
            PaintQuadBezierStroke(canvas, new Vector2(0.22f, 0.755f), new Vector2(0.32f, 0.808f), new Vector2(0.41f, 0.770f), 0.015f, BrowInk, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.59f, 0.770f), new Vector2(0.68f, 0.808f), new Vector2(0.77f, 0.755f), 0.015f, BrowInk, aa);

            // Glossy light-blue anime sweatdrop on right temple well inside the opaque skin core.
            PaintSweatdrop(canvas, new Vector2(0.792f, 0.705f), scale: 0.045f, aa: aa);

            // Tall screaming crimson O mouth with pink inner tongue.
            for (int py = 0; py < TextureResolution; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                if (v < 0.12f || v > 0.46f)
                {
                    continue;
                }
                int row = py * TextureResolution;
                for (int px = 0; px < TextureResolution; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    if (u < 0.36f || u > 0.64f)
                    {
                        continue;
                    }

                    // Subtle organic shock wave along vertical sides.
                    float wave = Mathf.Sin((v - 0.285f) * 48f) * 0.0045f;
                    float d = SdEllipse(new Vector2(u - 0.50f + wave, v - 0.285f), 0.088f, 0.118f);
                    float outerA = 1f - SmoothStep(-aa, aa, d - 0.015f);
                    if (outerA <= 0.001f)
                    {
                        continue;
                    }

                    float innerA = 1f - SmoothStep(-aa, aa, d);
                    Color inside = CrimsonMouth;
                    float dTongue = SdEllipse(new Vector2(u - 0.50f, v - 0.205f), 0.068f, 0.054f);
                    float tongueA = 1f - SmoothStep(-aa, aa, dTongue);
                    inside = Color.Lerp(inside, LaughTonguePink, tongueA);

                    Color col = Color.Lerp(MouthDark, inside, innerA);
                    canvas[row + px] = BlendOverRgb(canvas[row + px], col, outerA);
                }
            }
        }

        // Mood 5 (dot-naiwa-1567): Signature adorable Naidan & Youth Naiwa wink + playful pink tongue!
        static void PaintWinkTongue(Color[] canvas, Color blush, float aa)
        {
            // Rosy blush ovals on both cheeks.
            PaintSoftCheekBlush(canvas, new Vector2(0.22f, 0.43f), 0.092f, 0.052f, blush, 0.80f);
            PaintSoftCheekBlush(canvas, new Vector2(0.78f, 0.43f), 0.092f, 0.052f, blush, 0.80f);

            // Viewer-left eye: big sparkling round olive-green-rimmed eye with deep black pupil and TWO crisp white catchlights.
            Vector2 openEye = new Vector2(0.30f, 0.585f);
            PaintOliveRimmedEye(
                canvas, openEye, 0.116f, 0.126f,
                pupilOffset: new Vector2(0.006f, -0.002f), pupilRadius: 0.064f,
                highlightOffset: new Vector2(-0.024f, 0.028f), highlightRadius: 0.023f,
                secondaryHighlight: true, aa: aa);

            // Viewer-right eye: playful crisp curved '<' closed wink arc.
            PaintQuadBezierStroke(canvas, new Vector2(0.790f, 0.642f), new Vector2(0.702f, 0.625f), new Vector2(0.618f, 0.582f), 0.021f, BrowInk, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.618f, 0.582f), new Vector2(0.704f, 0.542f), new Vector2(0.792f, 0.528f), 0.021f, BrowInk, aa);

            // Playful gentle brows.
            PaintQuadBezierStroke(canvas, new Vector2(0.21f, 0.752f), new Vector2(0.30f, 0.780f), new Vector2(0.385f, 0.756f), 0.011f, BrowInk, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.625f, 0.728f), new Vector2(0.715f, 0.756f), new Vector2(0.795f, 0.722f), 0.011f, BrowInk, aa);

            // Small happy mouth recess tucked cleanly beneath the smiling lip behind the emerging tongue.
            PaintFilledEllipse(canvas, new Vector2(0.535f, 0.312f), 0.068f, 0.032f, CrimsonMouth, aa);

            // Plump pink tongue playfully sticking out downward and to the side with dark rose outline and center crease.
            Vector2 tongueCenter = new Vector2(0.558f, 0.278f);
            float cosA = Mathf.Cos(0.24f);
            float sinA = Mathf.Sin(0.24f);

            for (int py = 0; py < TextureResolution; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                if (v < 0.13f || v > 0.40f)
                {
                    continue;
                }
                int row = py * TextureResolution;
                for (int px = 0; px < TextureResolution; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    if (u < 0.42f || u > 0.70f)
                    {
                        continue;
                    }

                    Vector2 rel = new Vector2(u, v) - tongueCenter;
                    Vector2 rot = new Vector2(rel.x * cosA - rel.y * sinA, rel.x * sinA + rel.y * cosA);
                    float dTongue = SdEllipse(rot, 0.072f, 0.090f);
                    // Clip top above smiling lip line so tongue emerges naturally from the mouth.
                    float smileLineY = 0.352f - 0.14f * (u - 0.50f) * (u - 0.50f) + 0.09f * (u - 0.50f);
                    float dClipped = Mathf.Max(dTongue, v - smileLineY - 0.008f);

                    float outerA = 1f - SmoothStep(-aa, aa, dClipped - 0.013f);
                    if (outerA <= 0.001f)
                    {
                        continue;
                    }

                    float innerA = 1f - SmoothStep(-aa, aa, dClipped);
                    Color fill = WinkTonguePink;
                    float dSpec = SdEllipse(rot - new Vector2(-0.022f, 0.010f), 0.020f, 0.038f);
                    float specA = 1f - SmoothStep(-aa * 2.5f, aa * 2.5f, dSpec);
                    fill = Color.Lerp(fill, WinkTongueHighlight, specA * 0.62f);

                    Color col = Color.Lerp(WinkTongueOutline, fill, innerA);
                    canvas[row + px] = BlendOverRgb(canvas[row + px], col, outerA);
                }
            }

            // Tiny center crease on tongue.
            PaintQuadBezierStroke(canvas, new Vector2(0.542f, 0.340f), new Vector2(0.556f, 0.305f), new Vector2(0.566f, 0.268f), 0.0075f, WinkTongueOutline, aa);

            // Crisp happy curved smile painted cleanly over tongue root.
            PaintQuadBezierStroke(canvas, new Vector2(0.355f, 0.382f), new Vector2(0.505f, 0.322f), new Vector2(0.648f, 0.388f), 0.016f, MouthDark, aa);
        }

        // Mood 6 (dot-naiwa-0235): Signature grumpy puffed cheeks, steep V-brows, glaring eyes, pout, and red anger mark!
        static void PaintPuffedAngry(Color[] canvas, Color baseSkin, Color blush, float aa)
        {
            // Big inflated rosy-red puffed cheeks on both sides with subtle contour arcs and glossy highlights.
            Color puffColor = Color.Lerp(blush, new Color32(0xF0, 0x5A, 0x62, 0xFF), 0.52f);
            Color puffArcColor = new Color32(0xC2, 0x45, 0x4E, 0xFF);
            Color puffHighlight = new Color32(0xFF, 0xDC, 0xDF, 0xFF);

            PaintSoftCheekBlush(canvas, new Vector2(0.232f, 0.382f), 0.112f, 0.084f, puffColor, 0.86f);
            PaintSoftCheekBlush(canvas, new Vector2(0.768f, 0.382f), 0.112f, 0.084f, puffColor, 0.86f);

            // Subtle puffed outer contour arcs and glossy highlight crescents on cheeks.
            PaintQuadBezierStroke(canvas, new Vector2(0.184f, 0.436f), new Vector2(0.144f, 0.380f), new Vector2(0.190f, 0.320f), 0.009f, new Color(puffArcColor.r, puffArcColor.g, puffArcColor.b, 0.65f), aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.816f, 0.436f), new Vector2(0.856f, 0.380f), new Vector2(0.810f, 0.320f), 0.009f, new Color(puffArcColor.r, puffArcColor.g, puffArcColor.b, 0.65f), aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.205f, 0.422f), new Vector2(0.238f, 0.438f), new Vector2(0.272f, 0.422f), 0.0095f, new Color(puffHighlight.r, puffHighlight.g, puffHighlight.b, 0.78f), aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.728f, 0.422f), new Vector2(0.762f, 0.438f), new Vector2(0.795f, 0.422f), 0.0095f, new Color(puffHighlight.r, puffHighlight.g, puffHighlight.b, 0.78f), aa);

            // Half-closed glaring olive-green-rimmed eyes.
            Vector2 leftEye = new Vector2(0.315f, 0.562f);
            Vector2 rightEye = new Vector2(0.685f, 0.562f);

            PaintOliveRimmedEye(
                canvas, leftEye, 0.102f, 0.106f,
                pupilOffset: new Vector2(0.010f, -0.004f), pupilRadius: 0.047f,
                highlightOffset: new Vector2(-0.015f, 0.015f), highlightRadius: 0.014f,
                secondaryHighlight: false, aa: aa);

            PaintOliveRimmedEye(
                canvas, rightEye, 0.102f, 0.106f,
                pupilOffset: new Vector2(-0.010f, -0.004f), pupilRadius: 0.047f,
                highlightOffset: new Vector2(-0.015f, 0.015f), highlightRadius: 0.014f,
                secondaryHighlight: false, aa: aa);

            // Steep angled furrowed eyelids covering top half of glaring eyes.
            PaintFlatUpperLid(canvas, leftEye, 0.126f, lidY: 0.608f, slope: -0.34f, baseSkin, aa);
            PaintFlatUpperLid(canvas, rightEye, 0.126f, lidY: 0.608f, slope: 0.34f, baseSkin, aa);

            // Thick steep V-furrowed eyebrows.
            PaintSegmentStroke(canvas, new Vector2(0.188f, 0.728f), new Vector2(0.435f, 0.630f), 0.025f, BrowInk, aa);
            PaintSegmentStroke(canvas, new Vector2(0.812f, 0.728f), new Vector2(0.565f, 0.630f), 0.025f, BrowInk, aa);

            // Tight grumpy inverted-U pout mouth plus little pout crease underneath.
            PaintQuadBezierStroke(canvas, new Vector2(0.405f, 0.296f), new Vector2(0.500f, 0.362f), new Vector2(0.595f, 0.296f), 0.018f, MouthDark, aa);
            PaintQuadBezierStroke(canvas, new Vector2(0.474f, 0.258f), new Vector2(0.500f, 0.246f), new Vector2(0.526f, 0.258f), 0.0075f, new Color(MouthDark.r, MouthDark.g, MouthDark.b, 0.55f), aa);

            // Crisp red anime anger cross-vein mark (four curved brackets) on upper forehead corner inside the opaque core.
            PaintAngerVeinMark(canvas, new Vector2(0.676f, 0.776f), radius: 0.048f, aa: aa);
        }

        static void PaintOliveRimmedEye(
            Color[] canvas,
            Vector2 center,
            float rx,
            float ry,
            Vector2 pupilOffset,
            float pupilRadius,
            Vector2 highlightOffset,
            float highlightRadius,
            bool secondaryHighlight,
            float aa)
        {
            float pad = 0.025f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((center.x - rx - pad) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.x + rx + pad) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((center.y - ry - pad) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.y + ry + pad) * TextureResolution));

            float scleraRx = rx * 0.75f;
            float scleraRy = ry * 0.75f;
            Vector2 pupilCenter = center + pupilOffset;
            Vector2 mainHighlight = pupilCenter + highlightOffset;
            Vector2 subHighlight = pupilCenter + new Vector2(-highlightOffset.x * 0.85f, -highlightOffset.y * 0.90f);

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    Vector2 p = new Vector2(u, v);

                    float dOuter = SdEllipse(p - center, rx, ry);
                    float outlineA = 1f - SmoothStep(-aa, aa, dOuter - 0.008f);
                    if (outlineA <= 0.001f)
                    {
                        continue;
                    }

                    float ringA = 1f - SmoothStep(-aa, aa, dOuter);
                    Color eyeCol = Color.Lerp(OliveOutlineColor, OliveRingColor, ringA);

                    float dSclera = SdEllipse(p - center, scleraRx, scleraRy);
                    float scleraA = 1f - SmoothStep(-aa, aa, dSclera);
                    if (scleraA > 0.001f)
                    {
                        float topShade = SmoothStep(0.02f, scleraRy, v - center.y) * 0.35f;
                        Color scleraCol = Color.Lerp(ScleraWhite, ScleraLidTint, topShade);
                        eyeCol = Color.Lerp(eyeCol, scleraCol, scleraA);
                    }

                    float dPupil = Vector2.Distance(p, pupilCenter) - pupilRadius;
                    float pupilA = (1f - SmoothStep(-aa, aa, dPupil)) * scleraA;
                    if (pupilA > 0.001f)
                    {
                        eyeCol = Color.Lerp(eyeCol, PupilBlack, pupilA);
                    }

                    float dHi1 = Vector2.Distance(p, mainHighlight) - highlightRadius;
                    float hi1A = (1f - SmoothStep(-aa, aa, dHi1)) * scleraA;
                    if (hi1A > 0.001f)
                    {
                        eyeCol = Color.Lerp(eyeCol, ScleraWhite, hi1A);
                    }

                    if (secondaryHighlight)
                    {
                        float dHi2 = Vector2.Distance(p, subHighlight) - highlightRadius * 0.48f;
                        float hi2A = (1f - SmoothStep(-aa, aa, dHi2)) * scleraA;
                        if (hi2A > 0.001f)
                        {
                            eyeCol = Color.Lerp(eyeCol, ScleraWhite, hi2A * 0.92f);
                        }
                    }

                    canvas[row + px] = BlendOverRgb(canvas[row + px], eyeCol, outlineA);
                }
            }
        }

        static void PaintFlatUpperLid(
            Color[] canvas,
            Vector2 eyeCenter,
            float halfSpan,
            float lidY,
            float slope,
            Color baseSkin,
            float aa)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt((eyeCenter.x - halfSpan - 0.02f) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((eyeCenter.x + halfSpan + 0.02f) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((lidY - Mathf.Abs(slope) * halfSpan - 0.04f) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((eyeCenter.y + 0.16f) * TextureResolution));

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float dx = u - eyeCenter.x;
                    float horizFade = 1f - SmoothStep(halfSpan * 0.88f, halfSpan * 1.06f, Mathf.Abs(dx));
                    if (horizFade <= 0.001f)
                    {
                        continue;
                    }

                    float lineY = lidY + slope * dx;
                    float coverA = SmoothStep(-aa, aa, v - lineY) * horizFade;
                    if (coverA > 0.001f)
                    {
                        if (baseSkin.a <= 0.001f)
                        {
                            Color c = canvas[row + px];
                            c.a *= 1f - coverA;
                            canvas[row + px] = c;
                        }
                        else
                        {
                            canvas[row + px] = BlendOverRgb(canvas[row + px], baseSkin, coverA);
                        }
                    }
                }
            }

            Vector2 p0 = new Vector2(eyeCenter.x - halfSpan * 0.92f, lidY - slope * halfSpan * 0.92f);
            Vector2 p1 = new Vector2(eyeCenter.x + halfSpan * 0.92f, lidY + slope * halfSpan * 0.92f);
            PaintSegmentStroke(canvas, p0, p1, 0.013f, BrowInk, aa);
        }

        static void PaintSoftCheekBlush(Color[] canvas, Vector2 center, float rx, float ry, Color blushColor, float maxAlpha)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt((center.x - rx) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.x + rx) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((center.y - ry) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.y + ry) * TextureResolution));

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                float dy = (v - center.y) / ry;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float dx = (u - center.x) / rx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 1f)
                    {
                        continue;
                    }

                    float falloff = 1f - SmoothStep(0.18f, 1.00f, r);
                    canvas[row + px] = BlendOverRgb(canvas[row + px], blushColor, falloff * maxAlpha);
                }
            }
        }

        static void PaintSweatdrop(Color[] canvas, Vector2 center, float scale, float aa)
        {
            float pad = scale * 2.0f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((center.x - pad) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.x + pad) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((center.y - pad) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.y + pad) * TextureResolution));

            // Exact uneven-capsule teardrop SDF: round bulb at y = -0.30 (r1 = 0.62) tapering to tip at y = +0.85 (r2 = 0.06).
            const float r1 = 0.62f;
            const float r2 = 0.06f;
            const float h = 1.15f;
            float b = (r1 - r2) / h;
            float a = Mathf.Sqrt(Mathf.Max(1e-4f, 1f - b * b));

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    Vector2 q = (new Vector2(u, v) - center) / scale;
                    Vector2 p = new Vector2(Mathf.Abs(q.x), q.y + 0.30f);

                    float k = p.x * (-b) + p.y * a;
                    float dLocal;
                    if (k < 0f)
                    {
                        dLocal = p.magnitude - r1;
                    }
                    else if (k > a * h)
                    {
                        dLocal = (p - new Vector2(0f, h)).magnitude - r2;
                    }
                    else
                    {
                        dLocal = p.x * a + p.y * b - r1;
                    }

                    float dDrop = dLocal * scale;
                    float outerA = 1f - SmoothStep(-aa, aa, dDrop - 0.008f);
                    if (outerA <= 0.001f)
                    {
                        continue;
                    }

                    float innerA = 1f - SmoothStep(-aa, aa, dDrop);
                    Color fill = Color.Lerp(SweatBlueFill, Color.white, Mathf.Clamp01((-q.x + 0.35f) * 0.35f) * 0.35f);
                    float dGleam = Vector2.Distance(q, new Vector2(-0.22f, -0.22f)) - 0.19f;
                    float gleamA = 1f - SmoothStep(-aa * 2f / scale, aa * 2f / scale, dGleam);
                    fill = Color.Lerp(fill, Color.white, gleamA * 0.90f);

                    Color col = Color.Lerp(SweatBlueEdge, fill, innerA);
                    canvas[row + px] = BlendOverRgb(canvas[row + px], col, outerA);
                }
            }
        }

        static void PaintAngerVeinMark(Color[] canvas, Vector2 center, float radius, float aa)
        {
            float gap = radius * 0.24f;
            float arm = radius * 0.92f;
            float bend = radius * 0.36f;

            // Four outward-curving crimson cross-vein brackets in the four quadrants around center.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector2 p0 = center + new Vector2(sx * gap, sy * arm);
                    Vector2 ctrl = center + new Vector2(sx * bend, sy * bend);
                    Vector2 p2 = center + new Vector2(sx * arm, sy * gap);

                    PaintQuadBezierStroke(canvas, p0, ctrl, p2, 0.017f, AngerHalo, aa);
                    PaintQuadBezierStroke(canvas, p0, ctrl, p2, 0.011f, AngerRed, aa);
                }
            }
        }

        static void PaintFilledEllipse(Color[] canvas, Vector2 center, float rx, float ry, Color color, float aa)
        {
            float pad = 0.015f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((center.x - rx - pad) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.x + rx + pad) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((center.y - ry - pad) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.y + ry + pad) * TextureResolution));

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float d = SdEllipse(new Vector2(u - center.x, v - center.y), rx, ry);
                    float a = 1f - SmoothStep(-aa, aa, d);
                    if (a > 0.001f)
                    {
                        canvas[row + px] = BlendOverRgb(canvas[row + px], color, a * color.a);
                    }
                }
            }
        }

        static void PaintRingStroke(Color[] canvas, Vector2 center, float radius, float thickness, Color color, float aa)
        {
            float halfT = thickness * 0.5f;
            float pad = radius + halfT + 0.015f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((center.x - pad) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.x + pad) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((center.y - pad) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((center.y + pad) * TextureResolution));

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(u, v), center) - radius) - halfT;
                    float a = 1f - SmoothStep(-aa, aa, d);
                    if (a > 0.001f)
                    {
                        canvas[row + px] = BlendOverRgb(canvas[row + px], color, a * color.a);
                    }
                }
            }
        }

        static void PaintSegmentStroke(Color[] canvas, Vector2 p0, Vector2 p1, float thickness, Color color, float aa)
        {
            float halfT = thickness * 0.5f;
            float pad = halfT + 0.015f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(p0.x, p1.x) - pad) * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((Mathf.Max(p0.x, p1.x) + pad) * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(p0.y, p1.y) - pad) * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt((Mathf.Max(p0.y, p1.y) + pad) * TextureResolution));

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    float d = DistToSegment(new Vector2(u, v), p0, p1) - halfT;
                    float a = 1f - SmoothStep(-aa, aa, d);
                    if (a > 0.001f)
                    {
                        canvas[row + px] = BlendOverRgb(canvas[row + px], color, a * color.a);
                    }
                }
            }
        }

        static void PaintQuadBezierStroke(
            Color[] canvas,
            Vector2 p0,
            Vector2 p1,
            Vector2 p2,
            float thickness,
            Color color,
            float aa)
        {
            const int segments = 18;
            float halfT = thickness * 0.5f;
            float pad = halfT + 0.02f;
            float minXf = Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x)) - pad;
            float maxXf = Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x)) + pad;
            float minYf = Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y)) - pad;
            float maxYf = Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)) + pad;

            int minX = Mathf.Max(0, Mathf.FloorToInt(minXf * TextureResolution));
            int maxX = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt(maxXf * TextureResolution));
            int minY = Mathf.Max(0, Mathf.FloorToInt(minYf * TextureResolution));
            int maxY = Mathf.Min(TextureResolution - 1, Mathf.CeilToInt(maxYf * TextureResolution));

            Vector2[] poly = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float inv = 1f - t;
                poly[i] = inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
            }

            for (int py = minY; py <= maxY; py++)
            {
                float v = (py + 0.5f) / TextureResolution;
                int row = py * TextureResolution;
                for (int px = minX; px <= maxX; px++)
                {
                    float u = (px + 0.5f) / TextureResolution;
                    Vector2 p = new Vector2(u, v);
                    float bestDist = float.MaxValue;
                    for (int s = 0; s < segments; s++)
                    {
                        float dSeg = DistToSegment(p, poly[s], poly[s + 1]);
                        if (dSeg < bestDist)
                        {
                            bestDist = dSeg;
                        }
                    }

                    float d = bestDist - halfT;
                    float a = 1f - SmoothStep(-aa, aa, d);
                    if (a > 0.001f)
                    {
                        canvas[row + px] = BlendOverRgb(canvas[row + px], color, a * color.a);
                    }
                }
            }
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq <= 1e-8f)
            {
                return Vector2.Distance(p, a);
            }
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        static float SdEllipse(Vector2 p, float rx, float ry)
        {
            float nx = p.x / Mathf.Max(1e-5f, rx);
            float ny = p.y / Mathf.Max(1e-5f, ry);
            float len = Mathf.Sqrt(nx * nx + ny * ny);
            float minR = Mathf.Min(rx, ry);
            return (len - 1f) * minR;
        }

        static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-6f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static Color BlendOverRgb(Color dst, Color src, float alpha)
        {
            float a = Mathf.Clamp01(alpha);
            if (a <= 0f)
            {
                return dst;
            }

            float invA = 1f - a;
            float outA = a + dst.a * invA;
            if (outA <= 1e-6f)
            {
                return new Color(0f, 0f, 0f, 0f);
            }

            return new Color(
                (src.r * a + dst.r * dst.a * invA) / outA,
                (src.g * a + dst.g * dst.a * invA) / outA,
                (src.b * a + dst.b * dst.a * invA) / outA,
                outA);
        }
    }
}
