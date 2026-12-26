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
    internal sealed partial class XerxMenu
    {
        // -----------------------------------------------------------------
        // Palette
        // -----------------------------------------------------------------
        private struct Pal
        {
            public Color Bg, Edge, Text, Soft, Faint, Danger, Field, Hover, Knob, Off;
        }

        private static Color C(byte r, byte g, byte b, byte a = 255) { return new Color32(r, g, b, a); }
        private static Color Al(Color c, float a) { return new Color(c.r, c.g, c.b, a); }
        private static readonly Color Ink = new Color(21f / 255f, 21f / 255f, 20f / 255f, 1f);

        internal static readonly string[] ThemeNames = { "Cyan", "Violet", "Rose", "Lime", "Amber" };
        internal static readonly Color[] ThemeColors =
        {
            new Color32(10, 217, 224, 255), new Color32(158, 110, 250, 255), new Color32(255, 89, 145, 255),
            new Color32(122, 224, 87, 255), new Color32(255, 173, 64, 255)
        };
        internal static readonly string[] ThemeHex = { "0AD9E0", "9E6EFA", "FF5991", "7AE057", "FFAD40" };

        private Pal P
        {
            get
            {
                Color acc = Accent;
                int style = _panelStyle != null ? Mathf.Clamp(_panelStyle.Value, 0, 2) : 0;
                Color bg, edge;
                if (style == 1) { bg = new Color(16f / 255f, 17f / 255f, 19f / 255f, 0.74f); edge = new Color(1f, 1f, 1f, 0.17f); }
                else if (style == 2) { bg = new Color(4f / 255f, 4f / 255f, 5f / 255f, 1f); edge = new Color(acc.r, acc.g, acc.b, 0.38f); }
                else { bg = C(21, 21, 20); edge = new Color(1f, 1f, 1f, 0.10f); }
                return new Pal
                {
                    Bg = bg, Edge = edge, Text = C(238, 236, 231), Soft = C(156, 152, 144), Faint = C(110, 106, 99),
                    Danger = C(242, 134, 122), Field = new Color(1f, 1f, 1f, 0.045f), Hover = new Color(1f, 1f, 1f, 0.07f),
                    Knob = Color.white, Off = new Color(1f, 1f, 1f, 0.16f)
                };
            }
        }

        private Color Accent
        {
            get
            {
                Color c;
                string hex = _accent != null ? _accent.Value : "0AD9E0";
                if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out c)) return c;
                return ThemeColors[_theme != null ? Mathf.Clamp(_theme.Value, 0, ThemeColors.Length - 1) : 0];
            }
        }

        private string AccentHexNow { get { return ColorUtility.ToHtmlStringRGB(Accent); } }

        private void SetTheme(int index)
        {
            index = ((index % ThemeColors.Length) + ThemeColors.Length) % ThemeColors.Length;
            if (_theme != null) _theme.Value = index;
            if (_accent != null) _accent.Value = ThemeHex[index];
            _dirty = true;
        }

        // -----------------------------------------------------------------
        // Model
        // -----------------------------------------------------------------
        private enum View { Tab, Search, Mod, Page }

        private sealed class Hit
        {
            public float X, Y, Bw, Bh;     // page coords when Scroll, canvas coords otherwise
            public bool Scroll, InPop;
            public Action Click;
            public Action<float, float> Drag;
            public Image Img;
            public Color Base, Over;
        }

        private readonly List<Hit> _hits = new List<Hit>();
        private readonly List<Hit> _chromeHits = new List<Hit>();
        private string _chromeKey = string.Empty;
        private Func<Hit, Rect> _rectOfHit;
        private Func<Hit, Rect> RectOfHit { get { return _rectOfHit ?? (_rectOfHit = RectOf); } }
        private static readonly Rect Far = new Rect(-5000f, -5000f, 1f, 1f);

        private View _view = View.Tab;
        private float _scroll, _contentH = VH;
        private float _nextCheck, _lastBuild = -100f;
        private string _sig = string.Empty;
        private const float PX = 84f;   // page content left, canvas 124
        private static readonly float[] RefreshEvery = { 0.15f, 0.25f, 0.4f, 0.7f };

        private List<NonsensePage> _pages;
        private string _pagesKey;
        private int _pagesStamp;
        private int _enabledVersion = -1;
        private string _liveHead = string.Empty;
        private float _liveAt;

        private Rect RectOf(Hit h)
        {
            if (h == null) return Far;
            if (_pop != Pop.None && !h.InPop) return Far;
            if (!h.Scroll) return new Rect(h.X, h.Y, h.Bw, h.Bh);
            float cx = h.X + 40f;
            float x0 = Mathf.Max(cx, VX), x1 = Mathf.Min(cx + h.Bw, VX + VW);
            float y0 = h.Y - _scroll, y1 = y0 + h.Bh;
            float top = Mathf.Max(y0, VY), bottom = Mathf.Min(y1, VY + VH);
            if (x1 - x0 < 4f || bottom - top < 4f) return Far;
            return new Rect(x0, top, x1 - x0, bottom - top);
        }

        private void ScrollBy(float delta) { if (_pop == Pop.None) SetScroll(_scroll + delta * (_screen ? 120f : 1f)); }

        private void SetScroll(float value)
        {
            float max = Mathf.Max(0f, _contentH - VH);
            float next = Mathf.Clamp(value, 0f, max);
            if (Mathf.Abs(next - _scroll) > 0.001f)
            {
                _scroll = next;
                _dirty = true;
            }
            // The scroll root is anchored at canvas x 40 (= live root x 0) and
            // scrolled under the viewport, so pages draw in live root coordinates.
            if (_scrollRoot != null) _scrollRoot.anchoredPosition = new Vector2(-PX, VY + _scroll);
            _sticky.Has = false;
        }

        private void Go(View view)
        {
            _view = view;
            _scroll = 0f;
            if (_pop != Pop.None) ClosePop();
            _dirty = true;
            _nextCheck = 0f;
        }

        private void Back()
        {
            if (_edit != null) { FinishKeys(false); return; }
            if (_pop != Pop.None) { ClosePop(); return; }
            switch (_view)
            {
                case View.Mod: Go(_modBack); return;
                case View.Page: Go(_auxBack); return;
                case View.Search: Go(_searchBack); return;
                default:
                    if (_screen) SetOpen(false);
                    return;
            }
        }

        private int TabOf(View view)
        {
            if (view == View.Tab) return _tab;
            if (view == View.Page) return TabOf(_auxBack);
            if (view == View.Mod) return _modBack == View.Tab ? _tab : TabOf(_modBack);
            if (view == View.Search) return TabOf(_searchBack);
            return 0;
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
                ReplacePage(EnabledModsPage.Tag, () => EnabledModsPage.Build(_menu), "Xerx enabled page");
            }
            if (_playersPage.ShouldRebuild())
            {
                ReplacePage(NonsenseMenu.Mods.Player.PlayerActions.PlayersTag,
                    () => NonsenseMenu.Mods.Player.PlayerActions.BuildPlayersPage(_menu), "Xerx players page");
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
                catch (Exception e) { Plugin.Log?.LogWarning("Xerx pages: " + e.Message); }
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

        private string StateHead()
        {
            var sb = new StringBuilder(160);
            List<NonsensePage> pages = Pages();
            sb.Append((int)_view).Append('|').Append(_tab).Append('|').Append(_subGroup ?? string.Empty)
              .Append('|').Append(_pagesStamp).Append('|')
              .Append(_mod != null ? _mod.GetType().AssemblyQualifiedName : string.Empty).Append('|')
              .Append(_config != null ? _config.Revision : 0).Append('|').Append(Mod.StateVersion)
              .Append('|').Append(_query ?? string.Empty).Append('|').Append(PopSignature())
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

        private string StateKey()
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

        private string ChromeKey()
        {
            return TabOf(_view).ToString() + "|" + (_accent != null ? (_accent.Value ?? string.Empty) : string.Empty)
                + "|" + (_theme != null ? _theme.Value : 0) + "|" + (_panelStyle != null ? _panelStyle.Value : 0);
        }

        // -----------------------------------------------------------------
        // Refresh / build
        // -----------------------------------------------------------------
        private void Refresh()
        {
            if (!_dirty && Time.unscaledTime < _nextCheck) return;
            float minGap = _dragHit != null ? 0.03f : _scrollDrag ? 0.015f : 0.05f;
            if (Time.unscaledTime - _lastBuild < minGap) return;
            _nextCheck = Time.unscaledTime + RefreshEvery[Quality];
            string key = StateKey();
            if (!_dirty && key == _sig) return;
            _dirty = false;
            _lastBuild = Time.unscaledTime;
            Build();
            _liveHead = StateHead();
            _liveSig = SampleLive();
            _liveAt = Time.unscaledTime + 0.75f;
            _sig = _liveHead + "|" + _liveSig;
        }

        private void Build()
        {
            Pal p = P;
            string chromeKey = ChromeKey();
            bool rebuildChrome = chromeKey != _chromeKey;
            if (_hover != null && _hover.Img != null) _hover.Img.color = _hover.Base;
            _hover = null;
            _sticky.Has = false;
            _hits.Clear();
            if (rebuildChrome)
            {
                _chromeKey = chromeKey;
                _chromeHits.Clear();
                Clear(_root);
                DrawChrome(p);
                _chromeHits.AddRange(_hits);
            }
            else _hits.AddRange(_chromeHits);
            Clear(_scrollRoot);
            Clear(_popRoot);
            _liveLines.Clear();
            DrawPage(p);
            BuildPop(p);
        }

        private static void Clear(RectTransform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        // -----------------------------------------------------------------
        // Chrome: panel, rail, tabs
        // -----------------------------------------------------------------
        private void RailCell(string name, float y, Sprite glyph, Color color, Action click)
        {
            Image img = NonsenseUI.Image(NonsenseUI.TopLeft("Rail" + name, _root, 10f, y - 1f, 36f, 36f), NonsenseSprites.Rounded(10), new Color(1f, 1f, 1f, 0f));
            Icon(_root, "RailI" + name, glyph, 20f, y + 9f, 16f, color);
            AddHit(11f, y, 34f, 34f, click, img, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0.08f));
        }

        private void DrawChrome(Pal p)
        {
            Color line = new Color(1f, 1f, 1f, 0.085f);
            // One panel for the bar and the page, plus the rail.
            Box("PanelRim", 60f, 8f, 652f, 466f, p.Edge, 14, _root);
            Box("Panel", 61f, 9f, 650f, 464f, p.Bg, 13, _root);
            Box("Hair", 76f, 51.5f, 620f, 1f, line, 0, _root);
            Box("RailRim", 6f, 92f, 44f, 336f, p.Edge, 12, _root);
            Box("Rail", 7f, 93f, 42f, 334f, p.Bg, 11, _root);
            Icon(_root, "RailLogo", XerxArt.Logo(), 14f, 101f, 28f, Accent);
            AddHit(10f, 98f, 36f, 34f, () => OpenTab(0), null, Color.clear, Color.clear);
            Box("RailDiv1", 17f, 140f, 22f, 1f, line, 0, _root);
            Box("RailDiv2", 17f, 184f, 22f, 1f, line, 0, _root);

            RailCell("Leave", 149f, XerxArt.Logout(), p.Danger, LeaveRoom);
            RailCell("Search", 193f, XerxArt.Search(), C(214, 211, 204), StartSearch);

            // Tabs: the same ten shared tabs every menu style shows.
            int active = TabOf(_view);
            Color acc = Accent;
            string[] names = SimpleTabs.TabNames();
            const float areaX = 64f, areaW = 644f, gap = 4f;
            float tw = (areaW - gap * (names.Length - 1)) / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                float x = areaX + (tw + gap) * i;
                bool on = i == active;
                Image bg = NonsenseUI.Image(NonsenseUI.TopLeft("Tab" + i, _root, x, 10f, tw, 34f), NonsenseSprites.Rounded(8), new Color(1f, 1f, 1f, 0f));
                Lbl(_root, "TabT" + i, names[i], 11.5f, on ? p.Text : C(134, 130, 123), x, 10f, tw, 34f, TextAlignmentOptions.Center, on);
                int idx = i;
                AddHit(x, 10f, tw, 34f, () => TabClick(idx), bg, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0.05f));
                if (on) Box("TabLine" + i, x + tw * 0.5f - 8f, 40f, 16f, 2.5f, acc, 2, _root);
            }
        }

        private static string TabName(int i)
        {
            if (i < 0 || i >= SimpleTabs.Tabs.Length) return string.Empty;
            return SimpleTabs.Tabs[i].Name;
        }

        private void TabClick(int i)
        {
            OpenTab(i);
        }

        private void DrawPage(Pal p)
        {
            _contentH = VH;
            switch (_view)
            {
                case View.Tab: DrawTab(p); break;
                case View.Page: DrawAux(p); break;
                case View.Mod: DrawMod(p); break;
                case View.Search: DrawSearch(p); break;
            }
            SetScroll(_scroll);
        }

        // -----------------------------------------------------------------
        // Small drawing helpers (page coordinates on the scroll root)
        // -----------------------------------------------------------------
        private Image Box(string name, float x, float y, float w, float h, Color color, int radius = 0, Transform parent = null)
        {
            Transform t = parent ?? _scrollRoot;
            Image img = NonsenseUI.Image(NonsenseUI.TopLeft(name, t, x, y, w, h), radius > 0 ? NonsenseSprites.Rounded(radius) : NonsenseSprites.White(), color,
                radius > 0 ? Image.Type.Sliced : Image.Type.Simple);
            img.raycastTarget = false;
            return img;
        }

        private static void Icon(Transform parent, string name, Sprite sprite, float x, float y, float size, Color color)
        {
            if (sprite == null) return;
            Image img = NonsenseUI.Image(NonsenseUI.TopLeft(name, parent, x, y, size, size), sprite, color, Image.Type.Simple);
            img.raycastTarget = false;
        }

        private void Ico(string name, string glyph, float x, float y, float size, Color color)
        {
            Icon(_scrollRoot, name, XerxArt.Icon(glyph), x, y, size, color);
        }

        private void RoundIcon(string name, float x, float y, float d, string glyph, float iconSize, Color iconColor)
        {
            Box(name + "Bg", x, y, d, d, new Color(1f, 1f, 1f, 0.06f), Mathf.RoundToInt(d * 0.5f));
            float o = (d - iconSize) * 0.5f;
            Ico(name + "I", glyph, x + o, y + o, iconSize, iconColor);
        }

        private static TextMeshProUGUI Lbl(Transform parent, string name, string text, float size, Color color, float x, float y, float w, float h,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool bold = false)
        {
            TextMeshProUGUI label = NonsenseUI.Label(parent, name, text, size, color, x, y, w, h, align, bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = true;
            label.raycastTarget = false;
            return label;
        }

        private void At(string name, float x, float cy, string text, float size, Color color, bool bold = false)
        {
            Lbl(_scrollRoot, name, text ?? string.Empty, size, color, x, cy - 11f, Mathf.Max(60f, Measure(text, size) + 20f), 22f, TextAlignmentOptions.MidlineLeft, bold);
        }

        private void AtR(string name, float right, float cy, string text, float size, Color color, bool bold = false)
        {
            float w = Mathf.Max(40f, Measure(text, size) + 16f);
            Lbl(_scrollRoot, name, text ?? string.Empty, size, color, right - w, cy - 11f, w, 22f, TextAlignmentOptions.MidlineRight, bold);
        }

        private void AtC(string name, float cx, float cy, string text, float size, Color color, bool bold = false)
        {
            float w = Mathf.Max(40f, Measure(text, size) + 16f);
            Lbl(_scrollRoot, name, text ?? string.Empty, size, color, cx - w * 0.5f, cy - 11f, w, 22f, TextAlignmentOptions.Center, bold);
        }

        private Image Field(Transform parent, string name, float x, float y, float w, float h, Pal p, int radius = 10)
        {
            return NonsenseUI.Image(NonsenseUI.TopLeft(name, parent, x, y, w, h), NonsenseSprites.Rounded(radius), p.Field, Image.Type.Sliced);
        }

        private void AddHit(float x, float y, float w, float h, Action click, Image img, Color baseCol, Color over)
        {
            _hits.Add(new Hit { X = x, Y = y, Bw = w, Bh = h, Click = click, Img = img, Base = baseCol, Over = over, InPop = _buildingPop });
        }

        private void HitS(float x, float y, float w, float h, Action click, Image img = null, Color? baseCol = null, Color? over = null)
        {
            _hits.Add(new Hit
            {
                X = x, Y = y, Bw = w, Bh = h, Click = click, Img = img, Scroll = true,
                Base = baseCol ?? new Color(1f, 1f, 1f, 0f), Over = over ?? new Color(1f, 1f, 1f, 0.07f)
            });
        }

        private void HitDrag(float x, float y, float w, float h, Action<float, float> drag, Image img = null)
        {
            _hits.Add(new Hit { X = x, Y = y, Bw = w, Bh = h, Drag = drag, Img = img, Scroll = true });
        }

        private static float Measure(string text, float size)
        {
            return string.IsNullOrEmpty(text) ? 0f : text.Length * size * 0.56f;
        }

        private static string Esc(string s)
        {
            return string.IsNullOrEmpty(s) ? string.Empty : s.Replace("<", "<noparse><</noparse>");
        }

        private static string Hex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }

        private void Toast(string title, string text)
        {
            try { _menu.ShowToast(title, text); } catch { }
        }

        // -----------------------------------------------------------------
        // Shared widgets
        // -----------------------------------------------------------------
        private void BackBtn(Action click)
        {
            Image b = Box("Back", 84f, 74f, 28f, 28f, new Color(1f, 1f, 1f, 0.05f), 8);
            Ico("BackI", "left", 91.5f, 81.5f, 13f, C(214, 211, 204));
            HitS(84f, 74f, 28f, 28f, click, b, b.color, new Color(1f, 1f, 1f, 0.10f));
        }

        private void ToggleSw(string name, float x, float y, bool on, Action click)
        {
            Box(name + "Tr", x, y, 40f, 24f, on ? Accent : new Color(1f, 1f, 1f, 0.16f), 12);
            Box(name + "Kn", on ? x + 18f : x + 4f, y + 3f, 18f, 18f, Color.white, 9);
            if (click != null) HitS(x - 6f, y - 4f, 52f, 32f, click);
        }
    }
}
