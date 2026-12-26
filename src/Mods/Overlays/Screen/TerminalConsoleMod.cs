using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Logging;
using GorillaLocomotion;
using GorillaNetworking;
using NonsenseMenu.Menu;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.Mods.Player;
using NonsenseMenu.Mods.Tools;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NonsenseMenu.Mods.Overlays
{
    /// <summary>
    /// Full-view terminal console HUD: red-on-black pixel terminal with hotkey
    /// hints, a live status strip (FPS, ping, players, room, region, net,
    /// uptime) and a rolling log feed that mixes game/BepInEx logs with room
    /// and player events. Keys: 1 log capture, 2 room report, 4 Walk Sim,
    /// 5 disconnect, 6 clear, 7 reset, 8 anti-AFK.
    /// </summary>
    [PluginToggleable]
    [ModCategory("Overlays")]
    public sealed class TerminalConsoleMod : Mod
    {
        private const float CanvasWidth = 1240f;
        private const float CanvasHeight = 760f;
        private const float CanvasScale = 0.00046f;
        private static readonly Vector3 NaturalOffset = new Vector3(0f, 0f, 0.78f);

        private const int MaxBuffer = 300;
        private const float AfkInterval = 30f;
        private const float AfkIdleSpeed = 0.08f;

        private const string ColRed = "#FF4D4D";
        private const string ColRedDim = "#C43A3A";
        private const string ColWhite = "#EDEDF2";
        private const string ColDim = "#6C6C78";
        private const string ColSep = "#3A3A44";
        private const string ColGreen = "#5CE07A";
        private const string ColYellow = "#FFC83B";
        private const string ColCyan = "#5CD8FF";
        private const string ColPurple = "#C08CFF";
        private const string ColPink = "#FF79D8";
        private const string ColOrange = "#FFA94D";
        private const string ColBlue = "#7FD1FF";

        private static readonly string[] FontNames = { "Crisp", "Mono (Consolas)", "Game pixel font" };

        private sealed class TermLine
        {
            public string Time;
            public string Level;
            public string LevelHex;
            public string Tag;
            public string TagHex;
            public string Message;
        }

        // ---- Settings ----------------------------------------------------
        private bool _logging = true;
        private bool _antiAfk;
        private int _maxLines = 16;
        private int _font;
        private float _size = 1f;
        private float _opacity = 0.96f;

        // ---- Runtime state -----------------------------------------------
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Camera _camera;
        private Image _background;
        private Image _logKeyBg;
        private Image _walkKeyBg;
        private readonly List<TextMeshProUGUI> _allLabels = new List<TextMeshProUGUI>(12);
        private TextMeshProUGUI _hintsLabel;
        private TextMeshProUGUI _stateLabel;
        private TextMeshProUGUI _statusLabel;
        private TextMeshProUGUI _logLabel;

        private readonly List<TermLine> _lines = new List<TermLine>(MaxBuffer);
        private readonly StringBuilder _sb = new StringBuilder(2048);

        private DebugLogEntry _lastLogRef;
        private int _seenLogVersion = -1;
        private float _startedAt;
        private float _fpsTime;
        private int _fpsFrames;
        private float _fps;
        private float _nextRender;
        private float _nextStatus;
        private float _nextAfk;

        private bool _inRoomPrev;
        private string _roomPrev = string.Empty;
        private readonly Dictionary<int, string> _knownPlayers = new Dictionary<int, string>();
        private readonly List<int> _leftScratch = new List<int>();
        private readonly List<NetPlayer> _playerScratch = new List<NetPlayer>();

        private int _shownFont = -1;
        private string _shownHints, _shownState, _shownStatus, _shownLog;
        private bool _shownLogOn, _shownWalkOn, _shownAntiAfk;

        public TerminalConsoleMod()
        {
            Name = "Terminal Console";
            isToggle = true;

            AddSetting(ModSetting.Toggle("capture", "Log capture",
                "Capture new log lines into the console (key 1 toggles it too)",
                () => _logging, value => _logging = value));

            AddSetting(ModSetting.Toggle("antiafk", "Anti-AFK",
                "Gently nudge your gorilla every 30 seconds while standing idle (key 8 toggles it)",
                () => _antiAfk, value =>
                {
                    _antiAfk = value;
                    _nextAfk = Time.unscaledTime + AfkInterval;
                }));

            AddSetting(ModSetting.Slider("lines", "Log lines",
                "How many recent log lines the terminal shows",
                6f, 28f,
                () => _maxLines, value => _maxLines = Mathf.Clamp(Mathf.RoundToInt(value), 6, 28),
                value => Mathf.RoundToInt(value).ToString()));

            AddSetting(ModSetting.Dropdown("font", "Font",
                "Terminal text font",
                FontNames, () => _font, value => _font = Mathf.Clamp(value, 0, FontNames.Length - 1)));

            AddSetting(ModSetting.Slider("size", "Size",
                "Console scale",
                0.6f, 1.3f,
                () => _size, value => { _size = value; ApplySize(); },
                value => value.ToString("0.00") + "x"));

            AddSetting(ModSetting.Slider("opacity", "Opacity",
                "Console background opacity",
                0.35f, 1f,
                () => _opacity, value => { _opacity = value; ApplyOpacity(); },
                value => (value * 100f).ToString("0") + "%"));

            AddSetting(ModSetting.Info("uptime", "Uptime",
                "Time since the console was opened or reset",
                () => FormatUptime()));
        }

        // -----------------------------------------------------------------
        // Lifecycle
        // -----------------------------------------------------------------
        public override void OnEnable()
        {
            _startedAt = Time.unscaledTime;
            _nextAfk = Time.unscaledTime + AfkInterval;
            _fps = 0f;
            _fpsTime = 0f;
            _fpsFrames = 0;
            _seenLogVersion = -1;
            _lastLogRef = null;
            _lines.Clear();
            _knownPlayers.Clear();
            _leftScratch.Clear();
            _inRoomPrev = false;
            _roomPrev = string.Empty;
            _shownHints = _shownState = _shownStatus = _shownLog = null;
            _shownLogOn = _shownWalkOn = _shownAntiAfk = false;

            _camera = NonsenseMenuBehaviour.ResolveViewCamera();
            Build();
            AddSynthetic("CONSOLE", "terminal online - 1 log  2 room  4 walk  5 disc  6 clear  7 reset  8 anti-afk",
                LogLevel.Info);
            Plugin.Log?.LogInfo("Nonsense Terminal Console active.");
        }

        public override void OnDisable()
        {
            DestroyHud();
            _lines.Clear();
            _knownPlayers.Clear();
            Plugin.Log?.LogInfo("Nonsense Terminal Console stopped.");
        }

        public override void Update()
        {
            TickKeys();
            TickFps();
            PollLogs();
            TrackRoomAndPlayers();
            TickAntiAfk();
        }

        public override void LateUpdate()
        {
            if (_canvas == null)
            {
                Build();
                if (_canvas == null) return;
            }

            Camera camera = NonsenseMenuBehaviour.ResolveViewCamera();
            if (camera != null && camera != _camera)
            {
                _camera = camera;
                _canvas.worldCamera = camera;
                _canvas.transform.SetParent(camera.transform, false);
                _canvasRect.localPosition = NaturalOffset;
                _canvasRect.localRotation = Quaternion.identity;
            }

            float now = Time.unscaledTime;
            if (now < _nextRender) return;
            _nextRender = now + 0.15f;

            ApplyFontIfNeeded();
            RefreshLabels(now);
        }

        // -----------------------------------------------------------------
        // Input (keys 1, 2, 4, 5, 6, 7, 8)
        // -----------------------------------------------------------------
        private void TickKeys()
        {
            UnityEngine.InputSystem.Keyboard kb = ModKit.Keys;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) ToggleLogging();
            if (kb.digit2Key.wasPressedThisFrame) LogRoomReport();
            if (kb.digit4Key.wasPressedThisFrame) ToggleWalkSim();
            if (kb.digit5Key.wasPressedThisFrame) DisconnectRoom();
            if (kb.digit6Key.wasPressedThisFrame) ClearLog();
            if (kb.digit7Key.wasPressedThisFrame) ResetSession();
            if (kb.digit8Key.wasPressedThisFrame) ToggleAntiAfk();
        }

        private void ToggleLogging()
        {
            _logging = !_logging;
            if (_logging && DebugLogListener.Instance != null)
            {
                // Skip whatever arrived while paused; start from the newest line.
                List<DebugLogEntry> snap = DebugLogListener.Instance.Snapshot();
                _lastLogRef = snap.Count > 0 ? snap[snap.Count - 1] : null;
                _seenLogVersion = DebugLogListener.Instance.Version;
            }
            AddSynthetic("CONSOLE", "logging " + (_logging ? "ON" : "OFF"), LogLevel.Info);
            _shownLogOn = !_logging; // force keycap refresh
        }

        private void LogRoomReport()
        {
            NetworkSystem system = NetworkSystem.Instance;
            if (system == null || !system.InRoom)
            {
                AddSynthetic("ROOM", "not in a room", LogLevel.Warning);
                return;
            }

            PlayerActions.RoomSnapshot room = PlayerActions.ReadRoomSnapshot();
            AddSynthetic("ROOM", "room " + room.Name + " | players " + room.PlayerCount +
                " | region " + room.Region + " | master " + room.MasterName, LogLevel.Info);

            List<NetPlayer> players = PlayerActions.GetPlayers();
            if (players.Count == 0)
            {
                AddSynthetic("ROOM", "no other players in room", LogLevel.Info);
                return;
            }
            for (int i = 0; i < players.Count; i++)
            {
                NetPlayer player = players[i];
                if (player == null) continue;
                VRRig rig = PlayerActions.FindRigObject(player);
                int fps = rig != null ? PlayerActions.GetRigFps(rig) : -1;
                AddSynthetic("PLAYER", PlayerActions.SafeName(player) + " (#" + player.ActorNumber + ") fps " +
                    (fps >= 0 ? fps.ToString() : "--") + (player.IsMasterClient ? " [MASTER]" : string.Empty),
                    LogLevel.Info);
            }
        }

        private void ToggleWalkSim()
        {
            Mod walk = ModRegistry.FindByTypeName("WalkSimMod");
            if (walk == null)
            {
                AddSynthetic("WALK", "walk sim mod not found", LogLevel.Warning);
                return;
            }
            bool next = !(walk.Enabled && walk.IsActive);
            ModRegistry.SetEffect(walk, next);
            bool on = walk.Enabled && walk.IsActive;
            AddSynthetic("WALK", "walk sim " + (on ? "ON" : "OFF"), LogLevel.Info);
            _shownWalkOn = !on; // force keycap refresh
        }

        private void DisconnectRoom()
        {
            NetworkSystem system = NetworkSystem.Instance;
            if (system == null || !system.InRoom)
            {
                AddSynthetic("NET", "not in a room", LogLevel.Info);
                return;
            }
            system.ReturnToSinglePlayer();
            AddSynthetic("NET", "disconnected from room", LogLevel.Warning);
        }

        private void ClearLog()
        {
            _lines.Clear();
            _shownLog = null;
        }

        private void ResetSession()
        {
            _startedAt = Time.unscaledTime;
            _fps = 0f;
            _fpsTime = 0f;
            _fpsFrames = 0;
            _knownPlayers.Clear();
            _inRoomPrev = false;
            _roomPrev = string.Empty;
            _lines.Clear();
            AddSynthetic("CONSOLE", "session reset", LogLevel.Info);
            _shownLog = null;
            _shownStatus = null;
        }

        private void ToggleAntiAfk()
        {
            _antiAfk = !_antiAfk;
            _nextAfk = Time.unscaledTime + AfkInterval;
            AddSynthetic("CONSOLE", "anti-afk " + (_antiAfk ? "ON" : "OFF"), LogLevel.Info);
            _shownAntiAfk = !_antiAfk; // force hints refresh
        }

        private void TickAntiAfk()
        {
            if (!_antiAfk) return;
            float now = Time.unscaledTime;
            if (now < _nextAfk) return;
            _nextAfk = now + AfkInterval;

            GTPlayer player = ModKit.Player;
            if (player == null) return;
            Vector3 velocity = player.InstantaneousVelocity;
            if (new Vector2(velocity.x, velocity.z).magnitude > AfkIdleSpeed) return;

            Vector3 forward = ModKit.Head != null ? ModKit.Head.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            player.AddForce(forward * 0.55f + Vector3.up * 0.18f, ForceMode.VelocityChange);
            AddSynthetic("CONSOLE", "anti-afk nudge", LogLevel.Debug);
        }

        // -----------------------------------------------------------------
        // Telemetry
        // -----------------------------------------------------------------
        private void TickFps()
        {
            _fpsTime += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsTime < 0.25f) return;
            _fps = _fpsFrames / _fpsTime;
            _fpsTime = 0f;
            _fpsFrames = 0;
        }

        private void PollLogs()
        {
            DebugLogListener listener = DebugLogListener.Instance;
            if (listener == null) return;
            int version = listener.Version;
            if (version == _seenLogVersion) return;
            _seenLogVersion = version;

            List<DebugLogEntry> snap = listener.Snapshot();
            if (snap.Count == 0)
            {
                _lastLogRef = null;
                return;
            }
            if (!_logging)
            {
                _lastLogRef = snap[snap.Count - 1];
                return;
            }

            int start;
            if (_lastLogRef == null)
            {
                start = Mathf.Max(0, snap.Count - 8);
            }
            else
            {
                int found = -1;
                for (int i = snap.Count - 1; i >= 0; i--)
                {
                    if (ReferenceEquals(snap[i], _lastLogRef)) { found = i; break; }
                }
                start = found >= 0 ? found + 1 : Mathf.Max(0, snap.Count - 20);
            }
            for (int i = start; i < snap.Count; i++) AddEntry(snap[i]);
            _lastLogRef = snap[snap.Count - 1];
        }

        private void TrackRoomAndPlayers()
        {
            NetworkSystem system = NetworkSystem.Instance;
            bool inRoom = system != null && system.InRoom;
            if (inRoom != _inRoomPrev)
            {
                _inRoomPrev = inRoom;
                _knownPlayers.Clear();
                if (inRoom)
                {
                    string code = string.Empty;
                    try { code = system.RoomName ?? string.Empty; } catch { }
                    _roomPrev = code;
                    AddSynthetic("NET", "connected to room " + (string.IsNullOrEmpty(code) ? "?" : code), LogLevel.Info);
                }
                else
                {
                    AddSynthetic("NET", "disconnected", LogLevel.Warning);
                    _roomPrev = string.Empty;
                }
            }
            if (!inRoom) return;

            string currentRoom = string.Empty;
            try { currentRoom = system.RoomName ?? string.Empty; } catch { }
            if (!string.IsNullOrEmpty(currentRoom) && currentRoom != _roomPrev)
            {
                _roomPrev = currentRoom;
                AddSynthetic("ROOM", "room changed to " + currentRoom, LogLevel.Info);
            }

            _playerScratch.Clear();
            List<NetPlayer> players = PlayerActions.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                NetPlayer player = players[i];
                if (player == null) continue;
                int actor = player.ActorNumber;
                string name = PlayerActions.SafeName(player);
                _playerScratch.Add(player);
                string previous;
                if (!_knownPlayers.TryGetValue(actor, out previous))
                {
                    _knownPlayers[actor] = name;
                    AddSynthetic("PLAYER", "[EVENT 253] from " + name + " (#" + actor + "): joined", LogLevel.Info);
                }
                else if (previous != name)
                {
                    _knownPlayers[actor] = name;
                    AddSynthetic("PLAYER", "[EVENT 252] from " + name + " (#" + actor + "): renamed from " + previous,
                        LogLevel.Info);
                }
            }

            _leftScratch.Clear();
            foreach (KeyValuePair<int, string> pair in _knownPlayers)
            {
                bool present = false;
                for (int i = 0; i < _playerScratch.Count; i++)
                {
                    if (_playerScratch[i].ActorNumber == pair.Key) { present = true; break; }
                }
                if (!present) _leftScratch.Add(pair.Key);
            }
            for (int i = 0; i < _leftScratch.Count; i++)
            {
                int actor = _leftScratch[i];
                string name;
                if (_knownPlayers.TryGetValue(actor, out name))
                {
                    AddSynthetic("PLAYER", "[EVENT 254] from " + name + " (#" + actor + "): left", LogLevel.Info);
                    _knownPlayers.Remove(actor);
                }
            }
        }

        private string FormatUptime()
        {
            double seconds = Mathf.Max(0f, Time.unscaledTime - _startedAt);
            int total = (int)seconds;
            int hours = total / 3600;
            int minutes = (total % 3600) / 60;
            int secs = total % 60;
            return hours.ToString("00") + ":" + minutes.ToString("00") + ":" + secs.ToString("00");
        }

        // -----------------------------------------------------------------
        // Log lines
        // -----------------------------------------------------------------
        private static string LevelText(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Fatal: return "FATAL";
                case LogLevel.Error: return "ERROR";
                case LogLevel.Warning: return "WARN";
                case LogLevel.Debug: return "DEBUG";
                case LogLevel.Message: return "MSG";
                default: return "INFO";
            }
        }

        private static string LevelHex(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Fatal:
                case LogLevel.Error: return ColRed;
                case LogLevel.Warning: return ColYellow;
                case LogLevel.Debug: return ColBlue;
                case LogLevel.Message: return ColGreen;
                default: return ColWhite;
            }
        }

        private static string TagFor(string source)
        {
            if (string.IsNullOrEmpty(source)) return "GAME";
            string upper = source.ToUpperInvariant();
            if (upper.Contains("NONSENSE")) return "CONSOLE";
            if (upper.Contains("PHOTON")) return "PHOTON";
            if (upper.Contains("BEPINEX")) return "CORE";
            if (upper.Contains("UNITY")) return "UNITY";
            if (upper.Contains("ASSEMBLY-CSHARP") || upper.Contains("GORILLA")) return "GAME";
            if (upper.Length > 12) upper = upper.Substring(0, 12);
            for (int i = 0; i < upper.Length; i++)
            {
                if (!char.IsLetterOrDigit(upper[i]) && upper[i] != '_') upper = upper.Replace(upper[i], '_');
            }
            return upper;
        }

        private static string TagHex(string tag)
        {
            switch (tag)
            {
                case "CONSOLE": return ColRed;
                case "PLAYER": return ColPurple;
                case "ROOM": return ColCyan;
                case "NET": return ColOrange;
                case "WALK": return ColGreen;
                case "PIXEL": return ColPink;
                case "ANTICHEAT": return ColRed;
                case "PHOTON": return ColYellow;
                case "GAME": return ColOrange;
                case "CORE": return ColBlue;
                default: return ColBlue;
            }
        }

        private static string CleanMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return string.Empty;
            message = message.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            while (message.IndexOf("  ", StringComparison.Ordinal) >= 0)
                message = message.Replace("  ", " ");
            message = message.Trim();
            if (message.Length > 220) message = message.Substring(0, 217) + "...";
            return message;
        }

        private void AddEntry(DebugLogEntry entry)
        {
            if (entry == null) return;
            string tag = TagFor(entry.Source);
            AddLine(DateTime.Now.ToString("HH:mm:ss.fff"), LevelText(entry.Level), LevelHex(entry.Level),
                tag, TagHex(tag), CleanMessage(entry.Message));
        }

        private void AddSynthetic(string tag, string message, LogLevel level)
        {
            AddLine(DateTime.Now.ToString("HH:mm:ss.fff"), LevelText(level), LevelHex(level),
                tag, TagHex(tag), CleanMessage(message));
        }

        private void AddLine(string time, string level, string levelHex, string tag, string tagHex, string message)
        {
            if (_lines.Count >= MaxBuffer) _lines.RemoveAt(0);
            _lines.Add(new TermLine
            {
                Time = time,
                Level = level,
                LevelHex = levelHex,
                Tag = tag,
                TagHex = tagHex,
                Message = message
            });
        }

        // -----------------------------------------------------------------
        // Canvas construction
        // -----------------------------------------------------------------
        private void Build()
        {
            DestroyHud();

            Transform fallback = Plugin.Root != null ? Plugin.Root.transform : null;
            _canvas = OverlayCanvas.Create("NonsenseTerminalConsole", _camera, fallback, 229,
                new Vector2(CanvasWidth, CanvasHeight), CanvasScale * Mathf.Max(0.1f, _size),
                NaturalOffset, out _canvasRect, out _);

            RectTransform shadow = NonsenseUI.Rect("Shadow", _canvasRect);
            NonsenseUI.Stretch(shadow, -18f, -18f, -14f, -20f);
            NonsenseUI.Image(shadow, NonsenseSprites.Shadow(22, 28), new Color(0f, 0f, 0f, 0.6f), Image.Type.Sliced);

            RectTransform bg = NonsenseUI.Rect("Background", _canvasRect);
            NonsenseUI.Stretch(bg);
            _background = NonsenseUI.Panel(bg, new Color(0.015f, 0.015f, 0.018f, _opacity), 6);
            _background.raycastTarget = false;

            RectTransform edge = NonsenseUI.Rect("Edge", _canvasRect);
            NonsenseUI.Stretch(edge);
            NonsenseUI.Outline(edge, new Color(0.86f, 0.14f, 0.14f, 0.85f), 6, 2).raycastTarget = false;

            // ---- Top key hints -------------------------------------------
            RectTransform hintsRect = NonsenseUI.TopLeft("KeyHints", _canvasRect, 24f, 14f, 880f, 26f);
            _hintsLabel = NonsenseUI.Text(hintsRect, string.Empty, 15f,
                new Color(0.84f, 0.84f, 0.88f, 1f), TextAlignmentOptions.Left, false, false);
            _allLabels.Add(_hintsLabel);

            RectTransform stateRect = NonsenseUI.TopLeft("LogState", _canvasRect, 900f, 14f, 316f, 26f);
            _stateLabel = NonsenseUI.Text(stateRect, string.Empty, 15f,
                new Color(0.84f, 0.84f, 0.88f, 1f), TextAlignmentOptions.Right, false, false);
            _stateLabel.overflowMode = TextOverflowModes.Overflow;
            _allLabels.Add(_stateLabel);

            // ---- Keycap strip --------------------------------------------
            string[] keys = { "1", "2", "4", "5", "6", "7" };
            string[] labels = { "LOG", "ROOM", "WALK", "DISC", "CLEAR", "RESET" };
            float[] widths = { 88f, 98f, 98f, 96f, 110f, 110f };
            float x = 24f;
            for (int i = 0; i < keys.Length; i++)
            {
                Image keyBg;
                TextMeshProUGUI keyLabel = BuildKeyCap(x, 46f, widths[i], 34f, keys[i], labels[i], out keyBg);
                _allLabels.Add(keyLabel);
                if (i == 0) _logKeyBg = keyBg;
                if (i == 2) _walkKeyBg = keyBg;
                x += widths[i] + 8f;
            }

            // Header hairline
            RectTransform headerLine = NonsenseUI.TopLeft("HeaderLine", _canvasRect, 24f, 88f, CanvasWidth - 48f, 1f);
            NonsenseUI.Solid(headerLine, new Color(0.86f, 0.14f, 0.14f, 0.35f)).raycastTarget = false;

            // ---- Status strip --------------------------------------------
            RectTransform statusBgRect = NonsenseUI.TopLeft("StatusBg", _canvasRect, 24f, 92f, CanvasWidth - 48f, 34f);
            NonsenseUI.Panel(statusBgRect, new Color(0.075f, 0.024f, 0.024f, 0.9f), 2).raycastTarget = false;
            RectTransform statusLine = NonsenseUI.TopLeft("StatusLine", _canvasRect, 24f, 127f, CanvasWidth - 48f, 1f);
            NonsenseUI.Solid(statusLine, new Color(0.86f, 0.14f, 0.14f, 0.28f)).raycastTarget = false;

            RectTransform statusRect = NonsenseUI.TopLeft("Status", _canvasRect, 36f, 99f, CanvasWidth - 72f, 24f);
            _statusLabel = NonsenseUI.Text(statusRect, string.Empty, 15.5f,
                new Color(0.93f, 0.93f, 0.96f, 1f), TextAlignmentOptions.Left, false, false);
            _statusLabel.overflowMode = TextOverflowModes.Overflow;
            _allLabels.Add(_statusLabel);

            // ---- Log stream ----------------------------------------------
            RectTransform logRect = NonsenseUI.TopLeft("LogStream", _canvasRect, 26f, 140f,
                CanvasWidth - 52f, CanvasHeight - 160f);
            _logLabel = NonsenseUI.Text(logRect, string.Empty, 15.5f,
                new Color(0.9f, 0.9f, 0.92f, 1f), TextAlignmentOptions.BottomLeft, false, false);
            _logLabel.richText = true;
            _logLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _logLabel.overflowMode = TextOverflowModes.Overflow;
            _logLabel.lineSpacing = 5f;
            _allLabels.Add(_logLabel);

            _shownFont = -1;
            ApplyFontIfNeeded();
            ApplyOpacity();
            ApplySize();
            RefreshLabels(Time.unscaledTime);
        }

        private static readonly Color KeyBgIdle = new Color(0.085f, 0.05f, 0.05f, 0.95f);
        private static readonly Color KeyBgActive = new Color(0.24f, 0.055f, 0.055f, 0.98f);

        private TextMeshProUGUI BuildKeyCap(float x, float y, float w, float h, string key, string text, out Image bg)
        {
            RectTransform cap = NonsenseUI.TopLeft("Key_" + text, _canvasRect, x, y, w, h);
            bg = NonsenseUI.Panel(cap, KeyBgIdle, 4);
            bg.raycastTarget = false;
            RectTransform outline = NonsenseUI.Rect("Outline", cap);
            NonsenseUI.Stretch(outline);
            NonsenseUI.Outline(outline, new Color(0.86f, 0.14f, 0.14f, 0.5f), 4, 1).raycastTarget = false;

            RectTransform labelRect = NonsenseUI.Rect("Label", cap);
            NonsenseUI.Stretch(labelRect);
            TextMeshProUGUI label = NonsenseUI.Text(labelRect,
                "<color=" + ColRed + "><b>" + key + "</b></color>  " + text,
                14.5f, new Color(0.9f, 0.9f, 0.93f, 1f), TextAlignmentOptions.Center, false, false);
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        private void DestroyHud()
        {
            if (_canvas != null)
            {
                UnityEngine.Object.Destroy(_canvas.gameObject);
                _canvas = null;
            }
            _canvasRect = null;
            _background = null;
            _logKeyBg = null;
            _walkKeyBg = null;
            _hintsLabel = null;
            _stateLabel = null;
            _statusLabel = null;
            _logLabel = null;
            _allLabels.Clear();
        }

        // -----------------------------------------------------------------
        // Visual updates
        // -----------------------------------------------------------------
        private TMP_FontAsset ResolveFont()
        {
            switch (Mathf.Clamp(_font, 0, FontNames.Length - 1))
            {
                case 1: return NonsenseFonts.Get(6);   // Consolas
                case 2: return NonsenseFonts.Get(11);  // Game pixel font
                default: return NonsenseUI.DefaultFont;
            }
        }

        private void ApplyFontIfNeeded()
        {
            if (_shownFont == _font) return;
            _shownFont = _font;
            TMP_FontAsset font = ResolveFont();
            if (font == null) return;
            for (int i = 0; i < _allLabels.Count; i++)
            {
                if (_allLabels[i] != null) _allLabels[i].font = font;
            }
        }

        private void ApplySize()
        {
            if (_canvasRect == null) return;
            _canvasRect.localScale = Vector3.one * (CanvasScale * Mathf.Max(0.1f, _size));
        }

        private void ApplyOpacity()
        {
            if (_background == null) return;
            Color color = _background.color;
            color.r = 0.015f;
            color.g = 0.015f;
            color.b = 0.018f;
            color.a = Mathf.Clamp01(_opacity);
            _background.color = color;
        }

        private bool WalkSimActive()
        {
            Mod walk = ModRegistry.FindByTypeName("WalkSimMod");
            return walk != null && walk.Enabled && walk.IsActive;
        }

        private static void SetText(TMP_Text label, string value, ref string shown)
        {
            if (label == null || value == shown) return;
            shown = value;
            label.text = value;
        }

        private void RefreshLabels(float now)
        {
            if (_canvas == null) return;

            // ---- Top hints line ------------------------------------------
            _sb.Length = 0;
            _sb.Append("<color=").Append(ColRed).Append("><b>1</b></color> logs  ");
            _sb.Append("<color=").Append(ColRed).Append("><b>2</b></color> room  ");
            _sb.Append("<color=").Append(ColRed).Append("><b>4</b></color> walk  ");
            _sb.Append("<color=").Append(ColRed).Append("><b>5</b></color> disconnect  ");
            _sb.Append("<color=").Append(ColRed).Append("><b>6</b></color> clear  ");
            _sb.Append("<color=").Append(ColRed).Append("><b>7</b></color> reset  ");
            _sb.Append("<color=").Append(ColRed).Append("><b>8</b></color> <color=#")
               .Append(_antiAfk ? ColGreen : ColWhite).Append(">anti-afk</color>");
            SetText(_hintsLabel, _sb.ToString(), ref _shownHints);

            // ---- Logging state -------------------------------------------
            string state = "<color=" + ColRedDim + ">logging is</color> " +
                (_logging ? "<color=" + ColGreen + "><b>ON</b></color>"
                          : "<color=" + ColRed + "><b>OFF</b></color>");
            SetText(_stateLabel, state, ref _shownState);

            // ---- Keycap highlights ---------------------------------------
            bool walkOn = WalkSimActive();
            if (_shownLogOn != _logging && _logKeyBg != null)
            {
                _shownLogOn = _logging;
                _logKeyBg.color = _logging ? KeyBgActive : KeyBgIdle;
            }
            if (_shownWalkOn != walkOn && _walkKeyBg != null)
            {
                _shownWalkOn = walkOn;
                _walkKeyBg.color = walkOn ? KeyBgActive : KeyBgIdle;
            }
            _shownAntiAfk = _antiAfk;

            // ---- Status strip (throttled to 3 Hz) ------------------------
            if (now >= _nextStatus)
            {
                _nextStatus = now + 0.33f;
                SetText(_statusLabel, BuildStatus(), ref _shownStatus);
            }

            // ---- Log stream ----------------------------------------------
            SetText(_logLabel, BuildLogText(), ref _shownLog);
        }

        private string BuildStatus()
        {
            NetworkSystem system = NetworkSystem.Instance;
            bool inRoom = system != null && system.InRoom;

            int fps = Mathf.RoundToInt(_fps);
            string fpsHex = fps >= 60 ? ColGreen : fps >= 30 ? ColYellow : ColRed;

            int ping = inRoom ? PlayerActions.LocalPing() : -1;
            string pingText = ping >= 0 ? ping.ToString() : "--";
            string pingHex = ping < 0 ? ColDim : ping < 100 ? ColGreen : ping < 200 ? ColYellow : ColRed;

            PlayerActions.RoomSnapshot room = inRoom ? PlayerActions.ReadRoomSnapshot() : null;
            string players = inRoom && room != null ? room.PlayerCount.ToString() : "--";
            string roomName = inRoom && room != null && !string.IsNullOrEmpty(room.Name) ? room.Name : "--";
            string region = inRoom && room != null && !string.IsNullOrEmpty(room.Region) ? room.Region : "--";
            if (roomName.Length > 12) roomName = roomName.Substring(0, 12);

            string netText = inRoom ? "Connected" : "Disconnected";
            string netHex = inRoom ? ColGreen : ColRed;

            var sb = new StringBuilder(220);
            AppendStat(sb, "FPS", "<color=" + fpsHex + "><b>" + fps + "</b></color>");
            AppendStat(sb, "PING", "<color=" + pingHex + "><b>" + pingText + "</b></color>");
            AppendStat(sb, "PLAYERS", "<color=" + ColWhite + "><b>" + players + "</b></color>");
            AppendStat(sb, "ROOM", "<color=" + ColWhite + "><b>" + roomName + "</b></color>");
            AppendStat(sb, "REGION", "<color=" + ColWhite + "><b>" + region + "</b></color>");
            AppendStat(sb, "NET", "<color=" + netHex + "><b>" + netText + "</b></color>");
            AppendStat(sb, "UP", "<color=" + ColWhite + "><b>" + FormatUptime() + "</b></color>");
            return sb.ToString();
        }

        private static void AppendStat(StringBuilder sb, string label, string value)
        {
            if (sb.Length > 0) sb.Append("  <color=").Append(ColSep).Append(">|</color>  ");
            sb.Append("<color=").Append(ColRedDim).Append(">").Append(label).Append("</color> ").Append(value);
        }

        private string BuildLogText()
        {
            _sb.Length = 0;
            int total = _lines.Count;
            int max = Mathf.Clamp(_maxLines, 6, 28);
            int start = Mathf.Max(0, total - max);
            if (total == 0 || start >= total)
            {
                return "<color=" + ColDim + ">waiting for log output...</color>";
            }

            for (int i = start; i < total; i++)
            {
                TermLine line = _lines[i];
                if (i > start) _sb.Append('\n');
                _sb.Append("<color=#70707A>").Append(line.Time).Append("</color> ");
                _sb.Append("<color=").Append(line.LevelHex).Append("><b>").Append(line.Level).Append("</b></color> ");
                _sb.Append("<color=").Append(line.TagHex).Append(">").Append(line.Tag).Append("</color> ");
                _sb.Append("<color=#DCDCE2>").Append(DebugConsole.Safe(line.Message)).Append("</color>");
            }
            return _sb.ToString();
        }
    }
}
