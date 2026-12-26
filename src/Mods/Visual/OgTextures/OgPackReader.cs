using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using BepInEx;
using UnityEngine;

namespace NonsenseMenu.Mods.Visual.OgTextures
{
    /// <summary>One DDS texture loaded from an OG texture pack.</summary>
    internal sealed class OgPackTexture
    {
        public string Array;
        public string Name;
        public Texture2D Tex;
    }

    /// <summary>Shared loader for the embedded and optional user-added .pack / .zip archives.</summary>
    internal sealed class OgPackReader
    {
        private readonly List<OgPackTexture> _items = new List<OgPackTexture>();

        internal List<OgPackTexture> Items
        {
            get { return _items; }
        }

        internal void Clear()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                Texture2D tex = _items[i].Tex;
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            _items.Clear();
        }

        internal void LoadEmbedded(string resourceName, bool useMipmaps, bool skipGorillaFace)
        {
            try
            {
                using (Stream stream = typeof(OgPackReader).Assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream != null) LoadZip(stream, resourceName, useMipmaps, skipGorillaFace);
                }
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("OG texture pack " + resourceName + " failed: " + e.Message);
            }
        }

        internal void LoadConfigPacks(string folderName, bool useMipmaps, bool skipGorillaFace)
        {
            try
            {
                string root = !string.IsNullOrEmpty(Paths.ConfigPath)
                    ? Paths.ConfigPath
                    : Application.persistentDataPath;
                string dir = Path.Combine(root, folderName);
                Directory.CreateDirectory(dir);

                var files = new List<string>();
                files.AddRange(Directory.GetFiles(dir, "*.pack"));
                files.AddRange(Directory.GetFiles(dir, "*.zip"));
                files.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Count; i++)
                {
                    try
                    {
                        using (FileStream stream = File.OpenRead(files[i]))
                        {
                            LoadZip(stream, Path.GetFileName(files[i]), useMipmaps, skipGorillaFace);
                        }
                    }
                    catch (Exception e)
                    {
                        Plugin.Log?.LogWarning("OG texture pack " + files[i] + " failed: " + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("OG texture pack folder error: " + e.Message);
            }
        }

        internal void LoadZip(Stream stream, string label, bool useMipmaps, bool skipGorillaFace)
        {
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                for (int index = 0; index < zip.Entries.Count; index++)
                {
                    ZipArchiveEntry entry = zip.Entries[index];
                    if (!entry.FullName.EndsWith(".dds", StringComparison.OrdinalIgnoreCase)) continue;

                    string path = entry.FullName.Replace('\\', '/');
                    int slash = path.LastIndexOf('/');
                    string array = slash > 0 ? path.Substring(0, slash) : null;
                    if (array != null && array.IndexOf('/') >= 0)
                        array = array.Substring(array.LastIndexOf('/') + 1);
                    string name = Path.GetFileNameWithoutExtension(path);

                    if (skipGorillaFace &&
                        (name.Equals("gorillaface", StringComparison.OrdinalIgnoreCase) ||
                         name.Equals("gorillatexture", StringComparison.OrdinalIgnoreCase)))
                        continue;

                    byte[] data;
                    using (Stream entryStream = entry.Open())
                    using (var memory = new MemoryStream())
                    {
                        entryStream.CopyTo(memory);
                        data = memory.ToArray();
                    }

                    Texture2D tex = DdsLoader.Load(data, name, useMipmaps);
                    if (tex == null)
                    {
                        Plugin.Log?.LogWarning("OG texture pack " + label + ": " + path + " is not a supported DDS.");
                        continue;
                    }
                    if (!useMipmaps)
                    {
                        tex.filterMode = FilterMode.Point;
                        tex.wrapMode = TextureWrapMode.Repeat;
                        tex.mipMapBias = 2.0f;
                        tex.anisoLevel = 0;
                    }

                    for (int i = _items.Count - 1; i >= 0; i--)
                    {
                        OgPackTexture old = _items[i];
                        if (!old.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!string.Equals(old.Array, array, StringComparison.OrdinalIgnoreCase)) continue;
                        Texture2D oldTex = old.Tex;
                        if (oldTex != null) UnityEngine.Object.Destroy(oldTex);
                        _items.RemoveAt(i);
                    }

                    _items.Add(new OgPackTexture { Array = array, Name = name, Tex = tex });
                }
            }
        }
    }
}
