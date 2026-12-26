using System;
using System.Collections.Generic;
using NonsenseMenu.UI;
using NonsenseMenu.Mods.Core;

namespace NonsenseMenu.Menu
{
    /// <summary>
    /// Simple tabs (Settings → Appearance → Simple tabs, on by default): every
    /// menu style shows the same ten main tabs — Movement, Visual, World,
    /// Player, Room, Fun, Tools, Guns, Enabled, Settings — and the old pages
    /// become sub-tabs inside them (Mothership and Experimental live under Tools).
    /// The old pages stay in the list (hidden) so links to them keep working.
    ///
    /// Every main tab also has a fixed, ordered list of sub-tabs. Sections from
    /// the old pages (including the mod-layout groups) are mapped onto those
    /// canonical sub-tabs instead of leaking section names into the bar, so all
    /// menu styles show the same organized sub-tabs in the same order.
    /// </summary>
    internal static class SimpleTabs
    {
        internal sealed class Tab
        {
            public string Name;
            public string Subtitle;
            public NonsenseIcon Icon;
            /// <summary>Old page titles that become this tab's sub-tabs, in order.</summary>
            public string[] Pages;
            /// <summary>Mod categories shown on this tab (handheld and Wave menus).</summary>
            public string[] Categories;
            /// <summary>One page that stays itself (keeps its tag and live refresh), just renamed.</summary>
            public bool Keep;
            /// <summary>Canonical sub-tab names in display order.</summary>
            public string[] SubTabs;
        }

        internal static readonly Tab[] Tabs =
        {
            new Tab
            {
                Name = "Movement", Subtitle = "Movement and flight", Icon = NonsenseIcon.Sliders,
                Pages = new[] { "Movement & Flight", "Movement", "Flight" },
                Categories = new[] { "Movement", "Flight" },
                SubTabs = new[] { "Flight", "Jumping", "Gravity", "Speed", "Hands & Climbing", "Body", "Hoverboard", "PC Controls" }
            },
            new Tab
            {
                Name = "Visual", Subtitle = "ESP, camera, filters and overlays", Icon = NonsenseIcon.Eye,
                Pages = new[] { "Visual", "Overlays" },
                Categories = new[] { "Visual", "Overlays" },
                SubTabs = new[]
                {
                    "ESP", "ESP Preview", "Player Tags", "Camera", "Screen Filters", "Effects", "Map Look", "Interface",
                    "HUD: Players", "HUD: Motion", "HUD: Room & Time", "HUD: Performance", "HUD: Screen & Input"
                }
            },
            new Tab
            {
                Name = "World", Subtitle = "Time, fog, shaders, weather and lightning", Icon = NonsenseIcon.Palette,
                Pages = new[] { "World" },
                Categories = new[] { "World" },
                Keep = true,
                SubTabs = new[] { "Theme Presets", "Lighting", "Atmosphere", "Shaders", "Sky & Weather" }
            },
            new Tab
            {
                Name = "Player", Subtitle = "You, your game and your cosmetics", Icon = NonsenseIcon.Gamepad,
                Pages = new[] { "Player", "Game", "Cosmetics", "Shop", "New Cosmetics" },
                Categories = new[] { "Player", "Game" },
                SubTabs = new[]
                {
                    "You", "Teleport", "Tag", "Rig", "Room Tools", "Voice", "Safety",
                    "Size", "Gadgets", "Built-in", "Shared Blocks", "Room Master",
                    "Cosmetics", "Shop", "New Cosmetics"
                }
            },
            new Tab
            {
                Name = "Room", Subtitle = "The room and its players", Icon = NonsenseIcon.Person,
                Pages = new[] { "Player List" },
                Categories = new string[0],
                Keep = true,
                SubTabs = new[] { "Your Identity", "Players", "Room Scanner", "Live Room List", "Tools" }
            },
            new Tab
            {
                Name = "Fun", Subtitle = "Toys, games and props", Icon = NonsenseIcon.Sparkle,
                Pages = new[] { "Fun", "Snake", "PropForge" },
                Categories = new[] { "Fun", "Snake" },
                SubTabs = new[]
                {
                    "Toys", "Trails", "Particles", "Around You", "Body", "Games", "Projectiles",
                    "Media & Mirror", "Sounds", "Snake", "PropForge"
                }
            },
            new Tab
            {
                Name = "Tools", Subtitle = "Tools, performance, debug, account and experiments", Icon = NonsenseIcon.Wrench,
                Pages = new[] { "Tools", "Performance", "Utilities", "Profiler", "Debug Console", "Mothership", "Experimental" },
                Categories = new[] { "Tools", "Desktop", "Performance", "Experimental" },
                SubTabs = new[]
                {
                    "Build", "Inspect", "Copy", "Debug", "PC & Capture", "Desktop",
                    "Performance", "Mothership", "Experimental"
                }
            },
            new Tab
            {
                Name = "Guns", Subtitle = "Every gun mod and GunLib's look and aim", Icon = NonsenseIcon.Cursor,
                Pages = new[] { "Guns", "GunLib" },
                Categories = new[] { "Guns" },
                SubTabs = new[] { "All Guns", "Gun Look & Aim" }
            },
            new Tab
            {
                Name = "Enabled", Subtitle = "Every mod that is on right now", Icon = NonsenseIcon.Check,
                Pages = new[] { EnabledModsPage.Title },
                Categories = new string[0],
                Keep = true,
                SubTabs = new[] { "Summary", "Mods", "Built-in" }
            },
            new Tab
            {
                Name = "Settings", Subtitle = "Menu settings, themes and more", Icon = NonsenseIcon.Gear,
                Pages = new[] { "Settings", "Home", "Themes", "Notifications", "About", "Controls" },
                Categories = new string[0],
                SubTabs = new[]
                {
                    "Quick", "Menu", "Look", "HUD", "Advanced",
                    "Home", "Themes", "Notifications", "Controls", "About"
                }
            },
        };

        /// <summary>The main tab names in order, shared by every menu style.</summary>
        internal static string[] TabNames()
        {
            var names = new string[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++) names[i] = Tabs[i].Name;
            return names;
        }

        /// <summary>
        /// The sub-tab names of one main tab, in display order, the same on every
        /// menu style. These are the mod categories this tab holds that have at
        /// least one mod right now.
        /// </summary>
        internal static List<string> SubTabNames(int tabIndex)
        {
            var list = new List<string>();
            if (tabIndex < 0 || tabIndex >= Tabs.Length) return list;
            foreach (string category in Tabs[tabIndex].Categories)
            {
                if (!list.Contains(category) && ModRegistry.CountIn(category) > 0) list.Add(category);
            }
            // Any discovered category that maps here but was not listed above.
            foreach (string category in ModRegistry.Categories())
            {
                if (list.Contains(category) || TabOfCategory(category) != tabIndex) continue;
                if (ModRegistry.CountIn(category) > 0) list.Add(category);
            }
            return list;
        }

        /// <summary>The tab (by index) a mod category belongs to; leftovers go to Fun. -1 = never shown.</summary>
        internal static int TabOfCategory(string category)
        {
            if (string.Equals(category, "PhotonBots", StringComparison.OrdinalIgnoreCase)) return -1;
            for (int t = 0; t < Tabs.Length; t++)
            {
                foreach (string c in Tabs[t].Categories)
                {
                    if (string.Equals(c, category, StringComparison.OrdinalIgnoreCase)) return t;
                }
            }
            return FunTab;
        }

        /// <summary>Where leftovers go (the Fun tab).</summary>
        private static int FunTab
        {
            get
            {
                for (int t = 0; t < Tabs.Length; t++)
                    if (Tabs[t].Name == "Fun") return t;
                return 0;
            }
        }

        /// <summary>Rebuilds the sidebar as the main tabs. Pages that fit nowhere go under Fun.</summary>
        internal static void Apply(List<NonsensePage> pages)
        {
            var used = new HashSet<NonsensePage>();
            var merged = new List<NonsensePage>();
            for (int t = 0; t < Tabs.Length; t++)
            {
                var sources = new List<NonsensePage>();
                foreach (string title in Tabs[t].Pages)
                {
                    NonsensePage source = pages.Find(p => !used.Contains(p) && !p.HiddenFromSidebar &&
                                                         string.Equals(p.Title, title, StringComparison.OrdinalIgnoreCase));
                    if (source == null) continue;
                    sources.Add(source);
                    used.Add(source);
                }
                if (t == FunTab)
                {
                    // Leftovers (new mod categories, ...) land in Fun.
                    foreach (NonsensePage page in pages)
                    {
                        if (used.Contains(page) || page.HiddenFromSidebar || Claimed(page.Title)) continue;
                        sources.Add(page);
                        used.Add(page);
                    }
                }
                if (sources.Count == 1 && Tabs[t].Keep)
                {
                    // The live player list stays itself (it refreshes by its tag), just renamed.
                    sources[0].Title = Tabs[t].Name;
                    NormalizeKeep(Tabs[t], sources[0]);
                    used.Remove(sources[0]);
                    pages.Remove(sources[0]);
                    merged.Add(sources[0]);
                    continue;
                }
                merged.Add(Merge(Tabs[t], sources));
            }

            foreach (NonsensePage page in used) page.HiddenFromSidebar = true;
            pages.InsertRange(0, merged);
        }

        private static bool Claimed(string title)
        {
            foreach (Tab tab in Tabs)
            {
                foreach (string name in tab.Pages)
                {
                    if (string.Equals(name, title, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        /// <summary>One main tab: sections are grouped under this tab's canonical sub-tabs, in order.</summary>
        private static NonsensePage Merge(Tab tab, List<NonsensePage> sources)
        {
            var page = new NonsensePage(tab.Name, tab.Subtitle, tab.Icon) { Tag = "nonsense.tab." + tab.Name.ToLowerInvariant() };
            foreach (NonsensePage source in sources)
            {
                foreach (NonsenseSection section in source.Sections)
                {
                    var copy = new NonsenseSection(section.Title, section.Description);
                    copy.Rows.AddRange(section.Rows);
                    copy.Tab = CanonicalSubTab(tab, source.Title, section.Title, section.Tab);
                    page.Sections.Add(copy);
                }
            }
            OrderSections(tab, page);
            if (page.Sections.Count == 0) page.Section("Empty").Label("Nothing here", "No pages for this tab yet", "-");
            return page;
        }

        /// <summary>Normalizes a live/keep page (Room, World, Enabled) in place.</summary>
        private static void NormalizeKeep(Tab tab, NonsensePage page)
        {
            foreach (NonsenseSection section in page.Sections)
            {
                if (section == null) continue;
                section.Tab = CanonicalSubTab(tab, page.Title, section.Title, section.Tab);
            }
            OrderSections(tab, page);
        }

        /// <summary>Stable sort so sections sharing a sub-tab sit together in canonical sub-tab order.</summary>
        private static void OrderSections(Tab tab, NonsensePage page)
        {
            if (tab.SubTabs == null || tab.SubTabs.Length == 0) return;
            var ordered = new List<NonsenseSection>(page.Sections.Count);
            for (int i = 0; i < tab.SubTabs.Length; i++)
            {
                string name = tab.SubTabs[i];
                foreach (NonsenseSection section in page.Sections)
                {
                    if (section != null && string.Equals(section.Tab, name, StringComparison.Ordinal)) ordered.Add(section);
                }
            }
            foreach (NonsenseSection section in page.Sections)
            {
                if (section != null && !ordered.Contains(section)) ordered.Add(section);
            }
            page.Sections.Clear();
            page.Sections.AddRange(ordered);
        }

        /// <summary>
        /// Maps a section from an old page onto the canonical sub-tab of its main
        /// tab. Never returns an empty name.
        /// </summary>
        private static string CanonicalSubTab(Tab tab, string source, string title, string current)
        {
            string name = null;
            switch (tab.Name)
            {
                case "Movement":
                    switch (title)
                    {
                        case "Joystick fly":
                        case "Tuning":
                        case "Flight":
                            name = "Flight"; break;
                        case "Acrobatics":
                        case "Jumping":
                            name = "Jumping"; break;
                        case "Gravity": name = "Gravity"; break;
                        case "Speed": name = "Speed"; break;
                        case "Hands & Climbing": name = "Hands & Climbing"; break;
                        case "Noclip":
                        case "Body":
                            name = "Body"; break;
                        case "Hoverboard": name = "Hoverboard"; break;
                        case "PC Controls": name = "PC Controls"; break;
                    }
                    break;

                case "Visual":
                    if (string.Equals(source, "Overlays", StringComparison.OrdinalIgnoreCase))
                    {
                        switch (title)
                        {
                            case "Motion": name = "HUD: Motion"; break;
                            case "Players": name = "HUD: Players"; break;
                            case "Room & Time": name = "HUD: Room & Time"; break;
                            case "Performance": name = "HUD: Performance"; break;
                            case "Input":
                            case "Screen":
                            case "Wrist & Pop-ups":
                            case "Layout":
                                name = "HUD: Screen & Input"; break;
                        }
                    }
                    else
                    {
                        switch (title)
                        {
                            case "ESP":
                            case "Cosmetics":
                            case "ESP Panels":
                                name = "ESP"; break;
                            case "Player Tags": name = "Player Tags"; break;
                            case "ESP Preview": name = "ESP Preview"; break;
                            case "Camera": name = "Camera"; break;
                            case "Screen Filters": name = "Screen Filters"; break;
                            case "Effects": name = "Effects"; break;
                            case "Map Look": name = "Map Look"; break;
                            case "Interface": name = "Interface"; break;
                        }
                    }
                    break;

                case "World":
                    if (HasSubTab(tab, title)) name = title;
                    else if (HasSubTab(tab, current)) name = current;
                    break;

                case "Player":
                    if (string.Equals(source, "Player", StringComparison.OrdinalIgnoreCase))
                    {
                        switch (title)
                        {
                            case "You":
                            case "Teleport":
                            case "Tag":
                            case "Rig":
                            case "Voice":
                            case "Safety":
                                name = title; break;
                            case "Room": name = "Room Tools"; break;
                        }
                    }
                    else if (string.Equals(source, "Game", StringComparison.OrdinalIgnoreCase))
                    {
                        switch (title)
                        {
                            case "Size":
                            case "Gadgets":
                            case "Built-in":
                            case "Shared Blocks":
                                name = title; break;
                            case "Master": name = "Room Master"; break;
                        }
                    }
                    else if (string.Equals(source, "Cosmetics", StringComparison.OrdinalIgnoreCase)) name = "Cosmetics";
                    else if (string.Equals(source, "Shop", StringComparison.OrdinalIgnoreCase)) name = "Shop";
                    else if (string.Equals(source, "New Cosmetics", StringComparison.OrdinalIgnoreCase)) name = "New Cosmetics";
                    break;

                case "Room":
                    switch (title)
                    {
                        case "Your identity": name = "Your Identity"; break;
                        case "Player List": name = "Players"; break;
                        case "Room scanner": name = "Room Scanner"; break;
                        case "Live room list": name = "Live Room List"; break;
                        case "Tools": name = "Tools"; break;
                    }
                    break;

                case "Fun":
                    if (string.Equals(source, "Snake", StringComparison.OrdinalIgnoreCase)) name = "Snake";
                    else if (string.Equals(source, "PropForge", StringComparison.OrdinalIgnoreCase)) name = "PropForge";
                    else
                    {
                        switch (title)
                        {
                            case "Toys":
                            case "Lobby":
                            case "Construction":
                                name = "Toys"; break;
                            case "Trails":
                            case "Particles":
                            case "Around You":
                            case "Body":
                            case "Games":
                            case "Projectiles":
                            case "Media & Mirror":
                            case "Sounds":
                                name = title; break;
                        }
                    }
                    break;

                case "Tools":
                    if (string.Equals(source, "Performance", StringComparison.OrdinalIgnoreCase)) name = "Performance";
                    else if (string.Equals(source, "Utilities", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(source, "Profiler", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(source, "Debug Console", StringComparison.OrdinalIgnoreCase)) name = "Debug";
                    else if (string.Equals(source, "Mothership", StringComparison.OrdinalIgnoreCase)) name = "Mothership";
                    else if (string.Equals(source, "Experimental", StringComparison.OrdinalIgnoreCase)) name = "Experimental";
                    else
                    {
                        switch (title)
                        {
                            case "Build":
                            case "Inspect":
                            case "Copy":
                            case "Debug":
                            case "PC & Capture":
                            case "Desktop":
                                name = title; break;
                        }
                    }
                    break;

                case "Guns":
                    name = string.Equals(source, "GunLib", StringComparison.OrdinalIgnoreCase) ? "Gun Look & Aim" : "All Guns";
                    break;

                case "Enabled":
                    if (string.Equals(title, "Built-in", StringComparison.OrdinalIgnoreCase)) name = "Built-in";
                    else if (string.Equals(title, "Summary", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(title, "Nothing on", StringComparison.OrdinalIgnoreCase)) name = "Summary";
                    else name = "Mods";
                    break;

                case "Settings":
                    if (string.Equals(source, "Settings", StringComparison.OrdinalIgnoreCase))
                        name = HasSubTab(tab, current) ? current : "Advanced";
                    else if (HasSubTab(tab, source)) name = source;
                    break;
            }

            if (HasSubTab(tab, name)) return name;
            if (HasSubTab(tab, current)) return current;
            if (HasSubTab(tab, title)) return title;
            if (HasSubTab(tab, source)) return source;
            if (!string.IsNullOrEmpty(current)) return current;
            if (!string.IsNullOrEmpty(title)) return title;
            return string.IsNullOrEmpty(source) ? "More" : source;
        }

        private static bool HasSubTab(Tab tab, string name)
        {
            if (string.IsNullOrEmpty(name) || tab.SubTabs == null) return false;
            for (int i = 0; i < tab.SubTabs.Length; i++)
            {
                if (string.Equals(tab.SubTabs[i], name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
