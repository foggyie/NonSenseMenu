using System;
using UnityEngine;

namespace NonsenseMenu.Mods.Visual.OgTextures
{
    /// <summary>
    /// Minimal DDS reader for the compressed formats used by Gorilla Tag's
    /// texture packs: DXT1 / DXT5, and DX10 BC4 / BC5 / BC7. The file bytes are
    /// handed straight to Unity as raw texture data, so no CPU decode is needed.
    /// </summary>
    internal static class DdsLoader
    {
        internal static int BlockBytes(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.DXT1:
                case TextureFormat.BC4:
                    return 8;
                case TextureFormat.DXT5:
                case TextureFormat.BC5:
                case TextureFormat.BC6H:
                case TextureFormat.BC7:
                    return 16;
                default:
                    return 0;
            }
        }

        internal static Texture2D Load(byte[] data, string name, bool useMipmaps)
        {
            if (data == null || data.Length < 128) return null;
            if (data[0] != 'D' || data[1] != 'D' || data[2] != 'S' || data[3] != ' ') return null;

            int height = BitConverter.ToInt32(data, 12);
            int width = BitConverter.ToInt32(data, 16);
            int mips = Math.Max(1, BitConverter.ToInt32(data, 28));
            if (width <= 0 || height <= 0) return null;

            string fourcc = System.Text.Encoding.ASCII.GetString(data, 84, 4);
            int offset = 128;
            TextureFormat format;
            bool linear = false;
            if (fourcc == "DX10")
            {
                if (data.Length < 148) return null;
                int dxgi = BitConverter.ToInt32(data, 128);
                offset = 148;
                switch (dxgi)
                {
                    case 98:
                    case 99:
                        format = TextureFormat.BC7;
                        break;
                    case 71:
                    case 72:
                        format = TextureFormat.DXT1;
                        break;
                    case 77:
                    case 78:
                        format = TextureFormat.DXT5;
                        break;
                    case 80:
                        format = TextureFormat.BC4;
                        linear = true;
                        break;
                    case 83:
                        format = TextureFormat.BC5;
                        linear = true;
                        break;
                    default:
                        return null;
                }
            }
            else if (fourcc == "DXT1")
            {
                format = TextureFormat.DXT1;
            }
            else if (fourcc == "DXT5")
            {
                format = TextureFormat.DXT5;
            }
            else
            {
                return null;
            }

            int blockBytes = BlockBytes(format);
            if (blockBytes == 0) return null;

            int maxMips = useMipmaps ? mips : 1;
            long size = 0;
            int have = 0;
            for (int m = 0; m < maxMips; m++)
            {
                long level = Level(width, height, m, blockBytes);
                if (offset + size + level > data.Length) break;
                size += level;
                have++;
            }
            if (have == 0) return null;

            var texture = new Texture2D(width, height, format, have, linear)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var raw = new byte[size];
            Buffer.BlockCopy(data, offset, raw, 0, (int)size);
            texture.LoadRawTextureData(raw);
            texture.Apply(false, true);
            UnityEngine.Object.DontDestroyOnLoad(texture);
            return texture;
        }

        private static long Level(int width, int height, int mip, int blockBytes)
        {
            int mw = Math.Max(1, width >> mip);
            int mh = Math.Max(1, height >> mip);
            return (long)((mw + 3) / 4) * ((mh + 3) / 4) * blockBytes;
        }
    }
}
