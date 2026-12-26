using System.Collections.Generic;
using GorillaNetworking;
using Photon.Pun;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.Mods.Player;

namespace NonsenseMenu.Mods.Overlays
{
    /// <summary>
    /// FPS checker for the other players in the room: each player's reported
    /// VRRig frame rate, live movement speed and Gorilla colour code in one
    /// compact panel. Read-only and client-side only.
    /// </summary>
    [PluginToggleable]
    [ModCategory("Overlays")]
    public sealed class PlayerFpsChecker : OverlayMod
    {
        private static readonly string[] SortNames =
        {
            "Room order", "Lowest FPS first", "Fastest first", "Name"
        };

        private sealed class Row
        {
            public string Name;
            public int Fps;
            public float Speed;
            public UnityEngine.Color Color;
            public bool HasRig;
            public int Actor;
        }

        private bool _showFps = true;
        private bool _showSpeed = true;
        private bool _showColor = true;
        private bool _showHex;
        private int _sort;
        private int _maxRows = 8;

        private readonly List<Row> _rows = new List<Row>(12);

        public PlayerFpsChecker()
        {
            Name = "FPS Checker";
            DefaultAnchor = HudAnchor.MidRight;
            DefaultSlot = 3;
            Design = HudDesign.TerminalWindow;
            BadgeTitle = "FPS CHECK";
            AccentColor = new UnityEngine.Color(0.36f, 0.92f, 0.68f, 1f);
            CardWidth = 370f;
            CardHeight = 220f;
            FontSize = 17f;
            SortingOrder = 236;
            AutoSize = true;
            RefreshInterval = 0.2f;

            AddSetting(ModSetting.Toggle("fps", "Frame rate",
                "Show each player's FPS reported by their VRRig (green / yellow / red)",
                () => _showFps, value => _showFps = value));
            AddSetting(ModSetting.Toggle("speed", "Speed",
                "Show live movement speed in m/s, measured from their rig position",
                () => _showSpeed, value => _showSpeed = value));
            AddSetting(ModSetting.Toggle("colorcode", "Color code",
                "Show their 0-9 Gorilla colour code, tinted with their actual colour",
                () => _showColor, value => _showColor = value));
            AddSetting(ModSetting.Toggle("hex", "Hex colour",
                "Also show the #RRGGBB hex colour next to the code",
                () => _showHex, value => _showHex = value));
            AddSetting(ModSetting.Dropdown("sort", "Sort players",
                "Room order, or highlight the worst frame rate / fastest movement",
                SortNames,
                () => _sort, value => _sort = value));
            AddSetting(ModSetting.Stepper("rows", "Max players",
                "How many player lines to show",
                1, 12,
                () => _maxRows, value => _maxRows = value,
                value => value.ToString()));
        }

        public override void Update()
        {
            RemoteSpeedTracker.Tick();
        }

        protected override string Build()
        {
            NetworkSystem system = NetworkSystem.Instance;
            if (system == null || !system.InRoom)
                return "<color=#647082>offline / solo</color>";

            _rows.Clear();
            List<NetPlayer> players = PlayerActions.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                NetPlayer player = players[i];
                if (player == null) continue;
                VRRig rig = PlayerActions.FindRigObject(player);
                var row = new Row
                {
                    Name = PlayerActions.SafeName(player),
                    Actor = player.ActorNumber,
                    HasRig = rig != null,
                    Fps = rig != null ? PlayerActions.GetRigFps(rig) : -1,
                    Speed = rig != null ? RemoteSpeedTracker.GetSpeed(rig) : -1f,
                    Color = rig != null ? PlayerActions.GetRigColor(rig) : UnityEngine.Color.gray
                };
                _rows.Add(row);
            }

            int total = _rows.Count;
            if (total == 0) return "<color=#647082>no other players in room</color>";
            SortRows();

            var sb = new System.Text.StringBuilder(512);
            int sumFps = 0, fpsCount = 0;
            for (int i = 0; i < total; i++)
            {
                if (_rows[i].Fps >= 0)
                {
                    sumFps += _rows[i].Fps;
                    fpsCount++;
                }
            }
            sb.Append("<color=#8E9BAE>").Append(total).Append(total == 1 ? " player" : " players").Append("</color>");
            if (fpsCount > 0)
            {
                sb.Append("   <color=#8E9BAE>avg</color> <color=#")
                  .Append(UnityEngine.ColorUtility.ToHtmlStringRGB(FpsColor(sumFps / fpsCount)))
                  .Append(">").Append(sumFps / fpsCount).Append(" FPS</color>");
            }

            int shown = UnityEngine.Mathf.Min(total, _maxRows);
            for (int i = 0; i < shown; i++)
                sb.Append('\n').Append(FormatRow(_rows[i]));
            if (total > shown)
                sb.Append("\n<color=#647082>+").Append(total - shown).Append(" more</color>");
            return sb.ToString();
        }

        private void SortRows()
        {
            if (_sort == 1)
            {
                _rows.Sort((a, b) => FpsRank(a.Fps).CompareTo(FpsRank(b.Fps)));
            }
            else if (_sort == 2)
            {
                _rows.Sort((a, b) => b.Speed.CompareTo(a.Speed));
            }
            else if (_sort == 3)
            {
                _rows.Sort((a, b) => string.Compare(a.Name, b.Name, System.StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                _rows.Sort((a, b) => a.Actor.CompareTo(b.Actor));
            }
        }

        private string FormatRow(Row row)
        {
            var sb = new System.Text.StringBuilder(128);
            sb.Append(Truncate(row.Name, 12));

            if (_showFps)
            {
                sb.Append("  ");
                if (row.Fps >= 0)
                {
                    sb.Append("<color=#").Append(UnityEngine.ColorUtility.ToHtmlStringRGB(FpsColor(row.Fps)))
                      .Append("><b>").Append(row.Fps).Append(" FPS</b></color>");
                }
                else
                {
                    sb.Append("<color=#8E9BAE>-- FPS</color>");
                }
            }

            if (_showSpeed)
            {
                sb.Append("  ");
                if (row.Speed >= 0f)
                {
                    var speedColor = row.Speed >= 12f
                        ? new UnityEngine.Color(1f, 0.55f, 0.3f)
                        : new UnityEngine.Color(0.62f, 0.82f, 1f);
                    sb.Append("<color=#").Append(UnityEngine.ColorUtility.ToHtmlStringRGB(speedColor))
                      .Append(">").Append(row.Speed.ToString("0.0")).Append(" m/s</color>");
                }
                else
                {
                    sb.Append("<color=#8E9BAE>-- m/s</color>");
                }
            }

            if (_showColor && row.HasRig)
            {
                UnityEngine.Color color = row.Color;
                color.a = 1f;
                sb.Append("  <color=#").Append(UnityEngine.ColorUtility.ToHtmlStringRGB(color))
                  .Append("><b>").Append(PlayerActions.ColorCode9(color)).Append("</b></color>");
                if (_showHex)
                {
                    sb.Append(" <color=#8E9BAE>#")
                      .Append(UnityEngine.ColorUtility.ToHtmlStringRGB(color)).Append("</color>");
                }
            }
            return sb.ToString();
        }

        private static int FpsRank(int fps)
        {
            return fps >= 0 ? fps : 10000;
        }

        internal static UnityEngine.Color FpsColor(int fps)
        {
            if (fps < 0) return new UnityEngine.Color(0.72f, 0.76f, 0.82f);
            if (fps < 30) return new UnityEngine.Color(1f, 0.35f, 0.35f);
            if (fps < 60) return new UnityEngine.Color(1f, 0.8f, 0.27f);
            return new UnityEngine.Color(0.35f, 1f, 0.55f);
        }

        private static string Truncate(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "?";
            if (text.Length <= max) return text;
            return text.Substring(0, max - 2) + "..";
        }
    }
}
