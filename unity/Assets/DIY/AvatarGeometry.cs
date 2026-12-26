// Managed preflight for local avatar packages. No scene objects or downloads are needed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OpenCampus.DIY
{
    internal sealed class AvatarGeometry
    {
        // Bound both JSON expansion and decoded data. Sparse or repeated accessors can
        // describe considerably more memory than their on-disk buffer views occupy.
        const int MaxJsonBytes = 4 * 1024 * 1024;
        const int MaxComponents = 16 * 1024 * 1024;
        readonly byte[] data;
        readonly JObject root;
        readonly JArray nodes, meshes, skins;
        readonly AvatarImportReport report;
        readonly Accessor[] accessors;
        readonly View[] views;
        int remaining = MaxComponents;

        sealed class BoundedReader : JsonTextReader
        {
            int tokens;
            public BoundedReader(string json) : base(new StringReader(json))
            {
                MaxDepth = 64;
                DateParseHandling = DateParseHandling.None;
            }

            public override bool Read()
            {
                if (!base.Read()) return false;
                if (++tokens > 500000 || TokenType is JsonToken.Comment or JsonToken.Undefined or JsonToken.StartConstructor ||
                    (TokenType is JsonToken.PropertyName or JsonToken.String && QuoteChar != '"'))
                    throw new InvalidDataException("Unsupported or oversized glTF JSON.");
                return true;
            }
        }

        readonly struct View
        {
            internal readonly int Start, Length, Stride;
            internal View(int start, int length, int stride)
            {
                Start = start;
                Length = length;
                Stride = stride;
            }

            internal int Begin(int offset, int count, int width, int alignment)
            {
                int stride = Stride == 0 ? width : Stride;
                if (offset % alignment != 0 || (Start + offset) % alignment != 0 || stride < width ||
                    offset + (long)(count - 1) * stride + width > Length)
                    throw new InvalidDataException("Invalid accessor alignment, stride or extent.");
                return Start + offset;
            }
        }

        sealed class Accessor
        {
            internal int Start = -1, Count, Stride, Type, Width;
            internal bool Normalized;
            internal int[] Sparse;
            internal int SparseStart, SparseStride;

            internal int At(int row)
            {
                if (Sparse != null)
                {
                    int index = Array.BinarySearch(Sparse, row);
                    if (index >= 0) return SparseStart + index * SparseStride;
                }
                return Start < 0 ? -1 : Start + row * Stride;
            }
        }

        internal static int Integer(JToken token, string field, int limit = int.MaxValue)
        {
            if (token?.Type == JTokenType.Integer)
            {
                long value = (long)token;
                if (value >= 0 && value < limit) return (int)value;
            }
            throw new InvalidDataException($"Missing or invalid {field}.");
        }

        internal static int Optional(JToken token, string field) => token == null ? 0 : Integer(token, field);

        internal static float Number(JToken token, string field)
        {
            if (token?.Type == JTokenType.Float || token?.Type == JTokenType.Integer)
            {
                float value = (float)token;
                if (float.IsFinite(value)) return value;
            }
            throw new InvalidDataException($"Missing or non-finite {field}.");
        }

        internal static JArray Rows(JToken value, string field)
        {
            if (value is JArray array && array.Count > 0) return array;
            throw new InvalidDataException($"Expected a nonempty {field} array.");
        }

        static JArray OptionalRows(JObject obj, string name)
        {
            JToken token = obj[name];
            if (token == null || token.Type == JTokenType.Null) return new JArray();
            return token as JArray ?? throw new InvalidDataException($"Expected a {name} array.");
        }

        static JObject Object(JToken value, string field) =>
            value as JObject ?? throw new InvalidDataException($"Invalid {field} object.");

        static int Positive(JToken token, string field)
        {
            int n = Integer(token, field);
            return n > 0 ? n : throw new InvalidDataException($"Zero {field}.");
        }

        internal static bool TryValidate(byte[] bytes, out AvatarImportReport report, int maxTriangles,
                                         bool allowDegenerateFaces = false)
        {
            report = new AvatarImportReport();
            try
            {
                if (!DiyValidator.TryValidateGlbBytesHeader(bytes, null, out string error))
                    throw new InvalidDataException(error);
                new AvatarGeometry(bytes, report).Validate(maxTriangles, allowDegenerateFaces);
                return true;
            }
            catch (Exception e) when (e is InvalidDataException or JsonException or ArgumentException or
                                      InvalidOperationException or FormatException or ArithmeticException or InvalidCastException)
            {
                report.Error = e.Message;
                return false;
            }
        }

        AvatarGeometry(byte[] bytes, AvatarImportReport report)
        {
            data = bytes;
            this.report = report;
            if (data.Length < 32 || BitConverter.ToUInt32(data, 16) != 0x4e4f534a)
                throw new InvalidDataException("Expected a GLB JSON chunk.");
            int size = BitConverter.ToInt32(data, 12);
            if (size <= 0 || size > MaxJsonBytes || (size & 3) != 0 || size > data.Length - 28)
                throw new InvalidDataException("Invalid or oversized GLB JSON chunk.");
            int binaryStart = 28 + size;
            int length = data.Length - binaryStart;
            if (length <= 0 || (length & 3) != 0 || BitConverter.ToInt32(data, binaryStart - 8) != length ||
                BitConverter.ToUInt32(data, binaryStart - 4) != 0x004e4942)
                throw new InvalidDataException("Expected one aligned GLB binary chunk.");

            string json = new UTF8Encoding(false, true).GetString(data, 20, size);
            using var reader = new BoundedReader(json);
            root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read() || (string)root["asset"]?["version"] != "2.0")
                throw new InvalidDataException("Expected a single glTF 2.0 JSON object.");
            foreach (JToken value in root.Descendants())
            {
                if (value.Type == JTokenType.Float) Number(value, "JSON number");
                if (value is JProperty property && property.Name == "uri")
                    throw new InvalidDataException("Embed all buffers and images in GLB buffer views. URI references are disabled.");
            }
            foreach (var extension in OptionalRows(root, "extensionsUsed"))
                if (extension.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)extension))
                    throw new InvalidDataException("Invalid glTF extension name.");
            foreach (var required in OptionalRows(root, "extensionsRequired"))
                if ((string)required is not ("KHR_materials_pbrSpecularGlossiness" or "KHR_materials_unlit" or
                    "KHR_materials_variants" or "KHR_texture_transform" or "KHR_mesh_quantization" or
                    "KHR_materials_transmission" or "KHR_lights_punctual" or "KHR_materials_clearcoat"))
                    throw new InvalidDataException($"Unsupported required glTF extension: {required}.");

            var buffers = Rows(root["buffers"], "buffers");
            int binaryLength = Positive(buffers[0]?["byteLength"], "buffer length");
            if (buffers.Count != 1 || binaryLength > length || length - binaryLength > 3)
                throw new InvalidDataException("GLB buffer length does not match the embedded data.");

            nodes = Rows(root["nodes"], "nodes");
            meshes = Rows(root["meshes"], "meshes");
            skins = OptionalRows(root, "skins");
            JArray slices = Rows(root["bufferViews"], "bufferViews");
            views = new View[slices.Count];
            for (int i = 0; i < views.Length; i++)
            {
                var row = Object(slices[i], "bufferView");
                Integer(row["buffer"], "buffer index", 1);
                int start = Optional(row["byteOffset"], "bufferView offset");
                int bytesInView = Positive(row["byteLength"], "bufferView length");
                int stride = row["byteStride"] == null ? 0 : Positive(row["byteStride"], "byteStride");
                if (bytesInView > binaryLength - start || stride > 252 || stride % 4 != 0)
                    throw new InvalidDataException("Invalid bufferView extent or stride.");
                views[i] = new View(binaryStart + start, bytesInView, stride);
            }
            JArray rows = Rows(root["accessors"], "accessors");
            accessors = new Accessor[rows.Count];
            for (int i = 0; i < rows.Count; i++) accessors[i] = ReadAccessor(Object(rows[i], "accessor"));
        }

        View Slice(JToken refToken) => views[Integer(refToken, "bufferView index", views.Length)];
        Accessor Get(JToken refToken, bool allowZeroInitialized = false)
        {
            Accessor a = accessors[Integer(refToken, "accessor index", accessors.Length)];
            if (!allowZeroInitialized && a.Start < 0 && a.Sparse == null)
                throw new InvalidDataException("Missing accessor data.");
            return a;
        }

        static int UnsignedSize(int type) => type switch
        {
            5121 => 1, 5123 => 2, 5125 => 4,
            _ => throw new InvalidDataException("Expected unsigned index data.")
        };

        int ReadUnsigned(int offset, int type) => offset < 0 ? 0 : type switch
        {
            5121 => data[offset],
            5123 => BitConverter.ToUInt16(data, offset),
            5125 => checked((int)BitConverter.ToUInt32(data, offset)),
            _ => throw new InvalidDataException("Invalid index component type.")
        };

        Accessor ReadAccessor(JObject row)
        {
            var a = new Accessor
            {
                Count = Positive(row["count"], "accessor count"),
                Type = Integer(row["componentType"], "accessor component type"),
                Normalized = (bool?)row["normalized"] ?? false,
                Width = (string)row["type"] switch
                {
                    "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT4" => 16,
                    _ => throw new InvalidDataException("Unsupported accessor shape.")
                }
            };
            if (a.Count > remaining / a.Width) throw new InvalidDataException("Decoded accessor budget exceeded.");
            if (a.Normalized && a.Type is 5125 or 5126)
                throw new InvalidDataException("Invalid normalized accessor.");
            var min = row["min"] == null ? null : Vector(row["min"], a.Width);
            var max = row["max"] == null ? null : Vector(row["max"], a.Width);
            if (min != null && max != null)
                for (int i = 0; i < a.Width; i++)
                    if (min[i] > max[i]) throw new InvalidDataException("Inverted accessor bounds.");
            remaining -= a.Count * a.Width;
            int unit = a.Type switch { 5120 => 1, 5122 => 2, 5126 => 4, _ => UnsignedSize(a.Type) };
            int width = a.Width * unit;
            if (row["bufferView"] != null)
            {
                var view = Slice(row["bufferView"]);
                a.Stride = view.Stride == 0 ? width : view.Stride;
                a.Start = view.Begin(Optional(row["byteOffset"], "accessor offset"), a.Count, width, unit);
            }
            if (row["sparse"] != null)
            {
                var sparse = Object(row["sparse"], "sparse");
                int n = Positive(sparse["count"], "sparse count");
                var indices = Object(sparse["indices"], "sparse indices");
                var values = Object(sparse["values"], "sparse values");
                int type = Integer(indices["componentType"], "sparse index type");
                int step = UnsignedSize(type);
                var iv = Slice(indices["bufferView"]);
                var vv = Slice(values["bufferView"]);
                if (n > a.Count || iv.Stride != 0 || vv.Stride != 0)
                    throw new InvalidDataException("Invalid sparse count or stride.");
                int src = iv.Begin(Optional(indices["byteOffset"], "sparse index offset"), n, step, step);
                a.SparseStart = vv.Begin(Optional(values["byteOffset"], "sparse value offset"), n, width, unit);
                a.SparseStride = width;
                a.Sparse = new int[n];
                int previous = -1;
                for (int i = 0; i < n; i++)
                {
                    int index = ReadUnsigned(src + i * step, type);
                    if (index <= previous || index >= a.Count) throw new InvalidDataException("Invalid sparse index.");
                    a.Sparse[i] = index;
                    previous = index;
                }
            }
            if (a.Type == 5126)
            {
                for (int i = 0; i < a.Count; i++)
                {
                    int offset = a.At(i);
                    if (offset < 0) continue;
                    for (int j = 0; j < a.Width; j++)
                        if (!float.IsFinite(BitConverter.ToSingle(data, offset + j * 4)))
                            throw new InvalidDataException("Non-finite vertex, morph or skin data.");
                }
            }
            return a;
        }

        static float[] Vector(JToken token, int n)
        {
            var rows = Rows(token, "transform");
            if (rows.Count != n) throw new InvalidDataException("Invalid transform length.");
            var result = new float[n];
            for (int i = 0; i < n; i++) result[i] = Number(rows[i], "transform");
            return result;
        }

        // glTF stores columns. System.Numerics multiplies row vectors.
        static Matrix4x4 Matrix(float[] m) =>
            new Matrix4x4(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7],
                          m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);

        static Matrix4x4 Local(JObject node)
        {
            if (node["matrix"] != null)
            {
                var m = Vector(node["matrix"], 16);
                if (node["scale"] != null || node["translation"] != null || node["rotation"] != null ||
                    m[3] != 0 || m[7] != 0 || m[11] != 0 || m[15] != 1)
                    throw new InvalidDataException("Invalid glTF node matrix.");
                return Matrix(m);
            }
            Matrix4x4 matrix = Matrix4x4.Identity;
            if (node["scale"] != null)
            {
                var s = Vector(node["scale"], 3);
                matrix = Matrix4x4.CreateScale(s[0], s[1], s[2]);
            }
            if (node["rotation"] != null)
            {
                var q = Vector(node["rotation"], 4);
                var rot = new Quaternion(q[0], q[1], q[2], q[3]);
                if (Math.Abs(rot.LengthSquared() - 1f) > .001f)
                    throw new InvalidDataException("Invalid node quaternion.");
                matrix *= Matrix4x4.CreateFromQuaternion(rot);
            }
            if (node["translation"] != null)
            {
                var t = Vector(node["translation"], 3);
                matrix *= Matrix4x4.CreateTranslation(t[0], t[1], t[2]);
            }
            return matrix;
        }

        void Validate(int maxTriangles, bool allowDegenerateFaces)
        {
            if (maxTriangles <= 0) throw new InvalidDataException("Invalid triangle limit.");
            var parents = new int[nodes.Count];
            Array.Fill(parents, -1);
            var world = new Matrix4x4[nodes.Count];
            var active = new bool[nodes.Count];
            var instances = new List<int>[meshes.Count];
            for (int i = 0; i < instances.Length; i++) instances[i] = new List<int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = Object(nodes[i], "node");
                if (node["name"] != null && node["name"].Type != JTokenType.String)
                    throw new InvalidDataException("Invalid glTF node name.");
                world[i] = Local(node);
                if (node["extensions"]?["EXT_mesh_gpu_instancing"] != null)
                    throw new InvalidDataException("Bake instanced geometry before importing an avatar.");
                if (node["skin"] != null && node["mesh"] == null)
                    throw new InvalidDataException("Skin on a node without a mesh.");
                if (node["mesh"] != null) Integer(node["mesh"], "node mesh", meshes.Count);
                if (node["skin"] != null) Integer(node["skin"], "node skin", skins.Count);
                foreach (var child in OptionalRows(node, "children"))
                {
                    int index = Integer(child, "child index", nodes.Count);
                    if (parents[index] >= 0) throw new InvalidDataException("Duplicate node parent.");
                    parents[index] = i;
                }
            }
            var scenes = Rows(root["scenes"], "scenes");
            int sceneIndex = root["scene"] == null ? 0 : Integer(root["scene"], "scene", scenes.Count);
            foreach (var entry in Rows(scenes[sceneIndex]?["nodes"], "scene nodes"))
            {
                int i = Integer(entry, "scene root", nodes.Count);
                if (parents[i] != -1 || active[i]) throw new InvalidDataException("Invalid or duplicate scene root.");
                active[i] = true;
            }
            // Resolve each chain with a depth limit, including disconnected nodes.
            for (int i = 0; i < nodes.Count; i++)
            {
                int ancestor = i;
                for (int depth = 0; parents[ancestor] >= 0; depth++)
                {
                    if (depth >= 128) throw new InvalidDataException("Cyclic or excessively deep skeleton.");
                    ancestor = parents[ancestor];
                }
                active[i] = active[ancestor];
                var mesh = nodes[i]["mesh"];
                if (active[i] && mesh != null) instances[(int)mesh].Add(i);
            }
            var resolved = new bool[nodes.Count];
            Matrix4x4 Resolve(int i)
            {
                if (resolved[i]) return world[i];
                if (parents[i] >= 0) world[i] *= Resolve(parents[i]);
                resolved[i] = true;
                float determinant = world[i].GetDeterminant();
                if (!float.IsFinite(determinant) || determinant == 0 ||
                    !float.IsFinite(world[i].Translation.LengthSquared()))
                    throw new InvalidDataException("Singular or non-finite node transform.");
                return world[i];
            }
            for (int i = 0; i < nodes.Count; i++) Resolve(i);

            foreach (var skin in skins)
            {
                var joints = Rows(skin["joints"], "skin joints");
                var seen = new HashSet<int>();
                int hips = -1, head = -1;
                foreach (var joint in joints)
                {
                    int id = Integer(joint, "skin joint", nodes.Count);
                    if (!active[id] || !seen.Add(id)) throw new InvalidDataException("Missing or repeated skin joint.");
                    // Catch common inverted non-VRM skeletons before generation can install a file.
                    string name = (string)nodes[id]["name"];
                    if (name is "Hips" or "mixamorig:Hips" or "mixamorigHips" or "DEF-spine") hips = id;
                    if (name is "Head" or "mixamorig:Head" or "mixamorigHead" or "DEF-spine.006") head = id;
                }
                if (hips >= 0 && head >= 0 && world[head].Translation.Y <= world[hips].Translation.Y)
                    throw new InvalidDataException("Expected an upright skeleton with head above hips.");
                if (skin["skeleton"] != null) Integer(skin["skeleton"], "skin root", nodes.Count);
                if (skin["inverseBindMatrices"] != null)
                {
                    var bind = Get(skin["inverseBindMatrices"]);
                    if (bind.Width != 16 || bind.Type != 5126 || bind.Count != joints.Count)
                        throw new InvalidDataException("Mismatched inverse bind matrices.");
                    var values = new float[16];
                    for (int i = 0; i < bind.Count; i++)
                    {
                        int start = bind.At(i);
                        if (start < 0) throw new InvalidDataException("Missing inverse bind matrix.");
                        for (int j = 0; j < 16; j++) values[j] = BitConverter.ToSingle(data, start + j * 4);
                        float determinant = Matrix(values).GetDeterminant();
                        if (!float.IsFinite(determinant) || determinant == 0f)
                            throw new InvalidDataException("Singular inverse bind matrix.");
                    }
                }
            }
            int materialCount = ValidateMaterials();
            int[] targetCounts = new int[meshes.Count];
            int triangleBudget = maxTriangles;
            int vertexBudget = MaxComponents / 3;
            int zeroAreaFaces = 0;
            var lo = new Vector3(float.PositiveInfinity);
            var hi = new Vector3(float.NegativeInfinity);
            for (int meshIndex = 0; meshIndex < meshes.Count; meshIndex++)
            {
                var mesh = Object(meshes[meshIndex], "mesh");
                int? count = null;
                foreach (var primitive in Rows(mesh["primitives"], "mesh primitives"))
                {
                    var p = Object(primitive, "primitive");
                    if (p["mode"] != null && Integer(p["mode"], "primitive mode") != 4)
                        throw new InvalidDataException("Expected triangle lists in an avatar mesh.");
                    if (p["material"] != null) Integer(p["material"], "material index", materialCount);
                    var attributes = Object(p["attributes"], "mesh attributes");
                    var position = Get(attributes["POSITION"]);
                    if (position.Width != 3 || position.Type != 5126 || position.Normalized)
                        throw new InvalidDataException("Expected FLOAT VEC3 positions.");
                    foreach (var pair in attributes)
                    {
                        var a = Get(pair.Value);
                        if (a.Count != position.Count) throw new InvalidDataException("Mismatched vertex attribute counts.");
                        string key = pair.Key;
                        if (key is "JOINTS_1" or "WEIGHTS_1")
                            report.Warn("Only the first four skin influences per vertex are imported.");
                        bool packed = a.Normalized && a.Type is 5121 or 5123;
                        if ((key == "NORMAL" && (a.Width != 3 || a.Type != 5126)) ||
                            (key == "TANGENT" && (a.Width != 4 || a.Type != 5126)) ||
                            (key.StartsWith("TEXCOORD_", StringComparison.Ordinal) &&
                             (a.Width != 2 || (!packed && a.Type != 5126))) ||
                            (key.StartsWith("COLOR_", StringComparison.Ordinal) &&
                             (a.Width is not (3 or 4) || (!packed && a.Type != 5126))))
                            throw new InvalidDataException($"Unsupported vertex data for {key}.");
                    }
                    var targets = OptionalRows(p, "targets");
                    if (count.HasValue && count != targets.Count)
                        throw new InvalidDataException("Mismatched morph target counts.");
                    count = targets.Count;
                    foreach (var target in targets)
                    {
                        var delta = Object(target, "morph target");
                        if (delta.Count == 0) throw new InvalidDataException("Empty morph target.");
                        foreach (var pair in delta)
                        {
                            var a = Get(pair.Value, allowZeroInitialized: true);
                            if (pair.Key is not ("POSITION" or "NORMAL" or "TANGENT") ||
                                a.Type != 5126 || a.Count != position.Count || a.Width != 3)
                                throw new InvalidDataException("Mismatched morph target data.");
                        }
                    }
                    var indices = p["indices"] == null ? null : Get(p["indices"]);
                    int n = indices?.Count ?? position.Count;
                    if (indices != null && (indices.Width != 1 || indices.Normalized ||
                        indices.Stride != UnsignedSize(indices.Type)))
                        throw new InvalidDataException("Invalid triangle index accessor.");
                    int copies = instances[meshIndex].Count;
                    if (position.Count > vertexBudget / Math.Max(1, copies))
                        throw new InvalidDataException("Expanded vertex budget exceeded.");
                    vertexBudget -= position.Count * Math.Max(1, copies);
                    if (n % 3 != 0 || n / 3 > triangleBudget / Math.Max(1, copies))
                        throw new InvalidDataException($"Invalid triangle count or avatar exceeds {maxTriangles} triangles.");
                    triangleBudget -= n / 3 * Math.Max(1, copies);
                    report.TriangleCount += n / 3 * copies;
                    foreach (int node in instances[meshIndex])
                    {
                        if (nodes[node]["skin"] != null)
                        {
                            report.HasSkin = true;
                            ValidateWeights(attributes, ((JArray)skins[(int)nodes[node]["skin"]]["joints"]).Count);
                        }
                        if (nodes[node]["weights"] != null && Rows(nodes[node]["weights"], "node weights").Count != count)
                            throw new InvalidDataException("Mismatched node morph weights.");
                    }
                    int Vertex(int offset) => indices == null ? offset : ReadUnsigned(indices.At(offset), indices.Type);
                    Vector3 Point(int row)
                    {
                        if (row >= position.Count) throw new InvalidDataException("Triangle index outside POSITION.");
                        int start = position.At(row);
                        if (start < 0) return Vector3.Zero;
                        return new Vector3(BitConverter.ToSingle(data, start), BitConverter.ToSingle(data, start + 4),
                                           BitConverter.ToSingle(data, start + 8));
                    }
                    void Add(Vector3 point, int node)
                    {
                        var v = Vector3.Transform(point, world[node]);
                        if (!Finite(v)) throw new InvalidDataException("Non-finite transformed position.");
                        lo = Vector3.Min(lo, v);
                        hi = Vector3.Max(hi, v);
                    }
                    // Exporters sometimes split vertices at UV poles, leaving coincident
                    // positions. Manual imports tolerate at most 0.5% per primitive.
                    int allowance = allowDegenerateFaces ? n / 3 / 200 : 0;
                    for (int j = 0; j < n; j += 3)
                    {
                        int ia = Vertex(j), ib = Vertex(j + 1), ic = Vertex(j + 2);
                        if (ia == ib || ib == ic || ic == ia) throw new InvalidDataException("Repeated triangle index.");
                        Vector3 a = Point(ia), b = Point(ib), c = Point(ic);
                        var area = Vector3.Cross(b - a, c - a);
                        if (!Finite(area)) throw new InvalidDataException("Non-finite triangle.");
                        if (area == Vector3.Zero)
                        {
                            if (--allowance < 0) throw new InvalidDataException("Degenerate triangle.");
                            zeroAreaFaces++;
                            continue;
                        }
                        foreach (int node in instances[meshIndex])
                        {
                            Add(a, node);
                            Add(b, node);
                            Add(c, node);
                        }
                    }
                }
                targetCounts[meshIndex] = count.GetValueOrDefault();
                if (mesh["weights"] != null && Rows(mesh["weights"], "mesh weights").Count != count)
                    throw new InvalidDataException("Mismatched mesh weights.");
            }
            if (zeroAreaFaces > 0)
                report.Warn($"Excluded {zeroAreaFaces} zero-area {(zeroAreaFaces == 1 ? "face" : "faces")} from standing measurements.");
            if (!float.IsFinite((hi - lo).LengthSquared()) || hi.Y - lo.Y <= 1e-5f)
                throw new InvalidDataException("No finite standing extent in the selected scene.");
            report.SourceHeight = hi.Y - lo.Y;
            report.SourceFloor = lo.Y;
            report.ReadMetadata(root, world, active, instances, targetCounts);
        }

        static bool Finite(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);

        void ValidateWeights(JObject attrs, int jointCount)
        {
            var joints = Get(attrs["JOINTS_0"]);
            var weights = Get(attrs["WEIGHTS_0"]);
            if (joints.Width != 4 || joints.Type is not (5121 or 5123) || joints.Normalized ||
                weights.Width != 4 || !(weights.Type == 5126 || (weights.Normalized && weights.Type is 5121 or 5123)))
                throw new InvalidDataException("Unsupported joint indices or skin weights.");
            int step = UnsignedSize(joints.Type);
            for (int row = 0; row < joints.Count; row++)
            {
                int j = joints.At(row), w = weights.At(row);
                float sum = 0;
                if (w < 0) throw new InvalidDataException("Unweighted skinned vertex.");
                for (int lane = 0; lane < 4; lane++)
                {
                    if (j >= 0 && ReadUnsigned(j + lane * step, joints.Type) >= jointCount)
                        throw new InvalidDataException("Vertex joint index outside its skin.");
                    float weight = weights.Type == 5126 ? BitConverter.ToSingle(data, w + 4 * lane)
                        : ReadUnsigned(w + lane * UnsignedSize(weights.Type), weights.Type);
                    if (weight < 0) throw new InvalidDataException("Negative skin weight.");
                    sum += weight;
                }
                if (!float.IsFinite(sum) || sum <= 0) throw new InvalidDataException("Unweighted skinned vertex.");
            }
        }

        int ValidateMaterials()
        {
            var images = OptionalRows(root, "images");
            var textures = OptionalRows(root, "textures");
            var samplers = OptionalRows(root, "samplers");
            var materials = OptionalRows(root, "materials");
            foreach (var image in images)
            {
                var view = Slice(image["bufferView"]);
                string mime = (string)image["mimeType"];
                if (view.Length < 8 || !(mime == "image/png" && BitConverter.ToUInt32(data, view.Start) == 0x474e5089 ||
                    mime == "image/jpeg" && data[view.Start] == 0xff && data[view.Start + 1] == 0xd8))
                    throw new InvalidDataException("Expected an embedded PNG or JPEG texture.");
            }
            foreach (var tex in textures)
            {
                Integer(tex["source"], "image index", images.Count);
                if (tex["sampler"] != null) Integer(tex["sampler"], "sampler index", samplers.Count);
            }
            foreach (var mat in materials)
            {
                var obj = Object(mat, "material");
                if (obj["pbrMetallicRoughness"] != null)
                {
                    var pbr = Object(obj["pbrMetallicRoughness"], "PBR material");
                    foreach (string key in new[] { "roughnessFactor", "metallicFactor" })
                        if (pbr[key] != null && Number(pbr[key], key) is < 0f or > 1f)
                            throw new InvalidDataException($"Invalid material {key}.");
                    if (pbr["baseColorFactor"] != null)
                        foreach (float value in Vector(pbr["baseColorFactor"], 4))
                            if (value < 0f || value > 1f) throw new InvalidDataException("Invalid material color.");
                }
                foreach (var property in obj.Descendants())
                {
                    if (property is not JProperty field || !field.Name.EndsWith("Texture", StringComparison.Ordinal)) continue;
                    if (field.Value is not JObject texObj || IsInsideExtras(field, obj)) continue;
                    Integer(texObj["index"], "texture index", textures.Count);
                    if (Optional(texObj["texCoord"], "texture coordinate set") != 0)
                        report.Warn("Vinyl uses UV0. Additional texture coordinate sets are not mapped.");
                }
                var extensions = obj["extensions"];
                if (extensions?["VRMC_materials_mtoon"] != null || extensions?["KHR_materials_unlit"] != null ||
                    (string)obj["alphaMode"] is "MASK" or "BLEND")
                    report.Warn("Vinyl approximates transparent, unlit and MToon materials with opaque shading.");
            }
            return materials.Count;
        }

        static bool IsInsideExtras(JToken token, JObject stopAt)
        {
            for (JToken cur = token.Parent; cur != null && !ReferenceEquals(cur, stopAt); cur = cur.Parent)
                if (cur is JProperty prop && prop.Name == "extras")
                    return true;
            return false;
        }
    }
}
