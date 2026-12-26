using System;
using System.Collections.Generic;
using System.Globalization;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class XerxMenu
    {
        // -----------------------------------------------------------------
        // Mod settings page helpers
        // -----------------------------------------------------------------
        private static readonly string[] PopularWords =
        {
            "Fly", "Speed", "ESP", "Platforms", "Tag", "Ghost", "Noclip", "Arms", "Night", "Rainbow", "Gun", "Tracers"
        };

        private readonly Dictionary<string, int> _uses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private string _usesLoaded;

        private void OpenMod(Mod mod)
        {
            if (mod == null) return;
            if (_view != View.Mod) _modBack = _view;
            _mod = mod;
            Go(View.Mod);
        }

        private void OpenSearchKeys()
        {
            _edit = new TextEdit("Search", _query ?? string.Empty, 32, "Search mods and settings", q =>
            {
                _query = q ?? string.Empty;
                _scroll = 0f;
                _dirty = true;
            }, true);
            _pop = Pop.Keys;
            _dirty = true;
        }

        private void StartSearch()
        {
            if (_view != View.Search) _searchBack = _view;
            Go(View.Search);
            if (!_screen) OpenSearchKeys();
        }

        private void OpenText(PageLine line)
        {
            TextEdit edit = TextEdit.From(line);
            if (edit == null) return;
            _edit = edit;
            _pop = Pop.Keys;
            _dirty = true;
        }

        private void ReadSearchTyping()
        {
            if (_view != View.Search || _edit != null || !_screen) return;
            string q = _query ?? string.Empty;
            if (MenuSearch.ReadText(ref q, 32))
            {
                _query = q;
                _scroll = 0f;
                _dirty = true;
            }
        }

        private void WireLines(List<PageLine> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                PageLine l = lines[i];
                if (l == null || l.TextSet == null) continue;
                PageLine text = l;
                text.Click = () => OpenText(text);
            }
        }

        private List<PageLine> Lines(NonsensePage page, string group)
        {
            if (page == null) return new List<PageLine>();
            string key = "page|" + (page.Tag as string ?? string.Empty) + "|" + (page.Title ?? string.Empty) + "|" + (group ?? string.Empty);
            if (_lineCache.TryGetValue(key, out List<PageLine> cached)) return cached;
            var lines = new List<PageLine>();
            try { PageLines.BuildEditable(page, group, lines); }
            catch (Exception e) { Plugin.Log?.LogWarning("Xerx lines: " + e.Message); }
            lines.RemoveAll(l => l == null || l.Kind == LineKind.Image);
            WireLines(lines);
            _lineCache[key] = lines;
            return lines;
        }

        private List<PageLine> ModLines(Mod mod)
        {
            if (mod == null) return new List<PageLine>();
            string key = "mod|" + mod.GetType().AssemblyQualifiedName + "|" + (mod.Name ?? string.Empty);
            if (_lineCache.TryGetValue(key, out List<PageLine> cached)) return cached;
            var lines = new List<PageLine>();
            try
            {
                NonsensePage page = ModRegistry.BuildSettingsPage(_menu, mod);
                if (page != null) PageLines.BuildEditable(page, null, lines);
            }
            catch (Exception e) { Plugin.Log?.LogWarning("Xerx mod settings: " + e.Message); }
            lines.RemoveAll(l => l == null || l.Kind == LineKind.Image ||
                                 (string.Equals(l.Label, mod.Name, StringComparison.OrdinalIgnoreCase) && l.Kind != LineKind.Header));
            WireLines(lines);
            _lineCache[key] = lines;
            return lines;
        }

        private List<PageLine> SearchLines()
        {
            string q = (_query ?? string.Empty).Trim();
            if (q.Length == 0) return null;
            if (q == _resultsFor) return _resultLines;
            _resultsFor = q;
            _resultLines.Clear();
            try { MenuSearch.Find(Pages(), q, _resultLines); }
            catch (Exception e) { Plugin.Log?.LogWarning("Xerx search: " + e.Message); }
            _resultLines.RemoveAll(l => l == null || l.Kind == LineKind.Image);
            WireLines(_resultLines);
            return _resultLines;
        }

        private void LoadUses()
        {
            string raw = _usage != null ? _usage.Value ?? string.Empty : string.Empty;
            if (raw == _usesLoaded) return;
            _usesLoaded = raw;
            _uses.Clear();
            foreach (string part in raw.Split('|'))
            {
                int eq = part.LastIndexOf('=');
                if (eq <= 0) continue;
                if (int.TryParse(part.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) _uses[part.Substring(0, eq)] = n;
            }
        }

        private void CountUse(string mod)
        {
            if (_usage == null || string.IsNullOrEmpty(mod)) return;
            LoadUses();
            _uses.TryGetValue(mod, out int n);
            _uses[mod] = n + 1;
            var parts = new List<string>();
            foreach (var kv in _uses) parts.Add(kv.Key.Replace("|", "").Replace("=", "") + "=" + kv.Value.ToString(CultureInfo.InvariantCulture));
            _usage.Value = string.Join("|", parts.ToArray());
            _usesLoaded = _usage.Value;
        }

        private List<string> TopUsed(int count)
        {
            LoadUses();
            var list = new List<KeyValuePair<string, int>>(_uses);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            var names = new List<string>();
            foreach (var kv in list)
            {
                Mod m = ModRegistry.Find(kv.Key);
                if (m != null && !m.Hidden) names.Add(kv.Key);
                if (names.Count >= count) break;
            }
            return names;
        }

        private static bool IsSwitchLine(PageLine l) { return l.Kind == LineKind.On || l.Kind == LineKind.Off; }

        private static float PageLineHeight(PageLine l)
        {
            if (l == null) return 0f;
            if (l.Kind == LineKind.Header) return 28f;
            if (l.Kind == LineKind.Image) return 0f;
            if (l.SliderSet != null && l.Options == null) return 54f;
            return 46f;
        }

        private static void SafeRun(Action click, string what)
        {
            if (click == null) return;
            try { click(); }
            catch (Exception e) { Plugin.Log?.LogWarning("Xerx " + what + ": " + e.Message); }
        }

        /// <summary>Draws one editable line inside the scroll view at page coords (x, y).</summary>
        private void DrawPageLine(Pal p, PageLine l, string n, float x, float y, float w, float h)
        {
            if (l == null) return;
            string label = l.Label ?? string.Empty;
            if (l.Kind == LineKind.Header)
            {
                Lbl(_scrollRoot, n + "H", label.ToUpperInvariant(), 10.5f, p.Faint, x + 4f, y + 4f, w - 8f, 20f, TextAlignmentOptions.MidlineLeft, true);
                return;
            }
            if (l.Kind == LineKind.Image) return;

            bool sw = IsSwitchLine(l);
            bool slider = l.SliderSet != null && l.Options == null;
            string sub = PageLines.Clean(l.Sub ?? string.Empty);
            Color rowCol = new Color(1f, 1f, 1f, 0.03f);
            Image row = Box(n + "Bg", x, y + 1f, w, h - 2f, rowCol, 10);

            float titleY = string.IsNullOrEmpty(sub) ? y + (h - 24f) * 0.5f : y + 4f;
            float titleH = string.IsNullOrEmpty(sub) ? 24f : 22f;
            Color lc = l.Kind == LineKind.Info ? p.Soft : p.Text;
            float textW = Mathf.Max(60f, w * 0.62f - 14f);
            Lbl(_scrollRoot, n + "T", Esc(label), 13f, lc, x + 14f, titleY, textW, titleH, TextAlignmentOptions.MidlineLeft, true);
            if (!string.IsNullOrEmpty(sub) && !slider)
                Lbl(_scrollRoot, n + "S", Esc(sub), 10f, p.Soft, x + 14f, y + 22f, textW, 18f, TextAlignmentOptions.MidlineLeft, false);

            if (sw)
            {
                bool on = l.On;
                Action click = l.Click;
                Action settings = l.Settings;
                Mod mod = ModRegistry.Find(PageLines.Clean(label));
                if (mod != null && mod.Hidden) mod = null;
                float tx = x + w - 56f, ty = y + (h - 24f) * 0.5f;
                ToggleSw(n + "Sw", tx, ty, on, null);
                if (click != null)
                {
                    string usage = mod != null ? mod.Name : null;
                    Action toggle = click;
                    HitS(x, y + 1f, w, h - 2f, () => { SafeRun(toggle, "toggle"); if (usage != null) CountUse(usage); _dirty = true; }, row, rowCol, p.Hover);
                }
                if (settings != null || (mod != null && mod.HasSettings))
                {
                    float bx = x + w - 56f - 8f - 46f, by = y + (h - 24f) * 0.5f;
                    Color obCol = Al(Accent, 0.16f);
                    Image ob = Box(n + "Open", bx, by, 46f, 24f, obCol, 8);
                    Lbl(_scrollRoot, n + "OpenT", "Open", 10.5f, Accent, bx, by, 46f, 24f, TextAlignmentOptions.Center, true);
                    Action open = settings;
                    Mod m = mod;
                    HitS(bx, by, 46f, 24f, () => { if (open != null) SafeRun(open, "settings"); else if (m != null) OpenMod(m); _dirty = true; }, ob, obCol, Al(Accent, 0.26f));
                }
                if (mod != null && Favorites.Contains(mod.Name))
                {
                    float sx = x + 14f + Mathf.Min(textW, Measure(label, 13f)) + 6f;
                    Ico(n + "St", "check", sx, y + (h - 12f) * 0.5f, 12f, Accent);
                }
                return;
            }

            if (slider)
            {
                float v = l.Min;
                try { if (l.SliderGet != null) v = l.SliderGet(); } catch { }
                float frac = l.Max > l.Min ? Mathf.Clamp01((v - l.Min) / (l.Max - l.Min)) : 0f;
                AtR(n + "V", x + w - 14f, y + 15f, Esc(l.ValueText), 12f, p.Soft, true);
                float tx0 = x + 14f, tw = w - 28f, ty = y + 36f;
                Box(n + "Tk", tx0, ty, tw, 4f, new Color(1f, 1f, 1f, 0.10f), 2);
                Box(n + "Fl", tx0, ty, Mathf.Max(2f, tw * frac), 4f, Accent, 2);
                Box(n + "Kn", tx0 + tw * frac - 6f, ty - 4f, 12f, 12f, Color.white, 6);
                PageLine line = l;
                float min = l.Min, max = l.Max;
                bool whole = l.Whole;
                HitDrag(x + 8f, y + 28f, w - 16f, h - 30f, (fx, fy) =>
                {
                    float val = min + Mathf.Clamp01((fx * (w - 16f) - 6f) / Mathf.Max(1f, w - 28f)) * (max - min);
                    if (whole) val = Mathf.Round(val);
                    try { line.SliderSet?.Invoke(Mathf.Clamp(val, min, max)); } catch { }
                    _dirty = true;
                });
                return;
            }

            float ctrlW = Mathf.Min(180f, w * 0.40f);
            float cx = x + w - ctrlW - 12f, cy = y + (h - 28f) * 0.5f;
            if (l.Options != null && l.Choose != null)
            {
                Color ddCol = new Color(1f, 1f, 1f, 0.05f);
                Image dd = Box(n + "Dd", cx, cy, ctrlW, 28f, ddCol, 8);
                Lbl(_scrollRoot, n + "DdT", Esc(l.ValueText), 12f, p.Text, cx + 10f, cy, ctrlW - 30f, 28f, TextAlignmentOptions.MidlineLeft, false);
                Ico(n + "DdC", "down", cx + ctrlW - 20f, cy + 8f, 12f, p.Soft);
                PageLine line = l;
                HitS(cx, cy, ctrlW, 28f, () =>
                {
                    int sel = 0;
                    try { if (line.Selected != null) sel = line.Selected(); } catch { }
                    OpenList(line.Label ?? "Choose", line.Options, sel, i =>
                    {
                        try { line.Choose?.Invoke(i); } catch { }
                        _dirty = true;
                    }, new Rect(cx + 40f, cy - _scroll + 28f, ctrlW, 28f));
                }, dd, ddCol, p.Hover);
                return;
            }
            if (l.ColorGet != null && l.ColorSet != null)
            {
                Color c = Color.white;
                try { c = l.ColorGet(); } catch { }
                float swW = 46f;
                Color cbCol = new Color(1f, 1f, 1f, 0.05f);
                Image cb = Box(n + "CoB", x + w - swW - 12f, cy, swW, 28f, cbCol, 8);
                Box(n + "Co", x + w - swW - 8f, cy + 4f, swW - 8f, 20f, c, 5);
                AtR(n + "CoH", x + w - swW - 20f, cy + 14f, "#" + ColorUtility.ToHtmlStringRGB(c), 11.5f, p.Soft);
                PageLine line = l;
                HitS(x + w - swW - 100f, cy, swW + 100f, 28f, () => OpenColor(line.Label ?? "Color", line.ColorGet, line.ColorSet), cb, cbCol, p.Hover);
                return;
            }
            if (l.TextSet != null)
            {
                Color tbCol = new Color(1f, 1f, 1f, 0.05f);
                Image tb = Box(n + "Tx", cx, cy, ctrlW, 28f, tbCol, 8);
                string val = l.ValueText;
                string shown = string.IsNullOrEmpty(val) ? "<color=#" + Hex(p.Faint) + ">Type...</color>" : Esc(val);
                Lbl(_scrollRoot, n + "TxT", shown, 12f, p.Text, cx + 10f, cy, ctrlW - 20f, 28f, TextAlignmentOptions.MidlineLeft, false);
                Action click = l.Click;
                if (click != null) HitS(cx, cy, ctrlW, 28f, () => { SafeRun(click, "text"); _dirty = true; }, tb, tbCol, p.Hover);
                return;
            }
            if (l.Dec != null || l.Inc != null)
            {
                float bw = 28f;
                Color btCol = new Color(1f, 1f, 1f, 0.05f);
                Image dec = Box(n + "Dc", cx, cy, bw, 28f, btCol, 8);
                Icon(_scrollRoot, n + "DcI", XerxArt.Left(), cx + 8f, cy + 8f, 12f, p.Soft);
                Image inc = Box(n + "Ic", x + w - bw - 12f, cy, bw, 28f, btCol, 8);
                Icon(_scrollRoot, n + "IcI", XerxArt.Right(), x + w - bw - 4f, cy + 8f, 12f, p.Soft);
                Lbl(_scrollRoot, n + "V", Esc(l.ValueText), 12f, p.Text, cx + bw, cy, ctrlW - 2f * bw - 12f, 28f, TextAlignmentOptions.Center, false);
                if (l.Dec != null)
                {
                    Action decA = l.Dec;
                    HitS(cx, cy, bw, 28f, () => { SafeRun(decA, "step"); _dirty = true; }, dec, btCol, p.Hover);
                }
                if (l.Inc != null)
                {
                    Action incA = l.Inc;
                    HitS(x + w - bw - 12f, cy, bw, 28f, () => { SafeRun(incA, "step"); _dirty = true; }, inc, btCol, p.Hover);
                }
                return;
            }
            if (l.Kind == LineKind.Action && l.Click != null)
            {
                string val = l.ValueText;
                if (string.IsNullOrEmpty(val)) val = "Open";
                float bw = Mathf.Clamp(Measure(val, 11.5f) + 24f, 54f, ctrlW);
                float right = x + w - 12f;
                bool gear = l.Settings != null;
                if (gear) right -= 52f;
                float absX = right - bw;
                Color abCol = Al(Accent, 0.16f);
                Image ab = Box(n + "Ab", absX, cy, bw, 26f, abCol, 8);
                AtC(n + "AbT", absX + bw * 0.5f, cy + 13f, Esc(val), 11.5f, Accent, true);
                Action click = l.Click;
                HitS(x, y + 1f, w, h - 2f, () => { SafeRun(click, "action"); _dirty = true; }, row, rowCol, p.Hover);
                HitS(absX, cy, bw, 26f, () => { SafeRun(click, "action"); _dirty = true; }, ab, abCol, Al(Accent, 0.26f));
                if (gear)
                {
                    float dx = x + w - 50f, dy = cy;
                    Color gCol = new Color(1f, 1f, 1f, 0.06f);
                    Image gb = Box(n + "Gear", dx, dy, 38f, 26f, gCol, 8);
                    AtC(n + "GearT", dx + 19f, dy + 13f, "Open", 10f, p.Soft, true);
                    Action open = l.Settings;
                    HitS(dx, dy, 38f, 26f, () => { SafeRun(open, "settings"); _dirty = true; }, gb, gCol, p.Hover);
                }
                return;
            }
            Lbl(_scrollRoot, n + "V", Esc(l.ValueText), 12f, p.Soft, x + w * 0.45f, y, w * 0.55f - 14f, h, TextAlignmentOptions.MidlineRight, false);
        }

        private float DrawLineList(Pal p, List<PageLine> lines, string n, float y)
        {
            if (lines == null) return y;
            const float x = 84f, w = 524f;
            float top = VY, bottom = VY + VH;
            for (int i = 0; i < lines.Count; i++)
            {
                PageLine l = lines[i];
                float h = PageLineHeight(l);
                if (h <= 0f) continue;
                // Only build rows that intersect the viewport: long mod lists stay cheap.
                if (y + h >= _scroll + top - 16f && y <= _scroll + bottom + 16f)
                {
                    DrawPageLine(p, l, n + i, x, y, w, h);
                    _liveLines.Add(l);
                }
                y += h + 4f;
            }
            return y;
        }

        // -----------------------------------------------------------------
        // Mod page
        // -----------------------------------------------------------------
        private void DrawMod(Pal p)
        {
            Mod mod = _mod;
            BackBtn(() => Go(_modBack));
            At("MdTitle", 122f, 88f, Esc(mod != null ? PageLines.Clean(mod.Name) : "Mod"), 19f, p.Text, true);

            if (mod == null)
            {
                AtC("MdGone", 346f, 200f, "That mod is not loaded any more", 13f, p.Soft);
                Use(260f);
                return;
            }

            // Top card: enabled + favourite.
            float y = 112f;
            Box("MdTop", 84f, y, 524f, 98f, new Color(1f, 1f, 1f, 0.035f), 14);
            At("MdEnT", 102f, y + 26f, "Enabled", 13.5f, p.Text, true);
            At("MdEnD", 102f, y + 44f, "Turn this mod on or off", 11.5f, p.Soft);
            ToggleSw("MdEnSw", 556f, y + 14f, mod.Enabled, () => { SafeRun(() => ModRegistry.SetEffect(mod, !mod.Enabled), "mod"); _dirty = true; });
            At("MdFavT", 102f, y + 70f, "Pin to favorites", 13.5f, p.Text, true);
            ToggleSw("MdFavSw", 556f, y + 58f, Favorites.Contains(mod.Name), () => { Favorites.Toggle(mod.Name); _dirty = true; });
            y += 110f;

            List<PageLine> lines = ModLines(mod);
            if (lines.Count == 0)
            {
                Box("MdNone", 84f, y, 524f, 44f, new Color(1f, 1f, 1f, 0.03f), 10);
                AtC("MdNoneT", 346f, y + 22f, "This mod has no extra settings", 12.5f, p.Soft);
                y += 56f;
            }
            else y = DrawLineList(p, lines, "Ml", y);
            Use(y + 18f);
        }

        // -----------------------------------------------------------------
        // Search page
        // -----------------------------------------------------------------
        private static PageLine ModToLine(Mod mod)
        {
            string name = mod.Name;
            return new PageLine
            {
                Label = name,
                Sub = ModRegistry.DisplayName(ModRegistry.CategoryOf(mod)),
                Kind = LineKind.Off,
                IsOn = () => mod.Enabled,
                Click = () => ModRegistry.SetEffect(mod, !mod.Enabled)
            };
        }

        private void DrawSearch(Pal p)
        {
            ReadSearchTyping();
            BackBtn(() => Go(_searchBack));
            At("SrTitle", 122f, 88f, "Search", 19f, p.Text, true);

            string q = (_query ?? string.Empty).Trim();
            Image f = Field(_scrollRoot, "SrField", 84f, 112f, 524f, 46f, p, 12);
            Ico("SrFieldI", "search", 98f, 127f, 16f, p.Soft);
            string shown = q.Length == 0
                ? "<color=#" + Hex(p.Faint) + ">Search mods and settings</color>"
                : Esc(_query ?? string.Empty) + (_pop == Pop.Keys ? "<color=#" + AccentHexNow + ">|</color>" : "");
            Lbl(_scrollRoot, "SrFieldT", shown, 15f, p.Text, 124f, 112f, 400f, 46f, TextAlignmentOptions.MidlineLeft, false);
            if (q.Length > 0)
            {
                Image clr = Box("SrClear", 568f, 123f, 24f, 24f, new Color(1f, 1f, 1f, 0.06f), 12);
                AtC("SrClearT", 580f, 135f, "\u00D7", 14f, p.Soft, true);
                HitS(568f, 123f, 24f, 24f, () => { _query = string.Empty; _scroll = 0f; _dirty = true; }, clr, clr.color, p.Hover);
            }
            HitS(84f, 112f, 524f, 46f, OpenSearchKeys, f, p.Field, p.Hover);

            if (q.Length == 0)
            {
                // Suggested chips: what you use most, then popular words that match a mod.
                var words = new List<string>();
                foreach (string n in TopUsed(6)) words.Add(n);
                foreach (string w in PopularWords)
                {
                    if (words.Count >= 14) break;
                    bool any = false;
                    foreach (Mod m in ModRegistry.DiscoveredMods) if (m != null && m.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { any = true; break; }
                    if (any && !words.Contains(w)) words.Add(w);
                }
                At("SrSugL", 84f, 184f, "Suggested", 12f, p.Soft, true);
                AtR("SrSugN", 608f, 184f, _screen ? "or just start typing" : "or tap the search box", 11f, p.Faint);
                float x = 0f, y = 204f;
                for (int i = 0; i < words.Count; i++)
                {
                    string word = words[i];
                    float cw = Measure(word, 12.5f) + 26f;
                    if (x + cw > 524f && x > 0f) { y += 38f; x = 0f; }
                    Image chip = Field(_scrollRoot, "SrChip" + i, 84f + x, y, cw, 30f, p);
                    Lbl(_scrollRoot, "SrChipT" + i, Esc(word), 12.5f, p.Text, 84f + x, y, cw, 30f, TextAlignmentOptions.Center, false);
                    string captured = word;
                    HitS(84f + x, y, cw, 30f, () => { _query = captured; _scroll = 0f; _dirty = true; }, chip, p.Field, p.Hover);
                    x += cw + 8f;
                }
                y += 46f;

                // Mods you use most.
                List<string> used = TopUsed(8);
                if (used.Count > 0)
                {
                    At("SrUsedL", 84f, y + 14f, "You use these most", 12f, p.Soft, true);
                    y += 30f;
                    int shownUsed = 0;
                    for (int i = 0; i < used.Count; i++)
                    {
                        Mod mod = ModRegistry.Find(used[i]);
                        if (mod == null || mod.Hidden) continue;
                        float ry = y + 50f * shownUsed;
                        DrawPageLine(p, ModToLine(mod), "SrUsed" + shownUsed, 84f, ry, 524f, 46f);
                        shownUsed++;
                    }
                    y += 50f * shownUsed + 6f;
                }
                Use(y + 20f);
                return;
            }

            List<PageLine> results = SearchLines();
            if (results == null || results.Count == 0)
            {
                RoundIcon("SrNoneI", 320f, 200f, 52f, "search", 22f, p.Faint);
                AtC("SrNoneT", 346f, 272f, "No matches for \"" + Esc(q) + "\"", 14f, p.Text, true);
                AtC("SrNoneD", 346f, 294f, "Try another word, or a mod name from the tabs", 12f, p.Soft);
                Use(360f);
                return;
            }
            float end = DrawLineList(p, results, "Sl", 176f);
            Use(end + 18f);
        }
    }
}
