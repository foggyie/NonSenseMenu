using System;
using System.Globalization;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class XerxMenu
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

        private void BuildPop(Pal p)
        {
            if (_pop == Pop.None) return;
            _buildingPop = true;
            try
            {
                Image back = NonsenseUI.Image(NonsenseUI.TopLeft("Backdrop", _popRoot, 0f, 0f, W, H), NonsenseSprites.White(), new Color(0f, 0f, 0f, 0.32f), Image.Type.Simple);
                AddHit(0f, 0f, W, H, () => { if (_pop == Pop.Keys) FinishKeys(false); else ClosePop(); }, back, back.color, back.color);
                switch (_pop)
                {
                    case Pop.List: BuildList(p); break;
                    case Pop.Color: BuildColor(p); break;
                    case Pop.Keys: BuildKeys(p); break;
                }
            }
            finally { _buildingPop = false; }
        }

        private void PopBox(Pal p, string name, float x, float y, float w, float h)
        {
            NonsenseUI.Image(NonsenseUI.TopLeft(name + "Sh", _popRoot, x, y + 4f, w, h), NonsenseSprites.Rounded(14), new Color(0f, 0f, 0f, 0.35f));
            Image rim = NonsenseUI.Image(NonsenseUI.TopLeft(name + "E", _popRoot, x - 1f, y - 1f, w + 2f, h + 2f), NonsenseSprites.Outline(14, 1), new Color(1f, 1f, 1f, 0.12f));
            rim.raycastTarget = false;
            Image fill = NonsenseUI.Image(NonsenseUI.TopLeft(name, _popRoot, x, y, w, h), NonsenseSprites.Rounded(13), p.Bg);
            AddHit(x, y, w, h, null, fill, p.Bg, p.Bg);
        }

        private void BuildList(Pal p)
        {
            string[] options = _listOptions;
            int n = options.Length;
            const float rowH = 36f, head = 32f;
            int perCol = Mathf.Min(n, 12);
            int cols = Mathf.CeilToInt(n / (float)perCol);
            float colW = Mathf.Max(_listAnchor.width, 220f);
            float w = cols * colW + 12f, h = head + perCol * rowH + 10f;
            float x = Mathf.Clamp(_listAnchor.x, 10f, W - w - 10f);
            float y = _listAnchor.yMax + 6f;
            if (y + h > H - 10f) y = Mathf.Max(10f, _listAnchor.y - h - 6f);
            if (y + h > H - 10f) y = Mathf.Max(10f, H - h - 10f);
            PopBox(p, "List", x, y, w, h);
            Lbl(_popRoot, "ListT", Esc(_listTitle), 11f, p.Faint, x + 14f, y + 8f, w - 28f, 20f, TextAlignmentOptions.MidlineLeft, true);
            Color acc = Accent;
            for (int i = 0; i < n; i++)
            {
                int col = i / perCol, row = i % perCol;
                float ox = x + 6f + col * colW, oy = y + head + row * rowH;
                bool sel = i == _listSel;
                Color bg = sel ? new Color(acc.r, acc.g, acc.b, 0.16f) : new Color(1f, 1f, 1f, 0f);
                Image img = NonsenseUI.Image(NonsenseUI.TopLeft("LI" + i, _popRoot, ox, oy, colW, rowH - 4f), NonsenseSprites.Rounded(8), bg);
                Lbl(_popRoot, "LIT" + i, Esc(options[i]), 13f, sel ? acc : p.Text, ox + 12f, oy, colW - 44f, rowH - 4f, TextAlignmentOptions.MidlineLeft, sel);
                if (sel) Icon(_popRoot, "LIC" + i, XerxArt.Check(), ox + colW - 30f, oy + 9f, 16f, acc);
                int index = i;
                Action<int> pick = _listPick;
                AddHit(ox, oy, colW, rowH - 4f, () => { ClosePop(); pick?.Invoke(index); }, img, bg, sel ? bg : p.Hover);
            }
        }

        private void BuildColor(Pal p)
        {
            const float w = 400f, h = 356f;
            float x = (W - w) * 0.5f, y = (H - h) * 0.5f;
            PopBox(p, "Col", x, y, w, h);
            Lbl(_popRoot, "ColT", Esc(_colTitle), 14f, p.Text, x + 16f, y + 12f, w - 32f, 22f, TextAlignmentOptions.MidlineLeft, true);

            float sx = x + 16f, sy = y + 44f, ss = 220f;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColSV", _popRoot, sx, sy, ss, ss), XerxArt.SvSquare(_colH), Color.white, Image.Type.Simple);
            float kx = sx + _colS * ss, ky = sy + (1f - _colV) * ss;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColK", _popRoot, kx - 9f, ky - 9f, 18f, 18f), NonsenseSprites.CircleRing(2f), Color.white, Image.Type.Simple);
            _hits.Add(new Hit { X = sx, Y = sy, Bw = ss, Bh = ss, InPop = true, Drag = (fx, fy) => { _colS = fx; _colV = 1f - fy; ApplyColor(); } });

            float hx = sx + ss + 14f, hw = 24f;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColH", _popRoot, hx, sy, hw, ss), XerxArt.HueBar(), Color.white, Image.Type.Simple);
            NonsenseUI.Image(NonsenseUI.TopLeft("ColHK", _popRoot, hx - 3f, sy + _colH * ss - 3f, hw + 6f, 6f), NonsenseSprites.Rounded(3), Color.white);
            _hits.Add(new Hit { X = hx - 6f, Y = sy, Bw = hw + 12f, Bh = ss, InPop = true, Drag = (fx, fy) => { _colH = Mathf.Clamp(fy, 0f, 0.999f); ApplyColor(); } });

            Color now = Color.HSVToRGB(_colH, _colS, _colV);
            float px = hx + hw + 16f, pw = x + w - 16f - px;
            NonsenseUI.Image(NonsenseUI.TopLeft("ColP", _popRoot, px, sy, pw, 64f), NonsenseSprites.Rounded(10), now);
            Lbl(_popRoot, "ColHex", "#" + ColorUtility.ToHtmlStringRGB(now), 13f, p.Text, px, sy + 70f, pw, 22f, TextAlignmentOptions.Center, true);
            for (int i = 0; i < Presets.Length; i++)
            {
                float bx = px + (i % 2) * (pw * 0.5f + 2f), by = sy + 100f + (i / 2) * 24f;
                Color c = Presets[i];
                Image sw = NonsenseUI.Image(NonsenseUI.TopLeft("ColPr" + i, _popRoot, bx, by, pw * 0.5f - 2f, 20f), NonsenseSprites.Rounded(5), c);
                AddHit(bx, by, pw * 0.5f - 2f, 20f, () => { Color.RGBToHSV(c, out _colH, out _colS, out _colV); ApplyColor(); }, sw, c, Color.Lerp(c, Color.white, 0.25f));
            }

            float dy = y + h - 50f;
            Image done = NonsenseUI.Image(NonsenseUI.TopLeft("ColD", _popRoot, x + w - 132f, dy, 116f, 34f), NonsenseSprites.Rounded(10), Accent);
            Color dark = new Color(0.08f, 0.08f, 0.08f);
            Lbl(_popRoot, "ColDT", "Done", 13f, dark, x + w - 132f, dy, 116f, 34f, TextAlignmentOptions.Center, true);
            AddHit(x + w - 132f, dy, 116f, 34f, ClosePop, done, done.color, Color.Lerp(done.color, Color.white, 0.15f));
            Lbl(_popRoot, "ColNote", "Drag in the square and the rainbow bar", 11f, p.Soft, x + 16f, dy, w - 166f, 34f, TextAlignmentOptions.MidlineLeft);
        }

        private void BuildKeys(Pal p)
        {
            TextEdit edit = _edit;
            if (edit == null) { _pop = Pop.None; return; }
            const float w = 600f, h = 392f;
            float x = (W - w) * 0.5f, y = (H - h) * 0.5f;
            PopBox(p, "Keys", x, y, w, h);
            Lbl(_popRoot, "KeysT", Esc(edit.Title), 12f, p.Soft, x + 18f, y + 10f, w - 36f, 20f, TextAlignmentOptions.MidlineLeft, true);
            Field(_popRoot, "KeysF", x + 16f, y + 34f, w - 32f, 44f, p);
            Lbl(_popRoot, "KeysFT", edit.Shown(AccentHexNow), 18f, edit.Empty ? p.Faint : p.Text, x + 30f, y + 34f, w - 60f, 44f, TextAlignmentOptions.MidlineLeft);

            const float gap = 6f, kh = 44f;
            float kx0 = x + 16f, kw0 = w - 32f, ky = y + 88f;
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
                    PopKey(p, "K" + r + "_" + k, kx, ky, kw, kh, edit.Label(row[k]), row[k].ToString(), false);
                    kx += kw + gap;
                }
                ky += kh + gap;
            }
            float q = (kw0 - gap * 5f) / 6f;
            PopKey(p, "KSh", kx0, ky, q, kh, "Shift", "SHIFT", edit.Shift);
            PopKey(p, "KSp", kx0 + q + gap, ky, q * 2f + gap, kh, "Space", "SPACE", false);
            PopKey(p, "KDel", kx0 + 3f * (q + gap), ky, q, kh, "Delete", "DEL", false);
            PopKey(p, "KClr", kx0 + 4f * (q + gap), ky, q, kh, "Clear", "CLEAR", false);
            Color acc = Accent;
            float dx = kx0 + 5f * (q + gap);
            Image done = NonsenseUI.Image(NonsenseUI.TopLeft("KDone", _popRoot, dx, ky, q, kh), NonsenseSprites.Rounded(9), acc);
            Lbl(_popRoot, "KDoneT", "Done", 14f, new Color(0.08f, 0.08f, 0.08f), dx, ky, q, kh, TextAlignmentOptions.Center, true);
            AddHit(dx, ky, q, kh, () => FinishKeys(true), done, acc, Color.Lerp(acc, Color.white, 0.15f));
        }

        private void PopKey(Pal p, string name, float x, float y, float w, float h, string label, string key, bool on)
        {
            Color acc = Accent;
            Image img = on ? NonsenseUI.Image(NonsenseUI.TopLeft(name, _popRoot, x, y, w, h), NonsenseSprites.Rounded(9), acc) : Field(_popRoot, name, x, y, w, h, p);
            Lbl(_popRoot, name + "T", label, label.Length > 1 ? 12f : 16f, on ? new Color(0.08f, 0.08f, 0.08f) : p.Text, x, y, w, h, TextAlignmentOptions.Center);
            AddHit(x, y, w, h, () => { if (_edit != null) { _edit.Press(key); _dirty = true; } }, img, img.color, on ? img.color : p.Hover);
        }
    }
}
