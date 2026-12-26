using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.Mods.Overlays;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class MinecraftMenu
    {
        // ---- shared pages / state -----------------------------------------
        private int _tab;
        private string _subGroup;
        private int _page;
        private NonsensePage _auxPage;
        private View _auxBack = View.Tab;
        private View _searchBack = View.Tab;
        private List<NonsensePage> _pages;
        private string _pagesKey;
        private int _pagesStamp;
        private int _enabledVersion = -1;
        private string _query = string.Empty;
        private string _resultsFor;
        private readonly List<PageLine> _resultLines = new List<PageLine>();
        private readonly Dictionary<string, List<PageLine>> _lineCache = new Dictionary<string, List<PageLine>>();
        private readonly List<PageLine> _liveLines = new List<PageLine>();
        private string _sig;
        private string _liveHead = string.Empty;
        private string _liveSig = string.Empty;
        private float _liveAt;
        private readonly Dictionary<string, int> _uses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private string _usesLoaded;

        private static readonly string[] PopularWords =
        {
            "Fly", "Speed", "ESP", "Platforms", "Tag", "Ghost", "Noclip", "Arms", "Night", "Rainbow", "Gun", "Tracers"
        };

        private void Disconnect()
        {
            NetworkSystem system = NetworkSystem.Instance;
            if (system == null || !system.InRoom)
            {
                Toast("Disconnect", "You are not in a lobby");
                return;
            }
            try { system.ReturnToSinglePlayer(); } catch { }
            SetOpen(false);
        }

        // -----------------------------------------------------------------
        // Page model
        // -----------------------------------------------------------------
        internal void ShowModSettings(Mod mod)
        {
            OpenMod(mod);
        }

        internal void ShowModuleSettings(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            NonsensePage page = null;
            try { page = ModuleSettings.Build(key, _menu, _config); }
            catch (Exception e) { Plugin.Log?.LogWarning("Minecraft module settings: " + e.Message); }
            if (page != null) ShowPage(page);
        }

        internal void ShowPage(NonsensePage page)
        {
            if (page == null) return;
            if (_view != View.Page) _auxBack = _view;
            _auxPage = page;
            _subGroup = null;
            _page = 0;
            _scroll = 0f;
            Go(View.Page);
        }

        internal bool ShowPageByRef(string tag, string fallbackTitle)
        {
            List<NonsensePage> pages = Pages();
            if (pages == null) return false;
            NonsensePage page = null;
            if (!string.IsNullOrEmpty(tag)) page = pages.Find(p => p != null && (p.Tag as string) == tag);
            if (page == null && !string.IsNullOrEmpty(fallbackTitle)) page = pages.Find(p => p != null && p.Title == fallbackTitle);
            if (page == null) return false;
            for (int i = 0; i < SimpleTabs.Tabs.Length; i++)
            {
                if (string.Equals(page.Title, SimpleTabs.Tabs[i].Name, StringComparison.OrdinalIgnoreCase) && !page.HiddenFromSidebar)
                {
                    OpenTab(i);
                    return true;
                }
            }
            ShowPage(page);
            return true;
        }

        private string PagesKey()
        {
            var sb = new StringBuilder(96);
            MenuConfig c = _config;
            if (c != null)
            {
                sb.Append(c.SimpleTabs.Value ? '1' : '0')
                  .Append(c.FewerTabs.Value ? '1' : '0')
                  .Append(c.DebugConsoleEnabled.Value ? '1' : '0')
                  .Append(c.MenuStyle.Value).Append('|')
                  .Append(c.ModOrder.Value).Append('|')
                  .Append(c.BackgroundImagePath.Value ?? string.Empty).Append('|')
                  .Append(NonsenseBackgroundManager.Version);
            }
            sb.Append('|').Append(ModRegistry.DiscoveredMods.Count)
              .Append('|').Append(ModRegistry.Categories().Count);
            return sb.ToString();
        }

        private readonly NonsenseMenu.Mods.Player.PlayerListWatcher _playersPage = new NonsenseMenu.Mods.Player.PlayerListWatcher();

        private void EvictPageLines(string tag)
        {
            var dead = new List<string>();
            string prefix = "page|" + tag + "|";
            foreach (string key in _lineCache.Keys)
                if (key.StartsWith(prefix, StringComparison.Ordinal)) dead.Add(key);
            for (int i = 0; i < dead.Count; i++) _lineCache.Remove(dead[i]);
        }

        private void ReplacePage(string tag, Func<NonsensePage> build, string what)
        {
            if (_pages == null) return;
            int index = _pages.FindIndex(p => p != null && !p.HiddenFromSidebar && (p.Tag as string) == tag);
            if (index < 0) return;
            try
            {
                NonsensePage fresh = build();
                if (fresh == null) return;
                fresh.Title = _pages[index].Title;
                _pages[index] = fresh;
                EvictPageLines(tag);
                _resultsFor = null;
                _pagesStamp++;
            }
            catch (Exception e) { Plugin.Log?.LogWarning(what + ": " + e.Message); }
        }

        private void RefreshLivePages()
        {
            if (_pages == null) return;
            int version = ArrayListData.Version;
            if (version != _enabledVersion)
            {
                _enabledVersion = version;
                ReplacePage(EnabledModsPage.Tag, () => EnabledModsPage.Build(_menu), "Minecraft enabled page");
            }
            if (_playersPage.ShouldRebuild())
            {
                ReplacePage(NonsenseMenu.Mods.Player.PlayerActions.PlayersTag,
                    () => NonsenseMenu.Mods.Player.PlayerActions.BuildPlayersPage(_menu), "Minecraft players page");
                _playersPage.MarkBuilt();
            }
        }

        private List<NonsensePage> Pages()
        {
            string key = PagesKey();
            if (_pages == null || key != _pagesKey)
            {
                _pagesKey = key;
                try
                {
                    _pages = _menu.BuildPagesForImGui();
                    if (_config != null && !_config.SimpleTabs.Value) SimpleTabs.Apply(_pages);
                }
                catch (Exception e) { Plugin.Log?.LogWarning("Minecraft pages: " + e.Message); }
                _lineCache.Clear();
                _resultsFor = null;
                _resultLines.Clear();
                _pagesStamp++;
                _enabledVersion = ArrayListData.Version;
                _playersPage.MarkBuilt();
            }
            else RefreshLivePages();
            return _pages;
        }

        private void OpenTab(int tab)
        {
            _tab = Mathf.Clamp(tab, 0, SimpleTabs.Tabs.Length - 1);
            _subGroup = null;
            _page = 0;
            _scroll = 0f;
            Go(View.Tab);
        }

        private void OpenGroup(string group)
        {
            _subGroup = string.Equals(_subGroup, group, StringComparison.Ordinal) ? null : group;
            _page = 0;
            _scroll = 0f;
            _dirty = true;
        }

        private void OpenMod(Mod mod)
        {
            if (mod == null) return;
            if (_view != View.Mod) _modBack = _view;
            _mod = mod;
            Go(View.Mod);
        }

        private void OpenMod(string name, View back)
        {
            Mod mod = ModRegistry.Find(name);
            if (mod == null)
            {
                Toast("Not loaded", name + " is not loaded right now");
                return;
            }
            _modBack = back;
            OpenMod(mod);
        }

        private NonsensePage CurrentPage()
        {
            if (_view == View.Tab) return PageLines.TabPage(Pages(), _tab);
            if (_view == View.Page) return _auxPage;
            return null;
        }

        private List<PageLine> SharedLines(NonsensePage page)
        {
            if (page == null) return new List<PageLine>();
            List<string> groups = PageLines.Groups(page);
            string group = null;
            if (groups.Count > 0)
            {
                if (string.IsNullOrEmpty(_subGroup) || !groups.Contains(_subGroup)) _subGroup = groups[0];
                group = _subGroup;
            }
            else _subGroup = null;
            string key = "page|" + (page.Tag as string ?? string.Empty) + "|" + (page.Title ?? string.Empty) + "|" + (group ?? string.Empty);
            if (_lineCache.TryGetValue(key, out List<PageLine> cached)) return cached;
            var lines = new List<PageLine>();
            try { PageLines.BuildEditable(page, group, lines); }
            catch (Exception e) { Plugin.Log?.LogWarning("Minecraft lines: " + e.Message); }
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
            catch (Exception e) { Plugin.Log?.LogWarning("Minecraft mod settings: " + e.Message); }
            lines.RemoveAll(l => l == null || l.Kind == LineKind.Image ||
                                 (string.Equals(l.Label, mod.Name, StringComparison.OrdinalIgnoreCase) && l.Kind != LineKind.Header));
            WireLines(lines);
            _lineCache[key] = lines;
            return lines;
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

        private List<PageLine> CurrentLines()
        {
            switch (_view)
            {
                case View.Tab: return SharedLines(PageLines.TabPage(Pages(), _tab));
                case View.Page: return SharedLines(_auxPage);
                case View.Mod: return ModLines(_mod);
                case View.Search: return SearchLines();
                default: return null;
            }
        }

        // -----------------------------------------------------------------
        // Search
        // -----------------------------------------------------------------
        private void StartSearch()
        {
            if (_view != View.Search) _searchBack = _view;
            Go(View.Search);
            if (!_screen) OpenSearchKeys();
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

        private void OpenText(PageLine line)
        {
            TextEdit edit = TextEdit.From(line);
            if (edit == null) return;
            _edit = edit;
            _pop = Pop.Keys;
            _dirty = true;
        }

        private void FinishKeys(bool save)
        {
            TextEdit edit = _edit;
            _edit = null;
            if (_pop == Pop.Keys) _pop = Pop.None;
            if (edit != null && save && !edit.Live) edit.Apply();
            _pokeDown = true;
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

        private List<PageLine> SearchLines()
        {
            string q = (_query ?? string.Empty).Trim();
            if (q.Length == 0) return null;
            if (q == _resultsFor) return _resultLines;
            _resultsFor = q;
            _resultLines.Clear();
            try { MenuSearch.Find(Pages(), q, _resultLines); }
            catch (Exception e) { Plugin.Log?.LogWarning("Minecraft search: " + e.Message); }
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

        // -----------------------------------------------------------------
        // Signature-cached refresh
        // -----------------------------------------------------------------
        private void Prepare()
        {
            if (_view == View.Search) SearchLines();
        }

        private string StateHead()
        {
            var sb = new StringBuilder(160);
            List<NonsensePage> pages = Pages();
            sb.Append((int)_view).Append('|').Append(_tab).Append('|').Append(_subGroup ?? string.Empty)
              .Append('|').Append(_page).Append('|').Append(_pagesStamp).Append('|')
              .Append(_mod != null ? _mod.GetType().AssemblyQualifiedName : string.Empty).Append('|')
              .Append(_config != null ? _config.Revision : 0).Append('|').Append(Mod.StateVersion)
              .Append('|').Append(_query ?? string.Empty).Append('|').Append(PopSignature())
              .Append('|').Append(_networked != null && _networked.Value ? 1 : 0)
              .Append('|').Append(_screen ? 1 : 0);
            if (_view == View.Tab || _view == View.Page)
            {
                NonsensePage page = _view == View.Tab ? PageLines.TabPage(pages, _tab) : _auxPage;
                sb.Append('|').Append(page != null ? (page.Tag as string ?? string.Empty) + "~" + page.Title : string.Empty);
            }
            else if (_view == View.Search) sb.Append('|').Append(_resultsFor ?? string.Empty);
            return sb.ToString();
        }

        private string SampleLive()
        {
            if (_liveLines.Count == 0) return string.Empty;
            var sb = new StringBuilder(64);
            for (int i = 0; i < _liveLines.Count; i++)
            {
                PageLine l = _liveLines[i];
                if (l == null) continue;
                try
                {
                    if (l.Value != null) sb.Append('\u0001').Append(l.Value());
                    if (l.IsOn != null) sb.Append('\u0002').Append(l.IsOn() ? '1' : '0');
                    if (l.SliderGet != null) sb.Append('\u0003').Append(Mathf.RoundToInt(l.SliderGet() * 1000f));
                    if (l.Selected != null) sb.Append('\u0004').Append(l.Selected());
                    if (l.ColorGet != null)
                    {
                        Color c = l.ColorGet();
                        sb.Append('\u0005').Append(Mathf.RoundToInt(c.r * 255f)).Append(',')
                          .Append(Mathf.RoundToInt(c.g * 255f)).Append(',')
                          .Append(Mathf.RoundToInt(c.b * 255f)).Append(',')
                          .Append(Mathf.RoundToInt(c.a * 255f));
                    }
                }
                catch { }
            }
            return sb.ToString();
        }

        private string BuildSignature()
        {
            string head = StateHead();
            if (head != _liveHead || Time.unscaledTime >= _liveAt)
            {
                _liveHead = head;
                _liveAt = Time.unscaledTime + 0.75f;
                _liveSig = SampleLive();
            }
            return head + "|" + _liveSig;
        }

        // -----------------------------------------------------------------
        // Page drawing
        // -----------------------------------------------------------------
        private void DrawPage()
        {
            _contentH = VH;
            switch (_view)
            {
                case View.Tab: DrawSharedPage(CurrentPage(), false, null); break;
                case View.Page: DrawSharedPage(_auxPage, true, () => Go(_auxBack)); break;
                case View.Mod: DrawModPage(); break;
                case View.Search: DrawSearchPage(); break;
            }
            SetScroll(_scroll);
        }

        private void BackBtnInPage(float x, float y, Action click)
        {
            Image b = Bevel("BackB", x, y, 62f, 24f, C(56, 34, 94));
            Lbl(_scrollRoot, "BackT", "< Back", 11.5f, TextCol, x, y, 62f, 24f, TextAlignmentOptions.Center, true);
            HitS(x - 2f, y - 2f, 66f, 28f, click, b, C(56, 34, 94), C(76, 48, 122));
        }

        private void DrawSharedPage(NonsensePage page, bool back, Action backClick)
        {
            if (page == null)
            {
                Lbl(_scrollRoot, "TabNone", "Nothing here yet", 15f, SubCol, RowX, 180f, RowW, 30f, TextAlignmentOptions.Center, true);
                Use(230f);
                return;
            }
            float titleX = RowX + 4f;
            if (back)
            {
                BackBtnInPage(RowX, 116f, backClick);
                titleX = RowX + 74f;
            }
            Lbl(_scrollRoot, "PgTitle", Esc(PageLines.Clean(page.Title)), 19f, TextCol, titleX, 114f, RowW - (titleX - RowX), 26f, TextAlignmentOptions.MidlineLeft, true);
            string sub = PageLines.Clean(page.Subtitle);
            if (!string.IsNullOrEmpty(sub))
                Lbl(_scrollRoot, "PgSub", Esc(sub), 11f, SubCol, titleX, 137f, RowW - (titleX - RowX), 18f, TextAlignmentOptions.MidlineLeft, false);

            float top = 160f;
            List<string> groups = PageLines.Groups(page);
            if (groups.Count > 0)
            {
                if (string.IsNullOrEmpty(_subGroup) || !groups.Contains(_subGroup)) _subGroup = groups[0];
                float x = RowX, y = 158f;
                int rows = 1;
                for (int i = 0; i < groups.Count; i++)
                {
                    string gname = groups[i];
                    string shown = PageLines.Clean(gname);
                    float w = Mathf.Clamp(Measure(shown, 11f) + 24f, 56f, 132f);
                    if (x + w > RowX + RowW && x > RowX)
                    {
                        x = RowX;
                        y += 30f;
                        rows++;
                    }
                    bool on = string.Equals(gname, _subGroup, StringComparison.Ordinal);
                    Image pill = Bevel("Grp" + i, x, y, w, 24f, on ? C(84, 52, 136) : C(46, 27, 78));
                    Lbl(_scrollRoot, "GrpT" + i, Esc(shown), 11f, on ? Color.white : C(198, 182, 224), x, y, w, 24f, TextAlignmentOptions.Center, on);
                    string cap = gname;
                    HitS(x - 2f, y - 2f, w + 4f, 28f, () => OpenGroup(cap), pill, on ? C(84, 52, 136) : C(46, 27, 78), on ? C(100, 66, 154) : C(64, 39, 102));
                    x += w + 6f;
                }
                top = 190f + (rows - 1) * 30f;
            }

            List<PageLine> lines = SharedLines(page);
            float end = DrawLineList(lines, "L", RowX, top, RowW);
            Use(end + 16f);
        }

        private static PageLine ModTop(string label, string sub, Func<bool> get, Action set)
        {
            return new PageLine { Label = label, Sub = sub, Kind = LineKind.Off, IsOn = get, Click = set };
        }

        private void DrawModPage()
        {
            Mod mod = _mod;
            BackBtnInPage(RowX, 116f, () => Go(_modBack));
            Lbl(_scrollRoot, "MdTitle", Esc(mod != null ? PageLines.Clean(mod.Name) : "Mod settings"), 19f, TextCol, RowX + 74f, 114f, RowW - 74f, 26f, TextAlignmentOptions.MidlineLeft, true);
            if (mod == null)
            {
                Lbl(_scrollRoot, "MdGone", "That mod is not loaded any more", 13f, SubCol, RowX, 190f, RowW, 26f, TextAlignmentOptions.Center, true);
                Use(250f);
                return;
            }
            Lbl(_scrollRoot, "MdSub", "Mod options", 11f, SubCol, RowX + 74f, 137f, RowW - 74f, 18f, TextAlignmentOptions.MidlineLeft, false);

            // Top card: enabled + favourite, the same rows Xerx and Onyx show.
            float y = 162f;
            DrawPageLine(ModTop("Enabled", "Turn this mod on or off", () => mod.Enabled,
                () => ModRegistry.SetEffect(mod, !mod.Enabled)), "MdEn", RowX, y, RowW, 46f, true);
            y += 50f;
            DrawPageLine(ModTop("Pin to favorites", null, () => Favorites.Contains(mod.Name),
                () => Favorites.Toggle(mod.Name)), "MdFav", RowX, y, RowW, 46f, true);
            y += 50f;

            List<PageLine> lines = ModLines(mod);
            if (lines.Count == 0)
            {
                Bevel("MdNone", RowX, y, RowW, 42f, C(46, 27, 78));
                Lbl(_scrollRoot, "MdNoneT", "This mod has no extra settings", 12f, SubCol, RowX, y, RowW, 42f, TextAlignmentOptions.Center, false);
                y += 52f;
            }
            else y = DrawLineList(lines, "M", RowX, y, RowW);
            Use(y + 16f);
        }

        private void DrawSearchPage()
        {
            ReadSearchTyping();
            BackBtnInPage(RowX, 116f, () => Go(_searchBack));
            Lbl(_scrollRoot, "SrTitle", "Search", 19f, TextCol, RowX + 74f, 114f, RowW - 74f, 26f, TextAlignmentOptions.MidlineLeft, true);
            string q = (_query ?? string.Empty).Trim();

            Image f = Bevel("SrField", RowX, 150f, RowW, 38f, C(38, 22, 62));
            NonsenseUI.Image(NonsenseUI.TopLeft("SrFieldI", _scrollRoot, RowX + 12f, 161f, 16f, 16f), XerxArt.Search(), SubCol, Image.Type.Simple).raycastTarget = false;
            string shown = q.Length == 0
                ? "<color=#" + ColorUtility.ToHtmlStringRGB(MutedCol) + ">Search mods and settings</color>"
                : Esc(_query ?? string.Empty) + (_pop == Pop.Keys ? "<color=#5FF0BE>|</color>" : "");
            Lbl(_scrollRoot, "SrFieldT", shown, 14f, TextCol, RowX + 38f, 150f, RowW - 86f, 38f, TextAlignmentOptions.MidlineLeft, false);
            if (q.Length > 0)
            {
                Image clr = Box("SrClear", RowX + RowW - 34f, 158f, 22f, 22f, C(72, 44, 116));
                Lbl(_scrollRoot, "SrClearT", "x", 12f, TextCol, RowX + RowW - 34f, 158f, 22f, 22f, TextAlignmentOptions.Center, true);
                HitS(RowX + RowW - 36f, 157f, 26f, 24f, () => { _query = string.Empty; _scroll = 0f; _dirty = true; }, clr, C(72, 44, 116), C(94, 60, 146));
            }
            HitS(RowX, 148f, RowW, 42f, OpenSearchKeys, f, C(38, 22, 62), C(48, 28, 78));

            if (q.Length == 0)
            {
                DrawSearchSuggestions();
                return;
            }
            List<PageLine> lines = SearchLines();
            if (lines == null || lines.Count == 0)
            {
                Lbl(_scrollRoot, "SrNoneT", "No matches for \"" + Esc(q) + "\"", 14f, TextCol, RowX, 214f, RowW, 24f, TextAlignmentOptions.Center, true);
                Lbl(_scrollRoot, "SrNoneD", "Try another word, or a mod name from the tabs", 11.5f, SubCol, RowX, 240f, RowW, 22f, TextAlignmentOptions.Center, false);
                Use(300f);
                return;
            }
            float end = DrawLineList(lines, "S", RowX, 202f, RowW);
            Use(end + 16f);
        }

        private void DrawSearchSuggestions()
        {
            var words = new List<string>();
            foreach (string n in TopUsed(6)) words.Add(n);
            foreach (string w in PopularWords)
            {
                if (words.Count >= 14) break;
                bool any = false;
                foreach (Mod m in ModRegistry.DiscoveredMods)
                {
                    if (m != null && m.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { any = true; break; }
                }
                if (any && !words.Contains(w)) words.Add(w);
            }
            Lbl(_scrollRoot, "SrSugL", "Suggested", 11f, SubCol, RowX + 4f, 202f, 160f, 20f, TextAlignmentOptions.MidlineLeft, true);
            Lbl(_scrollRoot, "SrSugN", _screen ? "or just start typing" : "or tap the search box", 10.5f, MutedCol, RowX + RowW - 204f, 202f, 200f, 20f, TextAlignmentOptions.MidlineRight, false);
            float x = 0f, y = 228f;
            for (int i = 0; i < words.Count; i++)
            {
                string word = words[i];
                float cw = Measure(word, 11.5f) + 26f;
                if (x + cw > RowW && x > 0f) { y += 36f; x = 0f; }
                Image chip = Bevel("SrChip" + i, RowX + x, y, cw, 28f, C(48, 28, 80));
                Lbl(_scrollRoot, "SrChipT" + i, Esc(word), 11.5f, TextCol, RowX + x, y, cw, 28f, TextAlignmentOptions.Center, false);
                string captured = word;
                HitS(RowX + x - 2f, y - 2f, cw + 4f, 32f, () => { _query = captured; _scroll = 0f; _dirty = true; }, chip, C(48, 28, 80), C(68, 42, 110));
                x += cw + 8f;
            }
            y += 44f;
            List<string> used = TopUsed(8);
            if (used.Count > 0)
            {
                Lbl(_scrollRoot, "SrUsedL", "You use these most", 11f, SubCol, RowX + 4f, y, 200f, 20f, TextAlignmentOptions.MidlineLeft, true);
                y += 24f;
                for (int i = 0; i < used.Count; i++)
                {
                    Mod mod = ModRegistry.Find(used[i]);
                    if (mod == null || mod.Hidden) continue;
                    float ry = y + 44f * i;
                    DrawPageLine(ModToLine(mod), "SrUsed" + i, RowX, ry, RowW, 44f, false);
                }
                y += 44f * used.Count + 4f;
            }
            Use(y + 12f);
        }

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

        // -----------------------------------------------------------------
        // Shared line renderer (pixel rows)
        // -----------------------------------------------------------------
        private static float LineHeight(PageLine l)
        {
            if (l == null) return 0f;
            if (l.Kind == LineKind.Header) return 28f;
            if (l.SliderSet != null && l.Options == null) return 54f;
            return 46f;
        }

        private float DrawLineList(List<PageLine> lines, string n, float x, float y, float w)
        {
            if (lines == null) return y;
            float top = VY, bottom = VY + VH;
            for (int i = 0; i < lines.Count; i++)
            {
                PageLine l = lines[i];
                float h = LineHeight(l);
                if (h <= 0f) continue;
                // Only build rows that intersect the viewport: long mod lists stay cheap.
                if (y + h >= _scroll + top - 16f && y <= _scroll + bottom + 16f)
                    DrawPageLine(l, n + i, x, y, w, h, true);
                y += h + 4f;
            }
            return y;
        }

        /// <summary>Draws one pixel row. Returns its height, or 0 when it draws nothing.</summary>
        private float DrawPageLine(PageLine l, string n, float x, float y, float w, float h, bool wire)
        {
            if (l == null) return 0f;
            _liveLines.Add(l);
            string label = l.Label ?? string.Empty;
            if (l.Kind == LineKind.Header)
            {
                Lbl(_scrollRoot, n + "H", label.ToUpperInvariant(), 10.5f, MutedCol, x + 4f, y + 5f, w - 8f, 20f, TextAlignmentOptions.MidlineLeft, true);
                return h;
            }
            if (l.Kind == LineKind.Image) return 0f;

            bool sw = l.Kind == LineKind.On || l.Kind == LineKind.Off;
            bool slider = l.SliderSet != null && l.Options == null;
            string sub = PageLines.Clean(l.Sub ?? string.Empty);
            Color bg = RowBg;
            Image row = null;
            if (wire) row = Bevel(n + "Bg", x, y + 1f, w, h - 2f, bg);

            float titleY = string.IsNullOrEmpty(sub) ? y + (h - 24f) * 0.5f : y + 4f;
            float titleH = string.IsNullOrEmpty(sub) ? 24f : 22f;
            Color lc = l.Kind == LineKind.Info ? SubCol : TextCol;
            Lbl(_scrollRoot, n + "T", Esc(label), 12.5f, lc, x + 12f, titleY, Mathf.Max(60f, w * 0.62f - 12f), titleH, TextAlignmentOptions.MidlineLeft, true);
            if (!string.IsNullOrEmpty(sub) && !slider)
                Lbl(_scrollRoot, n + "S", Esc(sub), 10f, SubCol, x + 12f, y + 23f, Mathf.Max(60f, w * 0.62f - 12f), 18f, TextAlignmentOptions.MidlineLeft, false);

            if (sw)
            {
                bool on = l.On;
                Action click = l.Click;
                Action settings = l.Settings;
                Mod mod = ModRegistry.Find(PageLines.Clean(label));
                if (mod != null && mod.Hidden) mod = null;
                float tx = x + w - 56f, ty = y + (h - 20f) * 0.5f;
                DrawToggleControl(n + "Sw", tx, ty, on);
                if (click != null && wire)
                {
                    string usage = mod != null ? mod.Name : null;
                    HitS(x, y + 1f, w, h - 2f, () => { try { click(); } catch (Exception e) { Plugin.Log?.LogWarning("Minecraft toggle: " + e.Message); } if (usage != null) CountUse(usage); _dirty = true; }, row, bg, RowHi);
                }
                if (settings != null || (mod != null && mod.HasSettings))
                {
                    float bx = x + w - 56f - 8f - 46f, by = y + (h - 24f) * 0.5f;
                    Image ob = Bevel(n + "Open", bx, by, 46f, 24f, C(46, 132, 108));
                    Lbl(_scrollRoot, n + "OpenT", "Open", 10.5f, Color.white, bx, by, 46f, 24f, TextAlignmentOptions.Center, true);
                    if (wire)
                    {
                        Action open = settings;
                        Mod m = mod;
                        HitS(bx - 2f, by - 2f, 50f, 28f, () => { if (open != null) open(); else OpenMod(m); _dirty = true; }, ob, C(46, 132, 108), C(62, 166, 136));
                    }
                }
                if (mod != null && Favorites.Contains(mod.Name))
                {
                    float textW = Mathf.Max(60f, w * 0.62f - 12f);
                    float sx = x + 12f + Mathf.Min(textW, Measure(label, 12.5f)) + 6f;
                    NonsenseUI.Image(NonsenseUI.TopLeft(n + "St", _scrollRoot, sx, y + (h - 12f) * 0.5f, 12f, 12f),
                        XerxArt.Icon("check"), Mint, Image.Type.Simple).raycastTarget = false;
                }
                return h;
            }

            if (slider)
            {
                float v = l.Min;
                try { if (l.SliderGet != null) v = l.SliderGet(); } catch { }
                float frac = l.Max > l.Min ? Mathf.Clamp01((v - l.Min) / (l.Max - l.Min)) : 0f;
                Lbl(_scrollRoot, n + "V", Esc(l.ValueText), 11.5f, Mint, x + w - 164f, y + 4f, 152f, 22f, TextAlignmentOptions.MidlineRight, true);
                float tx0 = x + 12f, tw = w - 24f, ty = y + 36f;
                Box(n + "TkO", tx0 - 1f, ty - 1f, tw + 2f, 6f, EdgeDark);
                Box(n + "Tk", tx0, ty, tw, 4f, C(36, 20, 60));
                Box(n + "Fl", tx0, ty, Mathf.Max(2f, tw * frac), 4f, Mint);
                Box(n + "KnO", tx0 + tw * frac - 7f, ty - 5f, 14f, 14f, EdgeDark);
                Box(n + "Kn", tx0 + tw * frac - 5f, ty - 3f, 10f, 10f, Color.white);
                if (wire)
                {
                    PageLine line = l;
                    float min = l.Min, max = l.Max;
                    bool whole = l.Whole;
                    HitDrag(x + 6f, y + 28f, w - 12f, h - 30f, (fx, fy) =>
                    {
                        float val = min + Mathf.Clamp01((fx * (w - 12f) - 6f) / Mathf.Max(1f, w - 24f)) * (max - min);
                        if (whole) val = Mathf.Round(val);
                        try { line.SliderSet?.Invoke(Mathf.Clamp(val, min, max)); } catch { }
                        _dirty = true;
                    });
                }
                return h;
            }

            float ctrlW = Mathf.Min(180f, w * 0.40f);
            float cx = x + w - ctrlW - 12f, cy = y + (h - 28f) * 0.5f;
            if (l.Options != null && l.Choose != null)
            {
                Image dd = Bevel(n + "Dd", cx, cy, ctrlW, 28f, C(50, 30, 84));
                Lbl(_scrollRoot, n + "DdT", Esc(l.ValueText), 11.5f, TextCol, cx + 10f, cy, ctrlW - 26f, 28f, TextAlignmentOptions.MidlineLeft, true);
                Lbl(_scrollRoot, n + "DdC", "v", 10f, SubCol, cx + ctrlW - 20f, cy, 14f, 28f, TextAlignmentOptions.Center, true);
                if (wire)
                {
                    PageLine line = l;
                    HitS(cx - 2f, cy - 2f, ctrlW + 4f, 32f, () =>
                    {
                        int sel = 0;
                        try { if (line.Selected != null) sel = line.Selected(); } catch { }
                        OpenList(line.Label ?? "Choose", line.Options, sel, i =>
                        {
                            try { line.Choose?.Invoke(i); } catch { }
                            _dirty = true;
                        }, new Rect(cx, cy - _scroll + 28f, ctrlW, 28f));
                    }, dd, C(50, 30, 84), C(70, 45, 112));
                }
                return h;
            }
            if (l.ColorGet != null && l.ColorSet != null)
            {
                Color c = Color.white;
                try { c = l.ColorGet(); } catch { }
                float swW = 44f;
                Image cb = Bevel(n + "CoB", x + w - swW - 12f, cy, swW, 28f, C(50, 30, 84));
                Box(n + "Co", x + w - swW - 8f, cy + 4f, swW - 8f, 20f, c);
                Lbl(_scrollRoot, n + "CoH", "#" + ColorUtility.ToHtmlStringRGB(c), 11f, SubCol, x + w - swW - 102f, cy, 88f, 28f, TextAlignmentOptions.MidlineRight, false);
                if (wire)
                {
                    PageLine line = l;
                    HitS(x + w - swW - 98f, cy - 2f, swW + 88f, 32f, () => OpenColor(line.Label ?? "Color", line.ColorGet, line.ColorSet), cb, C(50, 30, 84), C(70, 45, 112));
                }
                return h;
            }
            if (l.TextSet != null)
            {
                Image tb = Bevel(n + "Tx", cx, cy, ctrlW, 28f, C(38, 22, 62));
                string val = l.ValueText;
                string shown = string.IsNullOrEmpty(val) ? "<color=#" + ColorUtility.ToHtmlStringRGB(MutedCol) + ">Type...</color>" : Esc(val);
                Lbl(_scrollRoot, n + "TxT", shown, 11.5f, TextCol, cx + 10f, cy, ctrlW - 20f, 28f, TextAlignmentOptions.MidlineLeft, false);
                if (wire && l.Click != null)
                    HitS(cx - 2f, cy - 2f, ctrlW + 4f, 32f, l.Click, tb, C(38, 22, 62), C(58, 36, 92));
                return h;
            }
            if (l.Dec != null || l.Inc != null)
            {
                float bw = 28f;
                Image dec = Bevel(n + "Dc", cx, cy, bw, 28f, C(50, 30, 84));
                Lbl(_scrollRoot, n + "DcT", "<", 13f, TextCol, cx, cy, bw, 28f, TextAlignmentOptions.Center, true);
                Image inc = Bevel(n + "Ic", x + w - bw - 12f, cy, bw, 28f, C(50, 30, 84));
                Lbl(_scrollRoot, n + "IcT", ">", 13f, TextCol, x + w - bw - 12f, cy, bw, 28f, TextAlignmentOptions.Center, true);
                Lbl(_scrollRoot, n + "V", Esc(l.ValueText), 11.5f, TextCol, cx + bw, cy, ctrlW - 2f * bw - 12f, 28f, TextAlignmentOptions.Center, true);
                if (wire)
                {
                    if (l.Dec != null)
                    {
                        Action decA = l.Dec;
                        HitS(cx - 2f, cy - 2f, bw + 4f, 32f, () => { decA(); _dirty = true; }, dec, C(50, 30, 84), C(70, 45, 112));
                    }
                    if (l.Inc != null)
                    {
                        Action incA = l.Inc;
                        HitS(x + w - bw - 14f, cy - 2f, bw + 4f, 32f, () => { incA(); _dirty = true; }, inc, C(50, 30, 84), C(70, 45, 112));
                    }
                }
                return h;
            }
            if (l.Kind == LineKind.Action && l.Click != null)
            {
                string val = l.ValueText;
                if (string.IsNullOrEmpty(val)) val = "Open";
                float bw = Mathf.Clamp(Measure(val, 11f) + 24f, 54f, ctrlW);
                float right = x + w - 12f;
                bool gear = l.Settings != null;
                if (gear) right -= 52f;
                float ax = right - bw;
                Image ab = Bevel(n + "Ab", ax, cy, bw, 26f, C(46, 132, 108));
                Lbl(_scrollRoot, n + "AbT", Esc(val), 11f, Color.white, ax, cy, bw, 26f, TextAlignmentOptions.Center, true);
                if (wire)
                {
                    Action click = l.Click;
                    HitS(x, y + 1f, w, h - 2f, () => { try { click(); } catch (Exception e) { Plugin.Log?.LogWarning("Minecraft action: " + e.Message); } _dirty = true; }, row, bg, RowHi);
                    HitS(ax - 2f, cy - 2f, bw + 4f, 30f, () => { try { click(); } catch (Exception e) { Plugin.Log?.LogWarning("Minecraft action: " + e.Message); } _dirty = true; }, ab, C(46, 132, 108), C(62, 166, 136));
                    if (gear)
                    {
                        float gx = x + w - 50f;
                        Image gb = Bevel(n + "Gear", gx, cy, 38f, 26f, C(56, 34, 94));
                        Lbl(_scrollRoot, n + "GearT", "Open", 10f, Mint, gx, cy, 38f, 26f, TextAlignmentOptions.Center, true);
                        Action open = l.Settings;
                        HitS(gx - 2f, cy - 2f, 42f, 30f, () => { try { open(); } catch (Exception e) { Plugin.Log?.LogWarning("Minecraft settings: " + e.Message); } _dirty = true; }, gb, C(56, 34, 94), C(76, 48, 122));
                    }
                }
                return h;
            }
            Lbl(_scrollRoot, n + "V", Esc(l.ValueText), 11.5f, SubCol, x + w * 0.45f, y, w * 0.55f - 14f, h, TextAlignmentOptions.MidlineRight, false);
            return h;
        }
    }
}
