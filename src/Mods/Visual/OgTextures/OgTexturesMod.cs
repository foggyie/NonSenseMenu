using System;
using System.Collections.Generic;
using UnityEngine;
using NonsenseMenu.Mods.Core;

namespace NonsenseMenu.Mods.Visual.OgTextures
{
    /// <summary>
    /// Client-side OG world textures (from the OGTextures pack). Entries inside
    /// a folder replace the best-matching slice of the matching texture array
    /// (found by image similarity, since slice numbers change between game
    /// updates); entries without a folder replace the same-named game texture
    /// directly or swap it in materials. Originals are backed up and restored
    /// when the mod is switched off. Nothing is sent over the network.
    /// </summary>
    [PluginToggleable]
    [ModCategory("Visual")]
    public sealed class OgTexturesMod : Mod
    {
        private const string ResourceName = "NonsenseMenu.ogtextures.pack";
        private const float ScanInterval = 4f;

        private sealed class Group
        {
            public string Name;
            public readonly List<OgPackTexture> Items = new List<OgPackTexture>();
        }

        private sealed class Patch
        {
            public Texture Target;
            public int Element;
            public Texture2D Backup;
            public OgPackTexture Src;
        }

        private sealed class SliceScore
        {
            public OgPackTexture Item;
            public int Slice;
            public float Score;
        }

        private float _minScore = 0.35f;
        private string _overrides = string.Empty;
        private string _status = "off";

        private readonly OgPackReader _pack = new OgPackReader();
        private readonly List<Group> _groups = new List<Group>();
        private readonly Dictionary<string, Group> _groupByName =
            new Dictionary<string, Group>(StringComparer.OrdinalIgnoreCase);
        private readonly List<OgPackTexture> _singles = new List<OgPackTexture>();
        private readonly List<Patch> _patches = new List<Patch>();
        private readonly Dictionary<Material, Dictionary<string, Texture>> _swapped =
            new Dictionary<Material, Dictionary<string, Texture>>();
        private readonly HashSet<int> _doneTargets = new HashSet<int>();

        private bool _loaded;
        private bool _dirty;
        private float _nextApply;
        private int _swappedCount;

        public OgTexturesMod()
        {
            Name = "OG World Textures";
            isToggle = true;

            AddSetting(ModSetting.Slider("minscore", "Match threshold",
                "How similar an array slice must be (0-1) to be replaced (0.35 is the pack default)",
                0f, 1f,
                () => _minScore,
                value =>
                {
                    if (Mathf.Abs(_minScore - value) < 0.001f) return;
                    _minScore = value;
                    MarkDirty();
                },
                value => value.ToString("0.00")));
            AddSetting(ModSetting.Text("overrides", "Fixed slice map",
                "Optional name=slice overrides if image matching picks the wrong slice, e.g. forestatlas=4;stump=9",
                () => _overrides,
                value =>
                {
                    string next = value ?? string.Empty;
                    if (_overrides == next) return;
                    _overrides = next;
                    MarkDirty();
                }));
            AddSetting(ModSetting.Button("apply", "Apply textures",
                "Re-match and re-apply the pack now", "Apply", () =>
                {
                    if (!IsActive) return;
                    RestoreAll();
                    ApplyAll();
                }));
            AddSetting(ModSetting.Button("restore", "Restore originals",
                "Put every patched array slice, texture and material back and switch the mod off", "Restore", () =>
                {
                    RestoreAll();
                    if (Enabled) SetEnabled(false);
                    _status = "originals restored";
                }));
            AddSetting(ModSetting.Button("reload", "Reload packs",
                "Reload the embedded pack and any user packs in BepInEx\\config\\OGTextures", "Reload", ReloadPacks));
            AddSetting(ModSetting.Info("status", "Status",
                "How many slices and material textures are replaced", () => _status));
        }

        public override void OnEnable()
        {
            EnsureLoaded();
            _dirty = false;
            ApplyAll();
            _nextApply = Time.unscaledTime + ScanInterval;
        }

        public override void OnDisable()
        {
            RestoreAll();
            _pack.Clear();
            _groups.Clear();
            _groupByName.Clear();
            _singles.Clear();
            _loaded = false;
            _status = "off";
        }

        public override void Update()
        {
            if (!Enabled || !IsActive) return;
            if (Time.unscaledTime < _nextApply) return;
            _nextApply = Time.unscaledTime + ScanInterval;
            if (_dirty)
            {
                _dirty = false;
                RestoreAll();
            }
            ApplyAll();
        }

        private void MarkDirty()
        {
            _dirty = true;
            if (Enabled && IsActive)
                _nextApply = Mathf.Min(_nextApply, Time.unscaledTime + 0.35f);
        }

        private void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            LoadPacks();
        }

        private void LoadPacks()
        {
            _pack.Clear();
            _groups.Clear();
            _groupByName.Clear();
            _singles.Clear();

            _pack.LoadEmbedded(ResourceName, true, false);
            _pack.LoadConfigPacks("OGTextures", true, false);

            List<OgPackTexture> items = _pack.Items;
            for (int i = 0; i < items.Count; i++)
            {
                OgPackTexture item = items[i];
                if (item.Array == null)
                {
                    _singles.Add(item);
                    continue;
                }
                Group group;
                if (!_groupByName.TryGetValue(item.Array, out group))
                {
                    group = new Group { Name = item.Array };
                    _groupByName[item.Array] = group;
                    _groups.Add(group);
                }
                group.Items.Add(item);
            }
        }

        private void ReloadPacks()
        {
            if (!Enabled || !IsActive) return;
            RestoreAll();
            LoadPacks();
            ApplyAll();
            _nextApply = Time.unscaledTime + ScanInterval;
        }

        private void ApplyAll()
        {
            if (_pack.Items.Count == 0)
            {
                _status = "pack missing";
                return;
            }

            try
            {
                if (_groups.Count > 0)
                {
                    Texture2DArray[] arrays = Resources.FindObjectsOfTypeAll<Texture2DArray>();
                    for (int i = 0; i < arrays.Length; i++)
                    {
                        Texture2DArray arr = arrays[i];
                        if (arr == null) continue;
                        Group group;
                        if (!_groupByName.TryGetValue(arr.name, out group)) continue;
                        ApplyArray(arr, group.Items);
                    }
                }

                for (int i = 0; i < _singles.Count; i++)
                    ApplySingle(_singles[i]);
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("OG Textures apply failed: " + e.Message);
            }

            _status = _patches.Count + " slices, " + _swappedCount + " material refs";
        }

        private void ApplyArray(Texture2DArray arr, List<OgPackTexture> items)
        {
            int key = arr.GetInstanceID();
            if (_doneTargets.Contains(key)) return;
            _doneTargets.Add(key);

            var fits = new List<OgPackTexture>();
            for (int i = 0; i < items.Count; i++)
            {
                OgPackTexture item = items[i];
                if (item.Tex == null) continue;
                if (item.Tex.width != arr.width || item.Tex.height != arr.height) continue;
                int blockBytes = DdsLoader.BlockBytes(arr.format);
                if (blockBytes == 0 || DdsLoader.BlockBytes(item.Tex.format) != blockBytes) continue;
                fits.Add(item);
            }
            if (fits.Count == 0 || arr.depth <= 0) return;

            Dictionary<OgPackTexture, int> map = MatchSlices(arr, fits);
            foreach (KeyValuePair<OgPackTexture, int> pair in map)
            {
                OgPackTexture item = pair.Key;
                int slice = pair.Value;
                if (slice < 0 || slice >= arr.depth) continue;

                var backup = new Texture2D(arr.width, arr.height, arr.format, arr.mipmapCount, false);
                backup.Apply(false, false);
                for (int m = 0; m < arr.mipmapCount; m++)
                    Graphics.CopyTexture(arr, slice, m, backup, 0, m);

                var patch = new Patch
                {
                    Target = arr,
                    Element = slice,
                    Backup = backup,
                    Src = item
                };
                _patches.Add(patch);
                Write(patch);
                Plugin.Log?.LogInfo("OG Textures: " + arr.name + " slice " + slice + " <- " + item.Name);
            }
        }

        private Dictionary<OgPackTexture, int> MatchSlices(Texture2DArray arr, List<OgPackTexture> items)
        {
            var result = new Dictionary<OgPackTexture, int>();
            Dictionary<string, int> fixedMap = ParseOverrides();
            var taken = new HashSet<int>();

            for (int i = 0; i < items.Count; i++)
            {
                OgPackTexture item = items[i];
                int slice;
                if (fixedMap.TryGetValue(item.Name, out slice) && slice >= 0 && slice < arr.depth)
                {
                    result[item] = slice;
                    taken.Add(slice);
                }
            }

            var rest = new List<OgPackTexture>();
            for (int i = 0; i < items.Count; i++)
            {
                if (!result.ContainsKey(items[i])) rest.Add(items[i]);
            }
            if (rest.Count == 0) return result;

            int mips = arr.mipmapCount;
            for (int i = 0; i < rest.Count; i++)
            {
                int itemMips = rest[i].Tex.mipmapCount;
                if (itemMips < mips) mips = itemMips;
            }
            if (mips < 1) mips = 1;
            int mip = 0;
            while (mip + 1 < mips &&
                   (arr.width >> (mip + 1)) >= 32 &&
                   (arr.height >> (mip + 1)) >= 32)
                mip++;
            int tw = Math.Max(1, arr.width >> mip);
            int th = Math.Max(1, arr.height >> mip);

            var sliceThumbs = new float[arr.depth][];
            for (int s = 0; s < arr.depth; s++)
                sliceThumbs[s] = Thumb(arr, s, mip, tw, th, arr.format);

            var scores = new List<SliceScore>();
            for (int i = 0; i < rest.Count; i++)
            {
                OgPackTexture item = rest[i];
                float[] thumb = Thumb(item.Tex, 0, mip, tw, th, item.Tex.format);
                for (int s = 0; s < arr.depth; s++)
                {
                    scores.Add(new SliceScore
                    {
                        Item = item,
                        Slice = s,
                        Score = Similarity(thumb, sliceThumbs[s])
                    });
                }
            }
            scores.Sort((a, b) => b.Score.CompareTo(a.Score));

            for (int i = 0; i < scores.Count; i++)
            {
                SliceScore entry = scores[i];
                if (result.ContainsKey(entry.Item) || taken.Contains(entry.Slice)) continue;
                if (entry.Score < _minScore)
                {
                    result[entry.Item] = -1;
                    continue;
                }
                result[entry.Item] = entry.Slice;
                taken.Add(entry.Slice);
            }

            var rejected = new List<OgPackTexture>();
            foreach (KeyValuePair<OgPackTexture, int> pair in result)
            {
                if (pair.Value < 0) rejected.Add(pair.Key);
            }
            for (int i = 0; i < rejected.Count; i++) result.Remove(rejected[i]);
            return result;
        }

        private Dictionary<string, int> ParseOverrides()
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string text = _overrides ?? string.Empty;
            string[] parts = text.Split(';', ',');
            for (int i = 0; i < parts.Length; i++)
            {
                string[] pair = parts[i].Split('=');
                if (pair.Length != 2) continue;
                int value;
                if (!int.TryParse(pair[1].Trim(), out value)) continue;
                string key = pair[0].Trim();
                if (key.Length > 0) map[key] = value;
            }
            return map;
        }

        private void ApplySingle(OgPackTexture item)
        {
            Texture2D source = item.Tex;
            if (source == null) return;

            // 1) Same name, size and block layout as a loaded game texture: copy
            //    straight into it so every material using it sees the pack.
            Texture2D[] textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            for (int i = 0; i < textures.Length; i++)
            {
                Texture2D target = textures[i];
                if (target == null || target == source) continue;
                if (!target.name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)) continue;
                int key = target.GetInstanceID();
                if (_doneTargets.Contains(key)) continue;
                if (target.width != source.width || target.height != source.height) continue;
                if (DdsLoader.BlockBytes(target.format) != DdsLoader.BlockBytes(source.format)) continue;

                _doneTargets.Add(key);
                var backup = new Texture2D(target.width, target.height, target.format, target.mipmapCount, false);
                backup.Apply(false, false);
                for (int m = 0; m < target.mipmapCount; m++)
                    Graphics.CopyTexture(target, 0, m, backup, 0, m);

                var patch = new Patch
                {
                    Target = target,
                    Element = 0,
                    Backup = backup,
                    Src = item
                };
                _patches.Add(patch);
                Write(patch);
            }

            // 2) Any material texture slot still pointing at a same-named texture
            //    gets the pack texture swapped in directly.
            Material[] materials = Resources.FindObjectsOfTypeAll<Material>();
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;
                string[] props = material.GetTexturePropertyNames();
                for (int p = 0; p < props.Length; p++)
                {
                    string prop = props[p];
                    Texture current = material.GetTexture(prop);
                    if (current == null || current == source) continue;
                    if (!current.name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)) continue;
                    if (_doneTargets.Contains(current.GetInstanceID())) continue;

                    Dictionary<string, Texture> originals;
                    if (!_swapped.TryGetValue(material, out originals))
                    {
                        originals = new Dictionary<string, Texture>(StringComparer.Ordinal);
                        _swapped[material] = originals;
                    }
                    if (!originals.ContainsKey(prop))
                    {
                        originals[prop] = current;
                        _swappedCount++;
                    }
                    material.SetTexture(prop, source);
                }
            }
        }

        private static void Write(Patch patch)
        {
            if (patch == null || patch.Src == null || patch.Src.Tex == null || patch.Target == null) return;
            int mips = Math.Min(patch.Src.Tex.mipmapCount, patch.Target.mipmapCount);
            for (int m = 0; m < mips; m++)
                Graphics.CopyTexture(patch.Src.Tex, 0, m, patch.Target, patch.Element, m);
        }

        private void RestoreAll()
        {
            for (int i = 0; i < _patches.Count; i++)
            {
                Patch patch = _patches[i];
                if (patch.Target != null && patch.Backup != null)
                {
                    int mips = Math.Min(patch.Backup.mipmapCount, patch.Target.mipmapCount);
                    for (int m = 0; m < mips; m++)
                    {
                        try { Graphics.CopyTexture(patch.Backup, 0, m, patch.Target, patch.Element, m); }
                        catch (Exception) { }
                    }
                }
                if (patch.Backup != null) UnityEngine.Object.Destroy(patch.Backup);
            }
            _patches.Clear();

            foreach (KeyValuePair<Material, Dictionary<string, Texture>> pair in _swapped)
            {
                Material material = pair.Key;
                if (material == null) continue;
                foreach (KeyValuePair<string, Texture> entry in pair.Value)
                {
                    try { material.SetTexture(entry.Key, entry.Value); } catch (Exception) { }
                }
            }
            _swapped.Clear();
            _swappedCount = 0;
            _doneTargets.Clear();
        }

        // ---------------------------------------------------------------- Image comparison

        // Small thumbnail of one mip level as flat RGB floats, read back through
        // the GPU because compressed game textures are not CPU readable.
        private static float[] Thumb(Texture src, int element, int mip, int w, int h, TextureFormat format)
        {
            var tmp = new Texture2D(w, h, format, false, false);
            RenderTexture rt = null;
            Texture2D read = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                tmp.Apply(false, false);
                Graphics.CopyTexture(src, element, mip, tmp, 0, 0);
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(tmp, rt);
                RenderTexture.active = rt;
                read = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                read.Apply();
                Color32[] px = read.GetPixels32();
                var values = new float[px.Length * 3];
                for (int i = 0; i < px.Length; i++)
                {
                    values[i * 3] = px[i].r;
                    values[i * 3 + 1] = px[i].g;
                    values[i * 3 + 2] = px[i].b;
                }
                return values;
            }
            finally
            {
                RenderTexture.active = previous;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (read != null) UnityEngine.Object.Destroy(read);
                UnityEngine.Object.Destroy(tmp);
            }
        }

        // Mean per-channel correlation: matching layout scores high, hue shifts
        // barely matter.
        private static float Similarity(float[] a, float[] b)
        {
            float sum = 0f;
            for (int c = 0; c < 3; c++)
            {
                double ma = 0, mb = 0;
                int n = 0;
                for (int i = c; i < a.Length; i += 3)
                {
                    ma += a[i];
                    mb += b[i];
                    n++;
                }
                if (n == 0) continue;
                ma /= n;
                mb /= n;
                double cov = 0, va = 0, vb = 0;
                for (int i = c; i < a.Length; i += 3)
                {
                    double da = a[i] - ma;
                    double db = b[i] - mb;
                    cov += da * db;
                    va += da * da;
                    vb += db * db;
                }
                sum += (va < 1e-6 || vb < 1e-6) ? 0f : (float)(cov / Math.Sqrt(va * vb));
            }
            return sum / 3f;
        }
    }
}
