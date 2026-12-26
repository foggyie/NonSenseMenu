using System;
using System.Collections.Generic;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class XerxMenu
    {
        // Shared 10-tab view (same tabs, mods and settings as every other style).
        private int _tab;
        private string _subGroup;

        // Extra shared pages opened from a row (module settings, linked pages).
        private NonsensePage _auxPage;
        private View _auxBack = View.Tab;
        private View _searchBack = View.Tab;

        /// <summary>Opens a mod's own settings page inside Xerx (from a row's Open button).</summary>
        internal void ShowModSettings(Mod mod)
        {
            OpenMod(mod);
        }

        private void OpenTab(int tab)
        {
            _tab = Mathf.Clamp(tab, 0, SimpleTabs.Tabs.Length - 1);
            _subGroup = null;
            _scroll = 0f;
            Go(View.Tab);
        }

        private void OpenGroup(string group)
        {
            _subGroup = string.Equals(_subGroup, group, StringComparison.Ordinal) ? null : group;
            _scroll = 0f;
            _dirty = true;
        }

        private NonsensePage TabPageNow()
        {
            List<NonsensePage> pages = Pages();
            return PageLines.TabPage(pages, _tab);
        }

        /// <summary>Opens a module's shared settings page inside Xerx (from a row's gear).</summary>
        internal void ShowModuleSettings(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            NonsensePage page = null;
            try { page = ModuleSettings.Build(key, _menu, _config); }
            catch (Exception e) { Plugin.Log?.LogWarning("Xerx module settings: " + e.Message); }
            if (page == null) return;
            ShowPage(page);
        }

        /// <summary>Opens any shared page inside Xerx (linked pages, search results, ...).</summary>
        internal void ShowPage(NonsensePage page)
        {
            if (page == null) return;
            if (_view != View.Page) _auxBack = _view;
            _auxPage = page;
            _subGroup = null;
            _scroll = 0f;
            Go(View.Page);
        }

        /// <summary>Opens a page by its tag or title, preferring one of the main tabs.</summary>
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

        private void DrawTab(Pal p)
        {
            DrawSharedPage(p, TabPageNow(), false, null);
        }

        private void DrawAux(Pal p)
        {
            DrawSharedPage(p, _auxPage, true, () => Go(_auxBack));
        }

        private void DrawSharedPage(Pal p, NonsensePage page, bool back, Action backClick)
        {
            string n = back ? "Aux" : "Tab";
            if (page == null)
            {
                AtC(n + "None", 346f, 180f, "Nothing here yet", 14f, p.Soft);
                Use(220f);
                return;
            }

            float titleX = back ? 122f : 84f;
            if (back) BackBtn(backClick);
            At(n + "Title", titleX, 88f, Esc(PageLines.Clean(page.Title)), 21f, p.Text, true);
            string sub = PageLines.Clean(page.Subtitle);
            if (!string.IsNullOrEmpty(sub)) At(n + "Sub", titleX, 108f, Esc(sub), 11.5f, p.Soft);
            float top = 124f;

            List<string> groups = PageLines.Groups(page);
            if (groups.Count > 0)
            {
                if (string.IsNullOrEmpty(_subGroup) || !groups.Contains(_subGroup)) _subGroup = groups[0];
                float x = 84f, y = 120f;
                int rows = 1;
                for (int i = 0; i < groups.Count; i++)
                {
                    string gname = groups[i];
                    string shown = PageLines.Clean(gname);
                    float w = Mathf.Clamp(Measure(shown, 11.5f) + 24f, 58f, 140f);
                    if (x + w > 608f && x > 84f)
                    {
                        x = 84f;
                        y += 32f;
                        rows++;
                    }
                    bool on = string.Equals(gname, _subGroup, StringComparison.Ordinal);
                    Image pill = Box("Sub" + i, x, y, w, 26f, on ? Al(Accent, 0.20f) : new Color(1f, 1f, 1f, 0.045f), 13);
                    AtC("SubT" + i, x + w * 0.5f, y + 13f, Esc(shown), 11.5f, on ? p.Text : p.Soft, on);
                    string cap = gname;
                    HitS(x, y, w, 26f, () => OpenGroup(cap), pill, pill.color, new Color(1f, 1f, 1f, 0.08f));
                    x += w + 6f;
                }
                top = 154f + (rows - 1) * 32f;
            }
            else _subGroup = null;

            List<PageLine> lines = Lines(page, _subGroup);
            float end = DrawLineList(p, lines, n + "L", top);
            Use(end + 16f);
        }
    }
}
