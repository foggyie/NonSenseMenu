using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using NonsenseMenu.Mods.Core;

namespace NonsenseMenu.Mods.Visual.OgTextures
{
    /// <summary>
    /// Client-side OG Monke Fur textures (from the OGMonkeFur pack): replaces
    /// the body fur, chest face, lava / infected and rock materials on every
    /// gorilla rig and the world. Purely local; originals are backed up and put
    /// back when the mod is switched off.
    /// </summary>
    [PluginToggleable]
    [ModCategory("Visual")]
    public sealed class OgMonkeFurMod : Mod
    {
        private const string ResourceName = "NonsenseMenu.ogmonkefur.pack";
        private const float ScanInterval = 3f;

        private bool _useDarkFur;
        private bool _useLavaRock = true;
        private float _furScale = 2.03f;
        private string _status = "off";

        private readonly OgPackReader _pack = new OgPackReader();
        private readonly Dictionary<string, Texture2D> _byName =
            new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Material, Dictionary<string, Texture>> _origTex =
            new Dictionary<Material, Dictionary<string, Texture>>();
        private readonly Dictionary<Material, Dictionary<string, Vector2>> _origScale =
            new Dictionary<Material, Dictionary<string, Vector2>>();
        private readonly Dictionary<Material, Dictionary<string, Vector2>> _origOffset =
            new Dictionary<Material, Dictionary<string, Vector2>>();
        private readonly Dictionary<Material, KeywordState> _origKeywords =
            new Dictionary<Material, KeywordState>();
        private readonly HashSet<Material> _patched = new HashSet<Material>();

        private struct KeywordState
        {
            public bool Atlas;
            public bool Texture;
        }

        private bool _loaded;
        private float _nextScan;
        private bool _dirty;
        private int _lastRigCount;
        private int _lastMatCount;

        private static FieldInfo _mainSkinField;
        private static FieldInfo _materialsToChangeToField;
        private static FieldInfo _chestMaterialField;
        private static bool _reflectionReady;

        public OgMonkeFurMod()
        {
            Name = "OG Monke Fur";
            isToggle = true;

            AddSetting(ModSetting.Toggle("darkfur", "Dark fur",
                "Use the dark fur pack texture instead of light fur",
                () => _useDarkFur,
                value =>
                {
                    if (_useDarkFur == value) return;
                    _useDarkFur = value;
                    MarkDirty(true);
                }));
            AddSetting(ModSetting.Toggle("lavarock", "Lava & rock",
                "Replace the lava / infected and rock gorilla textures too",
                () => _useLavaRock,
                value =>
                {
                    if (_useLavaRock == value) return;
                    _useLavaRock = value;
                    MarkDirty(true);
                }));
            AddSetting(ModSetting.Slider("furscale", "Fur scale",
                "Body fur UV tiling (the pack is tuned for 2.03x; only change if recommended)",
                0.5f, 4f,
                () => _furScale,
                value =>
                {
                    if (Mathf.Abs(_furScale - value) < 0.001f) return;
                    _furScale = value;
                    MarkDirty(false);
                },
                value => value.ToString("0.00") + "x"));
            AddSetting(ModSetting.Button("apply", "Apply textures",
                "Re-scan rigs and materials now", "Apply", () =>
                {
                    if (!IsActive) return;
                    RestoreAll();
                    ApplyAll();
                }));
            AddSetting(ModSetting.Button("restore", "Restore originals",
                "Put every material back the way it was and switch the mod off", "Restore", () =>
                {
                    RestoreAll();
                    if (Enabled) SetEnabled(false);
                    _status = "originals restored";
                }));
            AddSetting(ModSetting.Info("status", "Status",
                "How many rigs and materials are using the pack", () => _status));
        }

        public override void OnEnable()
        {
            EnsureLoaded();
            ResolveReflection();
            _dirty = false;
            ApplyAll();
            _nextScan = Time.unscaledTime + ScanInterval;
        }

        public override void OnDisable()
        {
            RestoreAll();
            _pack.Clear();
            _byName.Clear();
            _loaded = false;
            _status = "off";
        }

        public override void Update()
        {
            if (!Enabled || !IsActive) return;
            if (_dirty)
            {
                _dirty = false;
                RestoreAll();
                ApplyAll();
                _nextScan = Time.unscaledTime + ScanInterval;
                return;
            }
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + ScanInterval;
            ApplyAll();
        }

        private void MarkDirty(bool restoreFirst)
        {
            if (restoreFirst) _dirty = true;
            if (!Enabled || !IsActive) return;
            if (restoreFirst)
            {
                RestoreAll();
                ApplyAll();
                _nextScan = Time.unscaledTime + ScanInterval;
            }
            else
            {
                ApplyAll();
            }
        }

        private void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _pack.Clear();
            _byName.Clear();
            _pack.LoadEmbedded(ResourceName, false, true);
            _pack.LoadConfigPacks("OGMonkeFur", false, true);

            List<OgPackTexture> items = _pack.Items;
            for (int i = 0; i < items.Count; i++)
            {
                OgPackTexture item = items[i];
                if (item.Array != null) continue;
                _byName[item.Name] = item.Tex;
            }
        }

        private Texture2D GetTex(string name)
        {
            Texture2D tex;
            return _byName.TryGetValue(name, out tex) ? tex : null;
        }

        private static void ResolveReflection()
        {
            if (_reflectionReady) return;
            _reflectionReady = true;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _mainSkinField = typeof(VRRig).GetField("mainSkin", flags);
            _materialsToChangeToField = typeof(VRRig).GetField("materialsToChangeTo", flags);
            _chestMaterialField = typeof(VRRig).GetField("chestMaterial", flags);
        }

        private void ApplyAll()
        {
            if (_pack.Items.Count == 0)
            {
                _status = "pack missing";
                return;
            }

            Texture2D bodyTex = GetTex(_useDarkFur ? "darkfur" : "lightfur");
            Texture2D chestTex = GetTex("gorillachestface");
            Texture2D lavaTex = _useLavaRock ? (GetTex("lavasmall") ?? GetTex("lava")) : null;
            Texture2D rockTex = _useLavaRock ? GetTex("dirtstones") : null;
            var bodyScale = new Vector2(_furScale, _furScale);

            int rigCount = 0;

            try
            {
                UnityEngine.Object[] rigObjects = Resources.FindObjectsOfTypeAll(typeof(VRRig));
                for (int r = 0; r < rigObjects.Length; r++)
                {
                    VRRig rig = rigObjects[r] as VRRig;
                    if (rig == null) continue;
                    rigCount++;

                    if (_materialsToChangeToField != null)
                    {
                        var mats = _materialsToChangeToField.GetValue(rig) as Material[];
                        if (mats != null)
                        {
                            for (int i = 0; i < mats.Length; i++)
                            {
                                Material m = mats[i];
                                if (m == null) continue;
                                if (i == 0 && bodyTex != null)
                                    ApplyToMaterial(m, bodyTex, bodyScale, "rig:body");
                                else if (i == 1 && rockTex != null)
                                    ApplyToMaterial(m, rockTex, Vector2.one, "rig:rock");
                                else if (lavaTex != null && (i == 2 ||
                                         m.name.Equals("infected", StringComparison.OrdinalIgnoreCase) ||
                                         m.name.Equals("infected (Instance)", StringComparison.OrdinalIgnoreCase)))
                                    ApplyToMaterial(m, lavaTex, new Vector2(3f, 3f), "rig:lava");
                            }
                        }
                    }

                    if (_mainSkinField != null)
                    {
                        var smr = _mainSkinField.GetValue(rig) as SkinnedMeshRenderer;
                        if (smr != null)
                        {
                            Material[] shared = smr.sharedMaterials;
                            if (shared != null)
                            {
                                for (int i = 0; i < shared.Length; i++)
                                {
                                    Material m = shared[i];
                                    if (m != null)
                                        ClassifyAndApply(m, bodyTex, chestTex, lavaTex, rockTex, bodyScale);
                                }
                            }
                        }
                    }

                    if (_chestMaterialField != null && chestTex != null)
                    {
                        var cm = _chestMaterialField.GetValue(rig) as Material;
                        if (cm != null) ApplyToMaterial(cm, chestTex, Vector2.one, "rig:chest");
                    }
                }

                Material[] allMaterials = Resources.FindObjectsOfTypeAll<Material>();
                for (int i = 0; i < allMaterials.Length; i++)
                {
                    Material m = allMaterials[i];
                    if (m != null)
                        ClassifyAndApply(m, bodyTex, chestTex, lavaTex, rockTex, bodyScale);
                }
            }
            catch (Exception e)
            {
                Plugin.Log?.LogWarning("OG Monke Fur scan failed: " + e.Message);
            }

            _lastRigCount = rigCount;
            _lastMatCount = _patched.Count;
            _status = _lastRigCount + " rigs, " + _lastMatCount + " materials";
        }

        private void ClassifyAndApply(Material m, Texture2D bodyTex, Texture2D chestTex,
            Texture2D lavaTex, Texture2D rockTex, Vector2 bodyScale)
        {
            string n = (m.name ?? string.Empty).Replace(" (Instance)", string.Empty)
                .Replace("(Clone)", string.Empty).Trim();

            if (Contains(n, "gorillaface") || Contains(n, "Soda") || Contains(n, "Glider") ||
                Contains(n, "DashYoyo") || Contains(n, "Stilt") || Contains(n, "LavaLamp"))
                return;

            if (lavaTex != null && n.Equals("infected", StringComparison.OrdinalIgnoreCase))
            {
                ApplyToMaterial(m, lavaTex, new Vector2(3f, 3f), "lava");
                return;
            }
            if (rockTex != null && n.Equals("It", StringComparison.OrdinalIgnoreCase))
            {
                ApplyToMaterial(m, rockTex, Vector2.one, "rock");
                return;
            }
            if (chestTex != null && n.Equals("gorillachestface", StringComparison.OrdinalIgnoreCase))
            {
                ApplyToMaterial(m, chestTex, Vector2.one, "chest");
                return;
            }
            if (bodyTex != null && (
                n.Equals("gorilla_body", StringComparison.OrdinalIgnoreCase) ||
                n.Equals("lightfur", StringComparison.OrdinalIgnoreCase) ||
                n.Equals("darkfur", StringComparison.OrdinalIgnoreCase) ||
                n.Equals("darkfurUpdate", StringComparison.OrdinalIgnoreCase) ||
                n.Equals("gorillafur", StringComparison.OrdinalIgnoreCase)))
            {
                ApplyToMaterial(m, bodyTex, bodyScale, "body");
            }
        }

        private void ApplyToMaterial(Material m, Texture2D tex, Vector2 scale, string tag)
        {
            bool hit = false;
            if (m.HasProperty("_BaseMap"))
            {
                SetMatTex(m, "_BaseMap", tex, scale);
                hit = true;
            }
            if (m.HasProperty("_MainTex"))
            {
                SetMatTex(m, "_MainTex", tex, scale);
                hit = true;
            }
            if (hit) return;

            string[] names = m.GetTexturePropertyNames();
            for (int i = 0; i < names.Length; i++)
            {
                string prop = names[i];
                if (Contains(prop, "normal") || Contains(prop, "bump") || Contains(prop, "mask") ||
                    Contains(prop, "metal") || Contains(prop, "rough") || Contains(prop, "ao") ||
                    Contains(prop, "emission"))
                    continue;
                SetMatTex(m, prop, tex, scale);
            }
        }

        private void SetMatTex(Material m, string prop, Texture2D tex, Vector2 scale)
        {
            Texture current = m.GetTexture(prop);
            Vector2 currentScale = m.GetTextureScale(prop);
            Vector2 currentOffset = m.GetTextureOffset(prop);
            bool needKeyword = m.IsKeywordEnabled("_USE_TEX_ARRAY_ATLAS") || !m.IsKeywordEnabled("_USE_TEXTURE");
            if (current == tex && currentScale == scale && currentOffset == Vector2.zero && !needKeyword) return;

            Dictionary<string, Texture> texMap;
            if (!_origTex.TryGetValue(m, out texMap))
            {
                texMap = new Dictionary<string, Texture>(StringComparer.Ordinal);
                _origTex[m] = texMap;
            }
            if (!texMap.ContainsKey(prop)) texMap[prop] = current;

            Dictionary<string, Vector2> scaleMap;
            if (!_origScale.TryGetValue(m, out scaleMap))
            {
                scaleMap = new Dictionary<string, Vector2>(StringComparer.Ordinal);
                _origScale[m] = scaleMap;
            }
            if (!scaleMap.ContainsKey(prop)) scaleMap[prop] = currentScale;

            Dictionary<string, Vector2> offsetMap;
            if (!_origOffset.TryGetValue(m, out offsetMap))
            {
                offsetMap = new Dictionary<string, Vector2>(StringComparer.Ordinal);
                _origOffset[m] = offsetMap;
            }
            if (!offsetMap.ContainsKey(prop)) offsetMap[prop] = currentOffset;

            KeywordState keywords;
            if (!_origKeywords.TryGetValue(m, out keywords))
            {
                keywords = new KeywordState
                {
                    Atlas = m.IsKeywordEnabled("_USE_TEX_ARRAY_ATLAS"),
                    Texture = m.IsKeywordEnabled("_USE_TEXTURE")
                };
                _origKeywords[m] = keywords;
            }

            if (m.IsKeywordEnabled("_USE_TEX_ARRAY_ATLAS")) m.DisableKeyword("_USE_TEX_ARRAY_ATLAS");
            if (!m.IsKeywordEnabled("_USE_TEXTURE")) m.EnableKeyword("_USE_TEXTURE");

            m.SetTexture(prop, tex);
            m.SetTextureScale(prop, scale);
            m.SetTextureOffset(prop, Vector2.zero);
            _patched.Add(m);
        }

        private void RestoreAll()
        {
            foreach (KeyValuePair<Material, Dictionary<string, Texture>> pair in _origTex)
            {
                Material m = pair.Key;
                if (m == null) continue;
                foreach (KeyValuePair<string, Texture> entry in pair.Value)
                {
                    try { m.SetTexture(entry.Key, entry.Value); } catch { }
                }
            }
            foreach (KeyValuePair<Material, Dictionary<string, Vector2>> pair in _origScale)
            {
                Material m = pair.Key;
                if (m == null) continue;
                foreach (KeyValuePair<string, Vector2> entry in pair.Value)
                {
                    try { m.SetTextureScale(entry.Key, entry.Value); } catch { }
                }
            }
            foreach (KeyValuePair<Material, Dictionary<string, Vector2>> pair in _origOffset)
            {
                Material m = pair.Key;
                if (m == null) continue;
                foreach (KeyValuePair<string, Vector2> entry in pair.Value)
                {
                    try { m.SetTextureOffset(entry.Key, entry.Value); } catch { }
                }
            }
            foreach (KeyValuePair<Material, KeywordState> pair in _origKeywords)
            {
                Material m = pair.Key;
                if (m == null) continue;
                try
                {
                    if (pair.Value.Atlas) m.EnableKeyword("_USE_TEX_ARRAY_ATLAS");
                    else m.DisableKeyword("_USE_TEX_ARRAY_ATLAS");
                    if (pair.Value.Texture) m.EnableKeyword("_USE_TEXTURE");
                    else m.DisableKeyword("_USE_TEXTURE");
                }
                catch { }
            }

            _origTex.Clear();
            _origScale.Clear();
            _origOffset.Clear();
            _origKeywords.Clear();
            _patched.Clear();
            _lastMatCount = 0;
        }

        private static bool Contains(string haystack, string needle)
        {
            return haystack != null && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
