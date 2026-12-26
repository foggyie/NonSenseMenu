using System;
using System.Collections.Generic;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class MinecraftMenu
    {
        // -----------------------------------------------------------------
        // Palette (purple pixel blocks with mint highlights)
        // -----------------------------------------------------------------
        private static Color C(byte r, byte g, byte b, byte a = 255) { return new Color32(r, g, b, a); }
        private static readonly Color Mint = C(95, 240, 190);
        private static readonly Color TextCol = C(242, 237, 255);
        private static readonly Color SubCol = C(184, 166, 214);
        private static readonly Color MutedCol = C(142, 123, 174);
        private static readonly Color EdgeDark = C(27, 15, 46);
        private static readonly Color BgDark = C(34, 19, 56);
        private static readonly Color RowBg = C(64, 37, 107);
        private static readonly Color RowHi = C(90, 57, 143);
        private static readonly Color BtnBg = C(108, 70, 168);
        private static readonly Color BtnHi = C(142, 102, 201);
        private static readonly Color DangerCol = C(255, 118, 130);
        private static readonly Color OffKnob = C(156, 144, 176);

        private enum View { Tab, Search, Mod, Page }

        private sealed class Hit
        {
            public float X, Y, Bw, Bh;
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
        private static readonly float[] RefreshEvery = { 0.15f, 0.25f, 0.4f, 0.7f };

        private View _view = View.Tab;
        private Mod _mod;
        private View _modBack = View.Tab;
        private float _scroll, _contentH = VH;
        private float _nextCheck, _lastBuild = -100f;
        private float _fps = 60f, _menuMs;
        private TextMeshProUGUI _footStats, _footPlayers;
        private float _statAt, _playersAt = -100f;
        private int _playersShown = -1;

        private Rect RectOf(Hit h)
        {
            if (h == null) return Far;
            if (_pop != Pop.None && !h.InPop) return Far;
            if (!h.Scroll) return new Rect(h.X, h.Y, h.Bw, h.Bh);
            float x0 = Mathf.Max(h.X, VX), x1 = Mathf.Min(h.X + h.Bw, VX + VW);
            float y0 = h.Y - _scroll, y1 = y0 + h.Bh;
            float top = Mathf.Max(y0, VY), bottom = Mathf.Min(y1, VY + VH);
            if (x1 - x0 < 4f || bottom - top < 4f) return Far;
            return new Rect(x0, top, x1 - x0, bottom - top);
        }

        private void ScrollBy(float delta)
        {
            if (_pop != Pop.None) return;
            SetScroll(_scroll + delta * (_screen ? 120f : 1f));
        }

        private void SetScroll(float value)
        {
            float max = Mathf.Max(0f, _contentH - VH);
            float next = Mathf.Clamp(value, 0f, max);
            if (Mathf.Abs(next - _scroll) > 0.001f)
            {
                _scroll = next;
                _dirty = true;
            }
            if (_scrollRoot != null) _scrollRoot.anchoredPosition = new Vector2(-VX, VY + _scroll);
            _sticky.Has = false;
        }

        private string ChromeKey()
        {
            return TabIndex().ToString() + "|" + (_networked != null && _networked.Value ? 1 : 0);
        }

        private void Use(float bottom)
        {
            _contentH = Mathf.Max(VH, bottom + 14f - VY);
        }

        private void Go(View view)
        {
            if (_pop != Pop.None) ClosePop();
            _view = view;
            _scroll = 0f;
            _page = 0;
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

        // -----------------------------------------------------------------
        // Refresh / build (signature-cached: only rebuild when content changes)
        // -----------------------------------------------------------------
        private void TickLive()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f) _fps = Mathf.Lerp(_fps, 1f / dt, 0.06f);
            if (Time.unscaledTime >= _statAt)
            {
                _statAt = Time.unscaledTime + 0.2f;
                UpdateFoot();
            }
        }

        private void UpdateFoot()
        {
            if (_footStats != null)
            {
                string stats = Mathf.RoundToInt(_fps) + " fps, menu " + _menuMs.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "ms";
                _footStats.text = "<color=#5FF0BE>v0.9</color>  " + stats;
            }
            if (_footPlayers != null && Time.unscaledTime >= _playersAt)
            {
                _playersAt = Time.unscaledTime + 0.5f;
                int players = 0;
                try { players = NonsenseMenu.Mods.Player.PlayerActions.GetPlayers().Count; } catch { }
                if (players != _playersShown)
                {
                    _playersShown = players;
                    _footPlayers.text = "Players: " + players;
                }
            }
        }

        private void Refresh()
        {
            if (!_dirty && Time.unscaledTime < _nextCheck) return;
            float minGap = _dragHit != null ? 0.03f : _scrollDrag ? 0.015f : 0.05f;
            if (Time.unscaledTime - _lastBuild < minGap) return;
            _nextCheck = Time.unscaledTime + RefreshEvery[Quality];
            Prepare();
            string sig = BuildSignature();
            if (!_dirty && sig == _sig) return;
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
            var sw = System.Diagnostics.Stopwatch.StartNew();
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
                _footStats = null;
                _footPlayers = null;
                DrawChrome();
                _chromeHits.AddRange(_hits);
            }
            else _hits.AddRange(_chromeHits);
            Clear(_scrollRoot);
            Clear(_popRoot);
            _liveLines.Clear();
            DrawPage();
            DrawPop();
            sw.Stop();
            float ms = (float)sw.Elapsed.TotalMilliseconds;
            _menuMs = Mathf.Lerp(_menuMs <= 0f ? ms : _menuMs, ms, 0.25f);
            UpdateFoot();
        }

        private static void Clear(RectTransform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        // -----------------------------------------------------------------
        // Drawing helpers
        // -----------------------------------------------------------------
        private Image Box(string name, float x, float y, float w, float h, Color color, Transform parent = null)
        {
            Transform t = parent ?? _scrollRoot;
            Image img = NonsenseUI.Image(NonsenseUI.TopLeft(name, t, x, y, w, h), MinecraftArt.White(), color, Image.Type.Simple);
            img.raycastTarget = false;
            return img;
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

        private static float Measure(string text, float size)
        {
            return string.IsNullOrEmpty(text) ? 0f : text.Length * size * 0.56f;
        }

        private static string Esc(string s)
        {
            return string.IsNullOrEmpty(s) ? string.Empty : s.Replace("<", "<noparse><</noparse>");
        }

        private static Color Lighten(Color c, float k)
        {
            return new Color(Mathf.Clamp01(c.r + k), Mathf.Clamp01(c.g + k), Mathf.Clamp01(c.b + k), c.a);
        }

        /// <summary>Flat pixel block with a 2px bevel: dark outline, light top/left, dark bottom/right.</summary>
        private Image Bevel(string name, float x, float y, float w, float h, Color bg, Transform parent = null)
        {
            Transform t = parent ?? _scrollRoot;
            Box(name + "O", x - 2f, y - 2f, w + 4f, h + 4f, EdgeDark, t);
            Image img = Box(name, x, y, w, h, bg, t);
            Box(name + "T", x, y, w, 2f, Lighten(bg, 0.14f), t);
            Box(name + "L", x, y, 2f, h, Lighten(bg, 0.08f), t);
            Box(name + "B", x, y + h - 2f, w, 2f, new Color(bg.r * 0.62f, bg.g * 0.62f, bg.b * 0.62f, 1f), t);
            Box(name + "R", x + w - 2f, y, 2f, h, new Color(bg.r * 0.7f, bg.g * 0.7f, bg.b * 0.7f, 1f), t);
            return img;
        }

        private void AddHit(float x, float y, float w, float h, Action click, Image img, Color baseCol, Color over)
        {
            _hits.Add(new Hit { X = x, Y = y, Bw = w, Bh = h, Click = click, Img = img, Base = baseCol, Over = over, InPop = _buildingPop });
        }

        private void HitS(float x, float y, float w, float h, Action click, Image img = null, Color? baseCol = null, Color? over = null)
        {
            _hits.Add(new Hit
            {
                X = x, Y = y, Bw = w, Bh = h, Click = click, Scroll = true, Img = img,
                Base = baseCol ?? new Color(1f, 1f, 1f, 0f), Over = over ?? new Color(1f, 1f, 1f, 0.08f)
            });
        }

        private void HitDrag(float x, float y, float w, float h, Action<float, float> drag, Image img = null)
        {
            _hits.Add(new Hit { X = x, Y = y, Bw = w, Bh = h, Drag = drag, Scroll = true, Img = img });
        }

        private void Toast(string title, string text)
        {
            try { _menu.ShowToast(title, text); } catch { }
        }

        // -----------------------------------------------------------------
        // Chrome: pixel panel, header, shared tabs, footer
        // -----------------------------------------------------------------
        private void DrawChrome()
        {
            // Panel.
            Box("PanelOut", 21f, 9f, 678f, 462f, EdgeDark, _root);
            Image panel = NonsenseUI.Image(NonsenseUI.TopLeft("PanelBg", _root, 24f, 12f, 672f, 456f), MinecraftArt.Panel(), Color.white, Image.Type.Simple);
            panel.raycastTarget = false;
            Box("PanelTop", 25f, 13f, 670f, 2f, C(146, 106, 206), _root);
            Box("PanelLeft", 25f, 13f, 2f, 454f, C(124, 88, 182), _root);
            Box("PanelBot", 25f, 465f, 670f, 2f, C(36, 20, 60), _root);
            Box("PanelRight", 695f, 13f, 2f, 454f, C(46, 26, 76), _root);
            Box("PanelIn", 30f, 18f, 660f, 444f, new Color(0f, 0f, 0f, 0.10f), _root);
            Box("PanelInT", 30f, 18f, 660f, 2f, new Color(1f, 1f, 1f, 0.05f), _root);

            // Header: Search left, Nonsense title, Disconnect right.
            Image srb = Bevel("SearchB", 40f, 24f, 104f, 32f, C(56, 34, 94), _root);
            Lbl(_root, "SearchT", "Search", 13f, Mint, 40f, 24f, 104f, 32f, TextAlignmentOptions.Center, true);
            AddHit(40f, 24f, 104f, 32f, StartSearch, srb, C(56, 34, 94), C(76, 48, 122));

            Lbl(_root, "TitleSh", "Nonsense", 30f, C(24, 13, 42), 282f, 22f, 160f, 40f, TextAlignmentOptions.Center, true);
            Lbl(_root, "TitleT", "Nonsense", 30f, Mint, 280f, 20f, 160f, 40f, TextAlignmentOptions.Center, true);
            if (_networked != null && _networked.Value)
            {
                Box("NetDot", 464f, 36f, 8f, 8f, Mint, _root);
                Lbl(_root, "NetT", "NET", 10f, Mint, 476f, 29f, 34f, 22f, TextAlignmentOptions.MidlineLeft, true);
            }

            Image discB = Bevel("DiscB", 576f, 24f, 104f, 32f, C(128, 52, 86), _root);
            Lbl(_root, "DiscT", "Disconnect", 13f, C(255, 228, 232), 576f, 24f, 104f, 32f, TextAlignmentOptions.Center, true);
            AddHit(576f, 24f, 104f, 32f, Disconnect, discB, C(128, 52, 86), C(158, 66, 104));

            // Tabs: the same ten shared tabs every menu style shows.
            int active = TabIndex();
            string[] names = SimpleTabs.TabNames();
            const float areaX = 40f, areaW = 636f, gap = 4f;
            float tw = (areaW - gap * (names.Length - 1)) / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                float x = areaX + (tw + gap) * i;
                bool on = i == active;
                Color bg = on ? C(92, 57, 148) : C(47, 27, 78);
                Image tab = Bevel("Tab" + i, x, 72f, tw, 28f, bg, _root);
                Lbl(_root, "TabT" + i, names[i], 10.5f, on ? Color.white : C(205, 190, 228), x, 72f, tw, 28f, TextAlignmentOptions.Center, true);
                int idx = i;
                AddHit(x - 2f, 70f, tw + 4f, 32f, () => TabClick(idx), tab, bg, on ? C(112, 74, 170) : C(64, 39, 102));
                if (on) Box("TabLine" + i, x + 2f, 101f, tw - 4f, 3f, Mint, _root);
            }

            // Footer.
            Box("FootLine", 34f, 420f, 652f, 2f, C(35, 20, 58), _root);
            Box("FootLineHi", 34f, 422f, 652f, 1f, new Color(1f, 1f, 1f, 0.06f), _root);
            int players = 0;
            try { players = NonsenseMenu.Mods.Player.PlayerActions.GetPlayers().Count; } catch { }
            _playersShown = players;
            _footPlayers = Lbl(_root, "FootPlayers", "Players: " + players, 13f, Mint, 44f, 430f, 160f, 22f, TextAlignmentOptions.MidlineLeft, true);
            _footStats = Lbl(_root, "FootStats", "", 12.5f, TextCol, 390f, 430f, 286f, 22f, TextAlignmentOptions.MidlineRight, false);
        }

        private int TabIndex()
        {
            switch (_view)
            {
                case View.Tab: return _tab;
                case View.Mod:
                    if (_modBack == View.Tab) return _tab;
                    if (_modBack == View.Page) return TabOf(_auxBack);
                    return 0;
                case View.Page: return TabOf(_auxBack);
                case View.Search: return TabOf(_searchBack);
                default: return 0;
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

        private static string TabName(int i)
        {
            if (i < 0 || i >= SimpleTabs.Tabs.Length) return string.Empty;
            return SimpleTabs.Tabs[i].Name;
        }

        private void TabClick(int i)
        {
            OpenTab(i);
        }

        // -----------------------------------------------------------------
        // Shared pixel widgets
        // -----------------------------------------------------------------
        private const float RowX = 44f, RowW = 632f, RowH = 38f, RowGap = 4f;
        private const float PagerY = 386f;

        private void DrawToggleControl(string n, float tx, float ty, bool on)
        {
            Color track = on ? C(48, 150, 122) : C(36, 20, 60);
            Box(n + "TrO", tx - 2f, ty - 2f, 46f, 24f, EdgeDark);
            Image tr = Box(n + "Tr", tx, ty, 42f, 20f, track);
            Box(n + "TrT", tx, ty, 42f, 2f, Lighten(track, 0.16f));
            Box(n + "TrB", tx, ty + 18f, 42f, 2f, new Color(track.r * 0.66f, track.g * 0.66f, track.b * 0.66f, 1f));
            Color kc = on ? Color.white : OffKnob;
            Box(n + "KnO", (on ? tx + 22f : tx + 2f) - 1f, ty + 1f, 20f, 18f, EdgeDark);
            Box(n + "Kn", on ? tx + 23f : tx + 3f, ty + 3f, 16f, 14f, kc);
            Lbl(_scrollRoot, n + "OnT", on ? "ON" : "OFF", 10.5f, on ? Mint : MutedCol, tx - 42f, ty - 1f, 36f, 22f, TextAlignmentOptions.MidlineRight, true);
        }

        private void BackBtn(Action click)
        {
            Image btn = Bevel("BackB", RowX, 112f, 62f, 24f, C(56, 34, 94));
            Lbl(_scrollRoot, "BackT", "< Back", 12f, TextCol, RowX, 112f, 62f, 24f, TextAlignmentOptions.Center, true);
            HitS(RowX - 2f, 110f, 66f, 28f, click, btn, C(56, 34, 94), C(76, 48, 122));
        }
    }
}
