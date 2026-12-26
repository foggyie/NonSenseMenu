using System;
using System.Globalization;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class MinecraftMenu
    {
        private enum Pop { None, List, Color, Keys }

        private Pop _pop = Pop.None;
        private bool _buildingPop;
        private TextEdit _edit;

        private string _listTitle;
        private string[] _listOptions;
        private int _listSel;
        private Action<int> _listPick;
        private Rect _listAnchor;

        private string _colTitle;
        private float _colH, _colS, _colV;
        private Action<Color> _colSet;

        private static readonly Color[] Presets =
        {
            new Color(1f, 1f, 1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.94f, 0.27f, 0.27f), new Color(0.96f, 0.62f, 0.04f),
            new Color(0.98f, 0.85f, 0.2f), new Color(0.13f, 0.77f, 0.37f), new Color(0.13f, 0.72f, 0.81f), new Color(0.31f, 0.49f, 1f),
            new Color(0.55f, 0.36f, 0.96f), new Color(0.93f, 0.28f, 0.6f)
        };

        private void ClosePop()
        {
            if (_pop == Pop.Keys) _edit = null;
            _pop = Pop.None;
            _dirty = true;
        }

        private string PopSignature()
        {
            switch (_pop)
            {
                case Pop.List: return "L" + _listTitle + _listSel;
                case Pop.Color: return "C" + _colH.ToString("0.000", CultureInfo.InvariantCulture) + _colS.ToString("0.000", CultureInfo.InvariantCulture) + _colV.ToString("0.000", CultureInfo.InvariantCulture);
                case Pop.Keys: return _edit != null ? "K" + _edit.Title + "=" + _edit.Text + (_edit.Shift ? "^" : "") : "K";
                default: return "";
            }
        }

        private void OpenList(string title, string[] options, int selected, Action<int> pick, Rect anchor)
        {
            if (options == null || options.Length == 0) return;
            _listTitle = title;
            _listOptions = options;
            _listSel = selected;
            _listPick = pick;
            _listAnchor = anchor;
            _pop = Pop.List;
            _dirty = true;
        }

        private void OpenColor(string title, Func<Color> get, Action<Color> set)
        {
            if (get == null || set == null) return;
            Color c = Color.white;
            try { c = get(); } catch { }
            Color.RGBToHSV(c, out _colH, out _colS, out _colV);
            _colTitle = title;
            _colSet = set;
            _pop = Pop.Color;
            _dirty = true;
        }

        private void ApplyColor()
        {
            Color c = Color.HSVToRGB(_colH, _colS, _colV);
            try { _colSet?.Invoke(c); } catch { }
        }

        private void DrawPop()
        {
            if (_pop == Pop.None) return;
            _buildingPop = true;
            try
            {
                Image back = NonsenseUI.Image(NonsenseUI.TopLeft("PopBack", _popRoot, 0f, 0f, W, H), NonsenseSprites.White(), new Color(0f, 0f, 0f, 0.48f), Image.Type.Simple);
                AddHit(0f, 0f, W, H, () => { if (_pop == Pop.Keys) FinishKeys(false); else ClosePop(); }, back, back.color, back.color);
                switch (_pop)
                {
                    case Pop.List: BuildListPop(); break;
                    case Pop.Color: BuildColorPop(); break;
                    case Pop.Keys: BuildKeysPop(); break;
                }
            }
            finally { _buildingPop = false; }
        }

        private Image PopBox(string name, float x, float y, float w, float h)
        {
            Box(name + "Sh", x - 3f, y - 3f, w + 6f, h + 6f, EdgeDark, _popRoot);
            Image fill = Box(name, x, y, w, h, C(48, 27, 80), _popRoot);
            Box(name + "Top", x, y, w, 2f, C(124, 88, 182), _popRoot);
            Box(name + "Bot", x, y + h - 2f, w, 2f, C(30, 16, 50), _popRoot);
            AddHit(x, y, w, h, null, fill, C(48, 27, 80), C(48, 27, 80));
            return fill;
        }

        private void BuildListPop()
        {
            string[] options = _listOptions;
            int n = options.Length;
            const float rh = 34f, head = 30f;
            int perCol = Mathf.Min(n, 12);
            int cols = Mathf.CeilToInt(n / (float)perCol);
            float colW = Mathf.Max(_listAnchor.width, 220f);
            float w = cols * colW + 10f, h = head + perCol * rh + 8f;
            float x = Mathf.Clamp(_listAnchor.x, 10f, W - w - 10f);
            float y = _listAnchor.yMax + 6f;
            if (y + h > H - 10f) y = Mathf.Max(10f, _listAnchor.y - h - 6f);
            if (y + h > H - 10f) y = Mathf.Max(10f, H - h - 10f);
            PopBox("List", x, y, w, h);
            Lbl(_popRoot, "ListT", Esc(_listTitle), 10.5f, MutedCol, x + 12f, y + 5f, w - 24f, 20f, TextAlignmentOptions.MidlineLeft, true);
            for (int i = 0; i < n; i++)
            {
                int col = i / perCol, row = i % perCol;
                float ox = x + 5f + col * colW, oy = y + head + row * rh;
                bool sel = i == _listSel;
                Color bg = sel ? C(70, 44, 116) : C(40, 22, 68);
                Image img = Box("LI" + i, ox, oy, colW, rh - 4f, bg, _popRoot);
                Lbl(_popRoot, "LIT" + i, Esc(options[i]), 11.5f, sel ? Mint : TextCol, ox + 10f, oy, colW - 36f, rh - 4f, TextAlignmentOptions.MidlineLeft, sel);
                if (sel) Box("LIC" + i, ox + colW - 18f, oy + 10f, 8f, 8f, Mint, _popRoot);
                int index = i;
                Action<int> pick = _listPick;
                AddHit(ox, oy, colW, rh - 4f, () => { ClosePop(); pick?.Invoke(index); }, img, bg, sel ? bg : RowHi);
            }
        }

        private void BuildColorPop()
        {
            const float w = 400f, h = 352f;
            float x = (W - w) * 0.5f, y = (H - h) * 0.5f;
            PopBox("Col", x, y, w, h);
            Lbl(_popRoot, "ColT", Esc(_colTitle), 13f, TextCol, x + 16f, y + 10f, w - 32f, 22f, TextAlignmentOptions.MidlineLeft, true);

            float sx = x + 16f, sy = y + 42f, ss = 216f;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColSV", _popRoot, sx, sy, ss, ss), XerxArt.SvSquare(_colH), Color.white, Image.Type.Simple).raycastTarget = false;
            float kx = sx + _colS * ss, ky = sy + (1f - _colV) * ss;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColK", _popRoot, kx - 8f, ky - 8f, 16f, 16f), NonsenseSprites.CircleRing(2f), Color.white, Image.Type.Simple).raycastTarget = false;
            _hits.Add(new Hit { X = sx, Y = sy, Bw = ss, Bh = ss, InPop = true, Drag = (fx, fy) => { _colS = fx; _colV = 1f - fy; ApplyColor(); } });

            float hx = sx + ss + 14f, hw = 24f;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColH", _popRoot, hx, sy, hw, ss), XerxArt.HueBar(), Color.white, Image.Type.Simple).raycastTarget = false;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColHK", _popRoot, hx - 3f, sy + _colH * ss - 3f, hw + 6f, 6f), NonsenseSprites.White(), Color.white, Image.Type.Simple).raycastTarget = false;
            _hits.Add(new Hit { X = hx - 6f, Y = sy, Bw = hw + 12f, Bh = ss, InPop = true, Drag = (fx, fy) => { _colH = Mathf.Clamp(fy, 0f, 0.999f); ApplyColor(); } });

            Color now = Color.HSVToRGB(_colH, _colS, _colV);
            float px = hx + hw + 16f, pw = x + w - 16f - px;
            Box("ColP", px, sy, pw, 62f, now, _popRoot);
            Lbl(_popRoot, "ColHex", "#" + ColorUtility.ToHtmlStringRGB(now), 12f, TextCol, px, sy + 66f, pw, 22f, TextAlignmentOptions.Center, true);
            for (int i = 0; i < Presets.Length; i++)
            {
                float bx = px + (i % 2) * (pw * 0.5f + 2f), by = sy + 94f + (i / 2) * 23f;
                Color c = Presets[i];
                Image sw = Box("ColPr" + i, bx, by, pw * 0.5f - 2f, 19f, c, _popRoot);
                AddHit(bx, by, pw * 0.5f - 2f, 19f, () => { Color.RGBToHSV(c, out _colH, out _colS, out _colV); ApplyColor(); }, sw, c, Color.Lerp(c, Color.white, 0.25f));
            }

            float dy = y + h - 46f;
            Image done = Bevel("ColD", x + w - 128f, dy, 112f, 32f, C(46, 132, 108));
            Lbl(_popRoot, "ColDT", "Done", 12.5f, Color.white, x + w - 128f, dy, 112f, 32f, TextAlignmentOptions.Center, true);
            AddHit(x + w - 130f, dy - 2f, 116f, 36f, ClosePop, done, C(46, 132, 108), C(62, 166, 136));
            Lbl(_popRoot, "ColNote", "Drag in the square and the rainbow bar", 10.5f, SubCol, x + 16f, dy, w - 160f, 32f, TextAlignmentOptions.MidlineLeft);
        }

        private void BuildKeysPop()
        {
            TextEdit edit = _edit;
            if (edit == null) { _pop = Pop.None; return; }
            const float w = 600f, h = 388f;
            float x = (W - w) * 0.5f, y = (H - h) * 0.5f;
            PopBox("Keys", x, y, w, h);
            Lbl(_popRoot, "KeysT", Esc(edit.Title), 11.5f, SubCol, x + 16f, y + 8f, w - 32f, 20f, TextAlignmentOptions.MidlineLeft, true);
            Bevel("KeysFB", x + 16f, y + 32f, w - 32f, 42f, C(38, 22, 62), _popRoot);
            Lbl(_popRoot, "KeysFT", edit.Shown("5FF0BE"), 16f, edit.Empty ? MutedCol : TextCol, x + 28f, y + 32f, w - 56f, 42f, TextAlignmentOptions.MidlineLeft, false);

            const float gap = 6f, kh = 44f;
            float kx0 = x + 16f, kw0 = w - 32f, ky = y + 86f;
            string[] rows = TextEdit.Rows;
            int most = 1;
            foreach (string r in rows) most = Mathf.Max(most, r.Length);
            float kw = (kw0 - gap * (most - 1)) / most;
            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                float rowW = row.Length * kw + (row.Length - 1) * gap;
                float kx = kx0 + (kw0 - rowW) * 0.5f;
                for (int k = 0; k < row.Length; k++)
                {
                    PopKey("K" + r + "_" + k, kx, ky, kw, kh, edit.Label(row[k]), row[k].ToString(), false);
                    kx += kw + gap;
                }
                ky += kh + gap;
            }
            float q = (kw0 - gap * 5f) / 6f;
            PopKey("KSh", kx0, ky, q, kh, "Shift", "SHIFT", edit.Shift);
            PopKey("KSp", kx0 + q + gap, ky, q * 2f + gap, kh, "Space", "SPACE", false);
            PopKey("KDel", kx0 + 3f * (q + gap), ky, q, kh, "Del", "DEL", false);
            PopKey("KClr", kx0 + 4f * (q + gap), ky, q, kh, "Clear", "CLEAR", false);
            float dx = kx0 + 5f * (q + gap);
            Image done = Bevel("KDone", dx, ky, q, kh, C(46, 132, 108), _popRoot);
            Lbl(_popRoot, "KDoneT", "Done", 12.5f, Color.white, dx, ky, q, kh, TextAlignmentOptions.Center, true);
            AddHit(dx - 2f, ky - 2f, q + 4f, kh + 4f, () => FinishKeys(true), done, C(46, 132, 108), C(62, 166, 136));
        }

        private void PopKey(string name, float x, float y, float w, float h, string label, string key, bool on)
        {
            Image img = on ? Bevel(name, x, y, w, h, C(84, 52, 136), _popRoot) : Bevel(name, x, y, w, h, C(60, 35, 100), _popRoot);
            Lbl(_popRoot, name + "T", label, label.Length > 1 ? 11f : 15f, on ? Mint : TextCol, x, y, w, h, TextAlignmentOptions.Center, true);
            AddHit(x - 2f, y - 2f, w + 4f, h + 4f, () => { if (_edit != null) { _edit.Press(key); _dirty = true; } }, img, C(60, 35, 100), on ? C(84, 52, 136) : C(80, 50, 126));
        }
    }
}
