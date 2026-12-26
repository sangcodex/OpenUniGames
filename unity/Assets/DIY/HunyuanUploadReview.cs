// Local preview of a single proposed submission. No stored consent and no network I/O.
using System;
using System.IO;
using System.Security;
using OpenCampus.Embodiment;
using UnityEngine;

namespace OpenCampus.DIY
{
    /// <summary>The decoded preview is valid only until the confirmation callback returns.</summary>
    public sealed class HunyuanUploadReview
    {
        public string Gateway { get; }
        public string Prompt { get; }
        public string ImageName { get; }
        public int ImageBytes { get; }
        public Texture2D Preview { get; private set; }

        internal HunyuanUploadReview(string gateway, string prompt, string imageName, int size, Texture2D preview)
        {
            Gateway = gateway;
            Prompt = prompt;
            ImageName = imageName;
            ImageBytes = size;
            Preview = preview;
        }

        internal void Release()
        {
            if (Preview != null) EmbodimentUnityObject.DestroySafe(Preview);
            Preview = null;
        }

        // Decode only bounded, local images. Re-encoding pixels omits EXIF, GPS, comments and
        // trailing file data. The confirmed payload never reopens the file after preview.
        internal static string ReadImage(string path, int limit, out Texture2D preview, out byte[] encoded)
        {
            preview = null;
            encoded = null;
            Texture2D texture = null;
            try
            {
                if (!Path.IsPathFullyQualified(path) || path.Replace('\\', '/').StartsWith("//", StringComparison.Ordinal))
                    return Hunyuan3DRuntimeClient.CodeImageNotFound;
                string ext = Path.GetExtension(path).ToLowerInvariant();
                bool png = ext == ".png";
                if (!png && ext != ".jpg" && ext != ".jpeg")
                    return Hunyuan3DRuntimeClient.CodeImageUnsupportedFormat;
                byte[] data;
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var reader = new BinaryReader(file))
                {
                    long size = file.Length;
                    if (size <= 0 || size > limit) return Hunyuan3DRuntimeClient.CodeImageTooLarge;
                    data = reader.ReadBytes((int)size);
                    if (data.Length != size) return Hunyuan3DRuntimeClient.CodeImageCorrupt;
                }

                if (!Dimensions(data, png, out int width, out int height))
                    return Hunyuan3DRuntimeClient.CodeImageCorrupt;
                if (width > 8192 || height > 8192 || (long)width * height > 16_000_000L)
                    return Hunyuan3DRuntimeClient.CodeImageTooLarge;

                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, data) || texture.width != width || texture.height != height)
                    return Hunyuan3DRuntimeClient.CodeImageCorrupt;
                encoded = png ? ImageConversion.EncodeToPNG(texture) : ImageConversion.EncodeToJPG(texture, 93);
                if (encoded == null || encoded.Length == 0) return Hunyuan3DRuntimeClient.CodeImageCorrupt;
                if (encoded.Length > limit) return Hunyuan3DRuntimeClient.CodeImageTooLarge;
                preview = texture;
                texture = null;
                return "";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
            {
                return Hunyuan3DRuntimeClient.CodeImageNotFound;
            }
            catch (UnityException)
            {
                return Hunyuan3DRuntimeClient.CodeImageCorrupt;
            }
            finally
            {
                if (texture != null) EmbodimentUnityObject.DestroySafe(texture);
            }
        }

        static int U16(byte[] b, int i) => (b[i] << 8) | b[i + 1];

        // Bound decompression before handing the data to Unity's full image decoder.
        internal static bool Dimensions(byte[] b, bool png, out int width, out int height)
        {
            width = height = 0;
            if (b == null || b.Length < 24) return false;
            if (png)
            {
                if (U16(b, 0) != 0x8950 || U16(b, 2) != 0x4e47 || U16(b, 4) != 0x0d0a ||
                    U16(b, 6) != 0x1a0a || U16(b, 8) != 0 || U16(b, 10) != 13 ||
                    U16(b, 12) != 0x4948 || U16(b, 14) != 0x4452) return false;
                width = U16(b, 16) << 16 | U16(b, 18);
                height = U16(b, 20) << 16 | U16(b, 22);
                return width > 0 && height > 0;
            }

            if (U16(b, 0) != 0xffd8) return false;
            int offset = 2;
            while (offset + 4 <= b.Length && b[offset] == 0xff)
            {
                while (offset < b.Length && b[offset] == 0xff) offset++;
                if (offset + 3 > b.Length) return false;
                int marker = b[offset++];
                int length = U16(b, offset);
                if (length < 2 || offset + length > b.Length || marker == 0xda || marker == 0xd9) return false;
                if (marker is 0xc0 or 0xc1 or 0xc2)
                {
                    if (length < 8) return false;
                    height = U16(b, offset + 3);
                    width = U16(b, offset + 5);
                    return width > 0 && height > 0;
                }
                offset += length;
            }
            return false;
        }
    }
}
