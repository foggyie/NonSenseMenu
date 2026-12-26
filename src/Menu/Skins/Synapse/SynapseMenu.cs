using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BepInEx.Configuration;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.Mods.Visual.Shaders;
using NonsenseMenu.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NonsenseMenu.Menu.Skins
{
    /// <summary>
    /// Synapse (menu style 11): a hand-held menu you hold like the classic
    /// Gorilla Tag templates. Hold the menu button and the panel sits on that
    /// hand; let go and it drops away (and shrinks). Press buttons by touching
    /// them with the other hand's finger.
    ///
    /// Layout: Disconnect / Return / search on top, eight big rounded rows
    /// (a star on mods to pin them to Favorites, &lt; &gt; on values), big
    /// &lt; &gt; page buttons at the bottom and the page number in the corner.
    ///
    /// Settings has its own "Shader menu" with live glass customization:
    /// Classic, Frosted, Liquid and Polished glass surfaces (the shaders are
    /// built into Nonsense's shader bundle; the frosted/liquid/polished ones
    /// show the blurred scene behind the menu), plus tint, glow, opacity,
    /// grain, clarity, corner radius, row glass and sheen controls and presets.
    ///
    /// Holding, dropping, the open/close animation, touch-to-press and the
    /// floating search keyboard follow ii's StupidTemplate by ZlothY29IQ
    /// (Apache-2.0, https://github.com/ZlothY29IQ/StupidTemplate); drawn here
    /// with Nonsense's own UI and fed by the same pages as every other style.
    ///
    /// PC: the panel shows on screen; click with the mouse, wheel turns pages,
    /// Escape goes back.
    /// </summary>
    internal sealed class SynapseMenu : MonoBehaviour, IPadNavSource
    {
        internal const int Style = 11;
        private const string Section = "Synapse";
        private const string OwnGroup = "Synapse";
        private const string ShaderGroup = "Shader menu";

        private static readonly string[] ShaderNames = { "Classic", "Frosted Glass", "Liquid Glass", "Polished Glass" };
        private static readonly string[] ShaderKeys = { null, "Nonsense/UI/Glass", "Nonsense/UI/LiquidGlass", "Nonsense/UI/LiquidGlassPolished" };
        private static readonly string[] GlassTintNames = { "Dark", "Light", "Theme", "Accent" };
        private static readonly string[] GlassPresetNames = { "Liquid Glass", "Polished Glass", "Frosted Purple", "Midnight Clear", "Neon Glass", "Classic Solid" };
        private static readonly string[] MotionNames = { "Smooth", "Snappy", "Bouncy", "Cinematic", "Off" };

        // Layout, in panel units (top-left origin).
        private const float W = 560f, H = 850f, M = 18f;
        private const float TopY = 18f, TopH = 64f;
        private const float RowsY = 96f, RowH = 70f, RowStep = 79f;
        private const int RowsPerPage = 8;
        private const float BottomY = 732f, BottomH = 64f;
        private const float FootY = 802f, FootH = 34f;
        private const float Shade = 5f;   // the darker lip under each button

        // World size: the panel is this tall (metres) at Size 1.
        private const float WorldHeight = 0.41f;
        // While typing the panel floats in front of you, this much bigger.
        private const float TypingScale = 1.7f;

        private sealed class Theme
        {
            public string Name;
            public Color Panel, Rim, Btn, Lip, BtnHi, On, OnHi, Small, SmallHi, Text, Dim;
        }

        private static Color C(byte r, byte g, byte b, byte a = 255) { return new Color32(r, g, b, a); }

        private static readonly Theme[] Themes =
        {
            new Theme { Name = "Synapse Purple", Panel = C(52, 42, 112), Rim = C(84, 70, 160), Btn = C(64, 53, 132), Lip = C(36, 29, 82), BtnHi = C(84, 72, 165),
                        On = C(122, 96, 236), OnHi = C(142, 118, 250), Small = C(92, 80, 172), SmallHi = C(118, 104, 205), Text = C(246, 244, 255), Dim = C(178, 168, 226) },
            new Theme { Name = "Midnight", Panel = C(22, 30, 62), Rim = C(48, 64, 120), Btn = C(32, 44, 88), Lip = C(14, 20, 44), BtnHi = C(46, 62, 120),
                        On = C(56, 128, 240), OnHi = C(86, 152, 255), Small = C(52, 70, 132), SmallHi = C(72, 94, 165), Text = C(240, 246, 255), Dim = C(150, 170, 215) },
            new Theme { Name = "Crimson", Panel = C(70, 20, 34), Rim = C(120, 40, 60), Btn = C(88, 28, 44), Lip = C(44, 12, 22), BtnHi = C(112, 40, 60),
                        On = C(222, 60, 84), OnHi = C(245, 92, 112), Small = C(124, 44, 64), SmallHi = C(150, 60, 82), Text = C(255, 242, 245), Dim = C(225, 165, 178) },
            new Theme { Name = "Forest", Panel = C(18, 54, 44), Rim = C(40, 98, 80), Btn = C(26, 70, 58), Lip = C(10, 34, 28), BtnHi = C(38, 92, 76),
                        On = C(48, 186, 130), OnHi = C(80, 214, 160), Small = C(44, 102, 84), SmallHi = C(60, 128, 106), Text = C(238, 255, 248), Dim = C(150, 205, 186) },
            new Theme { Name = "Graphite", Panel = C(34, 34, 40), Rim = C(70, 70, 80), Btn = C(46, 46, 54), Lip = C(20, 20, 24), BtnHi = C(64, 64, 74),
                        On = C(150, 150, 165), OnHi = C(180, 180, 195), Small = C(70, 70, 82), SmallHi = C(92, 92, 106), Text = C(245, 245, 250), Dim = C(165, 165, 178) },
            new Theme { Name = "Sunset", Panel = C(72, 32, 52), Rim = C(124, 60, 78), Btn = C(92, 40, 62), Lip = C(46, 18, 32), BtnHi = C(116, 54, 78),
                        On = C(240, 118, 70), OnHi = C(255, 150, 96), Small = C(128, 62, 84), SmallHi = C(154, 80, 102), Text = C(255, 246, 240), Dim = C(230, 175, 180) },
        };

        private enum RowKind { Header, Info, Toggle, Value, Action, Open }

        private sealed class Row
        {
            public string Label, Value, Mod;
            public RowKind Kind;
            public bool On;
            public Action Click, Dec, Inc;
        }

        private sealed class Hit
        {
            public string Name;
            public float X, Y, Bw, Bh, FaceW, FaceH;
            public Action Click;
            public Image Img;
            public RectTransform Rect;
            public Color Base, Over;
            public float HoverT, PulseAt = -1f;
        }

        private NonsenseMenuBehaviour _menu;
        private MenuConfig _config;
        private ConfigEntry<int> _theme;
        private ConfigEntry<float> _size;
        private ConfigEntry<bool> _holdToOpen, _dropOnClose, _laserOn, _stars, _animate, _flip;
        private ConfigEntry<int> _motion, _shader, _glassTint, _glassRadius;
        private ConfigEntry<float> _glassTintAmount, _glassOpacity, _glassClarity, _glassGrain, _glassGlow;
        private ConfigEntry<bool> _rowGlass, _glassSheen;
        private readonly Dictionary<string, Material> _glassMats = new Dictionary<string, Material>();
        private readonly HashSet<string> _glassUsed = new HashSet<string>();

        private bool _built, _open, _active, _dirty;
        private float _vis;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private RectTransform _canvasRect, _panel, _root, _content, _parent, _cursorRect;
        private CanvasGroup _contentGroup;
        private Image _cursorRing;
        private LineRenderer _laser;
        private string _builtNavKey;
        private float _pageAnimAt = -10f;
        private string _pulseName;
        private float _pulseAt = -10f;
        private Vector2 _cursorLocal;
        private bool _cursorInit;
        private float _cursorHot, _cursorPress;

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<Hit> _hits = new List<Hit>();
        private Hit _hover;
        private readonly SteadyAim.Aim _aim = new SteadyAim.Aim();
        private SteadyAim.Sticky _sticky;
        private float _lastPress = -10f;
        private static readonly Func<Hit, Rect> RectOfHit = h => new Rect(h.X, h.Y, h.Bw, h.Bh);
        private string _signature;
        private float _nextCheck, _lastBuild = -100f;

        // Where you are.
        private int _tab = -1;
        private string _groupName;
        private int _page;
        private bool _favorites;
        private bool _searching;
        private string _query = string.Empty;
        private string _resultsFor;
        private readonly List<PageLine> _results = new List<PageLine>();
        private TextEdit _edit;

        private List<NonsensePage> _pages;
        private float _pagesAt = -100f;
        private readonly List<PageLine> _lines = new List<PageLine>();
        private readonly List<PageLine> _shownLines = new List<PageLine>();
        private readonly PageLines.OpenChoice _openChoice = new PageLines.OpenChoice();
        private string _linesKey;
        private readonly List<PageLine> _favLines = new List<PageLine>();
        private string _favKey;

        // Input.
        private bool _screen, _down, _hasSmooth, _stickHeld, _pokeDown;
        private bool _cursorSaved, _savedVisible;
        private CursorLockMode _savedLock;

        // Holding and dropping (VR).
        private bool _heldOpen;            // opened by holding the hand button: letting go closes it
        private bool _dropping;
        private Vector3 _dropVelocity, _lastHandPos, _handVelocity;
        private bool _hasHandPos;
        private bool _floatPlaced;
        private Vector3 _floatPos;
        private Quaternion _floatRot = Quaternion.identity;

        private static float PlayerScale { get { return MenuAnchor.PlayerScale; } }

        internal bool IsOpen { get { return _open; } }
        internal bool IsTyping { get { return _open && _edit != null; } }

        private Theme Th { get { return Themes[_theme != null ? Mathf.Clamp(_theme.Value, 0, Themes.Length - 1) : 0]; } }
        private bool RightHanded { get { return _config != null && _config.MenuHand.Value == 1; } }
        private bool Typing { get { return _edit != null; } }
        // Typing or looking at search results: the menu floats in front of you and stays open (like the template).
        private bool Floating { get { return _edit != null || _searching; } }

        internal void Initialize(NonsenseMenuBehaviour menu, MenuConfig config)
        {
            _menu = menu;
            _config = config;
            if (config == null || config.File == null) return;
            ConfigFile f = config.File;
            _theme = f.Bind(Section, "Theme", 0, new ConfigDescription("0 Synapse purple, 1 midnight, 2 crimson, 3 forest, 4 graphite, 5 sunset", new AcceptableValueRange<int>(0, Themes.Length - 1)));
            _size = f.Bind(Section, "Size", 1f, new ConfigDescription("How big the menu is in VR (1 = about 41 cm tall)", new AcceptableValueRange<float>(0.6f, 1.6f)));
            _holdToOpen = f.Bind(Section, "Hold To Open", true, "VR: the menu stays open only while you hold the menu button, like the classic templates (off: press to open, press again to close)");
            _dropOnClose = f.Bind(Section, "Drop On Close", true, "VR: letting go throws the menu out of your hand as it closes");
            _laserOn = f.Bind(Section, "Laser Pointer", false, "VR: also point with the other hand and pull the trigger to press (touching always works)");
            _stars = f.Bind(Section, "Favorite Stars", true, "Show a star on each mod to pin it to Favorites");
            _animate = f.Bind(Section, "Animate", true, "The menu grows in when it opens and shrinks away when it closes");
            _motion = f.Bind(Section, "Motion", 0, new ConfigDescription("Menu animation feel: 0 Smooth, 1 Snappy, 2 Bouncy, 3 Cinematic, 4 Off", new AcceptableValueRange<int>(0, MotionNames.Length - 1)));
            _flip = f.Bind(Section, "Flip Side", false, "VR: show the menu on the other side of your hand (if it faces away from you)");
            _shader = f.Bind(Section, "Shader", 2, new ConfigDescription("Menu glass shader: 0 Classic, 1 Frosted Glass, 2 Liquid Glass, 3 Polished Glass", new AcceptableValueRange<int>(0, ShaderNames.Length - 1)));
            _glassTint = f.Bind(Section, "Glass Tint", 2, new ConfigDescription("0 Dark, 1 Light, 2 Theme, 3 Accent", new AcceptableValueRange<int>(0, GlassTintNames.Length - 1)));
            _glassTintAmount = f.Bind(Section, "Glass Tint Strength", 0.62f, new ConfigDescription("How much colour is laid over the blurred scene (low = clearer glass)", new AcceptableValueRange<float>(0f, 1f)));
            _glassOpacity = f.Bind(Section, "Glass Opacity", 0.90f, new ConfigDescription("How opaque the glass surface is", new AcceptableValueRange<float>(0.35f, 1f)));
            _glassClarity = f.Bind(Section, "Glass Clarity", 1f, new ConfigDescription("Brightness of the scene behind the glass", new AcceptableValueRange<float>(0.8f, 1.4f)));
            _glassGrain = f.Bind(Section, "Glass Grain", 0.015f, new ConfigDescription("Fine noise on the glass surface (0.015 = 1.5%)", new AcceptableValueRange<float>(0f, 0.08f)));
            _glassGlow = f.Bind(Section, "Glass Glow", 1f, new ConfigDescription("Strength of the glass rim, gloss and sheen highlights", new AcceptableValueRange<float>(0f, 1.5f)));
            _glassRadius = f.Bind(Section, "Corner Radius", 34, new ConfigDescription("Corner radius of the glass panel and rows", new AcceptableValueRange<int>(18, 40)));
            _rowGlass = f.Bind(Section, "Row Glass", true, "Draw rows and buttons as glass too (off: only the panel is glass)");
            _glassSheen = f.Bind(Section, "Glass Sheen", true, "Move a soft reflection sweep across glass surfaces");
            Application.onBeforeRender += BeforeRender;
        }

        internal void Toggle() { SetOpen(!_open); }

        internal void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            if (open)
            {
                EnsureBuilt();
                if (_menu != null) _menu.HidePointer();
                bool vr = NonsenseMenuBehaviour.IsVrActive();
                _heldOpen = vr && _menu != null && _menu.MenuHeld;
                _dropping = false;
                _floatPlaced = false;
                _dirty = true;
                _active = true;
                _pokeDown = false;
                _hasSmooth = false;
                if (_animate == null || _animate.Value) _vis = Mathf.Min(_vis, 0.02f);
                _panel.gameObject.SetActive(true);
                ApplyMode(!vr);
                if (!_screen) PlaceVr(true);
            }
            else
            {
                if (_edit != null) FinishKeys(false);
                _heldOpen = false;
                // Let go of the menu: it falls out of your hand while it shrinks.
                _dropping = !_screen && _dropOnClose != null && _dropOnClose.Value && !_floatPlaced;
                _dropVelocity = _handVelocity;
                HideLaser();
                RestoreCursor();
            }
        }

        private void OnDestroy()
        {
            Application.onBeforeRender -= BeforeRender;
            PadNav.Unregister(this);
            foreach (Material m in _glassMats.Values) if (m != null) Destroy(m);
            _glassMats.Clear();
            if (_canvasRect != null) Destroy(_canvasRect.gameObject);
            if (_laser != null) Destroy(_laser.gameObject);
        }

        private void LateUpdate()
        {
            if (!_active) return;
            if (_open && (_config == null || _config.MenuStyle.Value != Style)) SetOpen(false);
            try
            {
                Keyboard keyboard = Keyboard.current;
                if (_open && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !RightClickMenu.Busy) Back();
                if (_open && _edit != null && keyboard != null)
                {
                    if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) FinishKeys(true);
                    else if (_edit.ReadPc()) _dirty = true;
                }

                bool screen = !NonsenseMenuBehaviour.IsVrActive();
                if (screen != _screen) ApplyMode(screen);

                // Hold to open: letting go of the menu button closes it (not while typing).
                if (_open && !_screen && _heldOpen && _holdToOpen != null && _holdToOpen.Value && !Floating &&
                    _menu != null && !_menu.MenuHeld)
                    SetOpen(false);

                Animate();
                if (!_open && _vis <= 0.001f)
                {
                    _panel.gameObject.SetActive(false);
                    _active = false;
                    _dropping = false;
                    HideLaser();
                    return;
                }

                if (_open && _menu != null) _menu.HidePointer();
                if (!_screen) PlaceVr(false);
                if (_open)
                {
                    if (_screen) ScreenInput();
                    else VrInput_();
                }
                Refresh();
                AnimateVisuals();
                if (_open || _vis > 0.01f) UpdateGlass();
            }
            catch (Exception e) { Plugin.Log?.LogError("Synapse menu: " + e); }
        }

        private void Animate()
        {
            float target = _open ? 1f : 0f;
            int motion = MotionIndex;
            bool animate = (_animate == null || _animate.Value) && motion != 4;
            if (!animate)
            {
                // No animation: shown at once; a dropped menu still falls for a moment.
                if (_open) _vis = 1f;
                else if (_dropping) _vis = Mathf.MoveTowards(_vis, 0f, Time.unscaledDeltaTime / 1.2f);
                else _vis = 0f;
            }
            else
            {
                float mul = motion == 1 ? 2f : motion == 3 ? 0.62f : 1f;
                float speed = (_open ? 14f : (_dropping ? 5f : 12f)) * mul;
                _vis = Mathf.Lerp(_vis, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
                if (_open && _vis > 0.995f) _vis = 1f;
                if (!_open && _vis < 0.01f) _vis = 0f;
            }
            float shown = animate ? _vis : (_vis > 0f ? 1f : 0f);
            if (_panel == null) return;
            // Motion styles shape the open/close: Cubic for Snappy, back-out
            // overshoot for Bouncy, a slow rise with a tilt for Cinematic.
            float display = shown;
            if (animate)
            {
                float t = Mathf.Clamp01(shown);
                if (motion == 1) display = 1f - Mathf.Pow(1f - t, 3f);
                else if (motion == 2) display = EaseOutBack(t);
                else if (motion == 3) display = t * t * (3f - 2f * t);
            }
            float slide = 0f;
            if (animate && motion >= 1)
            {
                float rest = 1f - Mathf.Clamp01(display);
                slide = (motion == 3 ? 26f : motion == 2 ? 16f : 8f) * rest;
            }
            _panel.localScale = new Vector3(display, display, 1f);
            _panel.localRotation = animate && motion == 3 ? Quaternion.Euler(0f, 0f, -3f * (1f - Mathf.Clamp01(display))) : Quaternion.identity;
            _panel.anchoredPosition = new Vector2(0f, -slide);
        }

        private static float EaseOutCubic(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        private static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private int MotionIndex { get { return _motion != null ? Mathf.Clamp(_motion.Value, 0, MotionNames.Length - 1) : 0; } }

        /// <summary>Hover fades, press pulses, page slide/fade and cursor glide, all frame-rate independent.</summary>
        private void AnimateVisuals()
        {
            if (!_built) return;
            int motion = MotionIndex;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_contentGroup != null && _content != null)
            {
                float dur = motion == 1 ? 0.14f : motion == 2 ? 0.30f : motion == 3 ? 0.36f : motion == 4 ? 0f : 0.20f;
                float t = dur <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - _pageAnimAt) / dur);
                float ease = motion == 2 ? EaseOutBack(t) : motion == 3 ? t * t * (3f - 2f * t) : EaseOutCubic(t);
                float off = (1f - Mathf.Clamp01(ease)) * (motion == 3 ? 22f : motion == 2 ? 16f : 10f);
                _contentGroup.alpha = motion == 4 ? 1f : Mathf.Clamp01(t * 1.7f);
                _content.anchoredPosition = new Vector2(0f, -off);
            }

            float hoverSpeed = motion == 1 ? 32f : motion == 2 ? 18f : motion == 3 ? 10f : 16f;
            float pressAmp = motion == 1 ? 0.035f : motion == 2 ? 0.06f : motion == 3 ? 0.025f : 0.03f;
            for (int i = 0; i < _hits.Count; i++)
            {
                Hit h = _hits[i];
                if (h == null || h.Img == null) continue;
                float target = ReferenceEquals(h, _hover) ? 1f : 0f;
                if (motion == 4) h.HoverT = target;
                else
                {
                    h.HoverT = Mathf.Lerp(h.HoverT, target, 1f - Mathf.Exp(-hoverSpeed * dt));
                    if (Mathf.Abs(h.HoverT - target) < 0.001f) h.HoverT = target;
                }
                float s = 1f;
                if (h.PulseAt >= 0f)
                {
                    if (motion == 4) h.PulseAt = -1f;
                    else
                    {
                        float pt = (Time.unscaledTime - h.PulseAt) / 0.20f;
                        if (pt >= 1f) h.PulseAt = -1f;
                        else s = 1f - pressAmp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(pt));
                    }
                }
                h.Img.color = Color.Lerp(h.Base, h.Over, h.HoverT);
                if (h.Rect != null)
                {
                    h.Rect.localScale = new Vector3(s, s, 1f);
                    float fw = h.FaceW > 0f ? h.FaceW : h.Bw;
                    float fh = h.FaceH > 0f ? h.FaceH : h.Bh;
                    h.Rect.anchoredPosition = new Vector2(h.X + fw * 0.5f * (1f - s), -(h.Y + fh * 0.5f * (1f - s)));
                }
            }
        }

        // -----------------------------------------------------------------
        // Holding (VR)
        // -----------------------------------------------------------------
        private Transform MenuHand
        {
            get
            {
                GorillaTagger t = GorillaTagger.Instance;
                if (t == null) return null;
                return RightHanded ? t.rightHandTransform : t.leftHandTransform;
            }
        }

        private Transform OtherHand
        {
            get
            {
                GorillaTagger t = GorillaTagger.Instance;
                if (t == null) return null;
                return RightHanded ? t.leftHandTransform : t.rightHandTransform;
            }
        }

        // After the game has moved the hands this frame, so the menu doesn't lag behind.
        private void BeforeRender()
        {
            if (!_active || _screen || _canvasRect == null) return;
            try { PlaceVr(false); } catch { }
        }

        private void PlaceVr(bool snap)
        {
            if (_canvasRect == null) return;
            float s = PlayerScale;
            float size = _size != null ? _size.Value : 1f;
            Transform hand = MenuHand;
            if (hand != null)
            {
                float dt = Mathf.Max(1e-4f, Time.unscaledDeltaTime);
                if (_hasHandPos && !snap) _handVelocity = Vector3.Lerp(_handVelocity, (hand.position - _lastHandPos) / dt, 0.5f);
                else _handVelocity = Vector3.zero;
                _lastHandPos = hand.position;
                _hasHandPos = true;
            }

            if (_dropping)
            {
                float dt = Time.unscaledDeltaTime;
                _dropVelocity += Physics.gravity * dt;
                _canvasRect.position += _dropVelocity * dt;
                return;
            }
            if (!_open) return;

            if (Floating)
            {
                // Typing / searching: float in front of you with a bigger keyboard, so both hands can reach.
                SetWorldScale(size * TypingScale);
                if (!_floatPlaced || snap)
                {
                    Camera cam = NonsenseMenuBehaviour.ResolveViewCamera();
                    if (cam == null) return;
                    Transform head = cam.transform;
                    Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                    if (flat.sqrMagnitude < 1e-4f) flat = Quaternion.Euler(0f, head.eulerAngles.y, 0f) * Vector3.forward;
                    flat.Normalize();
                    _floatPos = head.position + flat * (0.5f * s) + Vector3.up * (-0.12f * s);
                    Vector3 look = _floatPos - head.position;
                    _floatRot = Quaternion.LookRotation(look.normalized, Vector3.up);
                    _floatPlaced = true;
                }
                _canvasRect.SetPositionAndRotation(_floatPos, _floatRot);
                return;
            }
            _floatPlaced = false;
            if (hand == null) return;

            // On the hand like the template: centred on it, facing the other hand,
            // the top of the panel pointing where the controller points.
            SetWorldScale(size);
            Vector3 toViewer = RightHanded ? -hand.right : hand.right;
            if (_flip != null && _flip.Value) toViewer = -toViewer;
            Vector3 pos = hand.position + toViewer * (0.055f * s);
            Quaternion rot = Quaternion.LookRotation(-toViewer, hand.forward);
            _canvasRect.SetPositionAndRotation(pos, rot);
        }

        private void SetWorldScale(float size)
        {
            float k = Mathf.Clamp(size, 0.3f, 3f) * WorldHeight * PlayerScale / H;
            _canvasRect.localScale = new Vector3(k, k, k);
        }

        // -----------------------------------------------------------------
        // Navigation
        // -----------------------------------------------------------------
        private static int SettingsTab { get { return TabIndex("Settings"); } }

        private static int TabIndex(string name)
        {
            for (int i = 0; i < SimpleTabs.Tabs.Length; i++)
                if (string.Equals(SimpleTabs.Tabs[i].Name, name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private List<NonsensePage> Pages()
        {
            if (_pages == null || Time.unscaledTime - _pagesAt > 5f)
            {
                try
                {
                    _pages = _menu.BuildPagesForImGui();
                    if (!_config.SimpleTabs.Value) SimpleTabs.Apply(_pages);
                }
                catch (Exception e) { Plugin.Log?.LogWarning("Synapse pages: " + e.Message); }
                _pagesAt = Time.unscaledTime;
                _linesKey = null;
                _favKey = null;
            }
            return _pages;
        }

        private NonsensePage CurrentPage() { return _tab < 0 ? null : PageLines.TabPage(Pages(), _tab); }

        private List<string> Groups()
        {
            if (_tab < 0) return new List<string>();
            List<string> groups = PageLines.Groups(CurrentPage());
            if (_tab == SettingsTab)
            {
                groups.Insert(0, OwnGroup);
                groups.Insert(1, ShaderGroup);
            }
            return groups;
        }

        private void OpenTab(int tab) { _tab = tab; _groupName = null; _favorites = false; _page = 0; _dirty = true; }
        private void OpenGroup(string group) { _groupName = group; _page = 0; _dirty = true; }
        private void OpenFavorites() { _favorites = true; _tab = -1; _page = 0; _dirty = true; }

        /// <summary>Return: one level up (keyboard → search → sub-tab → tab → home).</summary>
        private void Back()
        {
            if (_edit != null) { FinishKeys(false); return; }
            if (_searching) { _searching = false; _page = 0; _dirty = true; return; }
            if (_favorites) { _favorites = false; _page = 0; _dirty = true; return; }
            if (_tab < 0) { if (_screen) SetOpen(false); return; }
            if (_groupName != null && Groups().Count > 0) _groupName = null;
            else _tab = -1;
            _page = 0;
            _dirty = true;
        }

        private bool AtHome { get { return _tab < 0 && !_searching && !_favorites && _edit == null; } }

        private string Where()
        {
            if (_edit != null) return _edit.Title;
            if (_searching) return "Search";
            if (_favorites) return "Favorites";
            if (_tab < 0) return "Synapse";
            string tab = SimpleTabs.Tabs[_tab].Name;
            return _groupName != null ? tab + " \u203A " + PageLines.Clean(_groupName) : tab;
        }

        private void BuildRows()
        {
            _rows.Clear();
            if (_searching) { BuildSearchRows(); return; }
            if (_favorites) { BuildFavoriteRows(); return; }
            if (_tab < 0) { BuildHome(); return; }
            List<string> groups = Groups();
            if (_groupName != null && !groups.Contains(_groupName)) _groupName = null;
            if (_groupName == null && groups.Count > 0)
            {
                foreach (string g in groups)
                {
                    string captured = g;
                    _rows.Add(new Row { Kind = RowKind.Open, Label = PageLines.Clean(g), Click = () => OpenGroup(captured) });
                }
                return;
            }
            if (_groupName == OwnGroup) { BuildOwnSettings(); return; }
            if (_groupName == ShaderGroup) { BuildShaderMenu(); return; }

            NonsensePage page = CurrentPage();
            if (page == null)
            {
                _rows.Add(new Row { Kind = RowKind.Action, Label = "Open in macOS menu", Click = () => _menu.SetMenuStyle(0) });
                return;
            }
            string key = _tab + "|" + (_groupName ?? "*") + "|" + page.GetHashCode();
            if (key != _linesKey)
            {
                _linesKey = key;
                _lines.Clear();
                PageLines.BuildEditable(page, _groupName, _lines);
                HookText(_lines);
            }
            // Choices with 3+ options open as a list right under them (a dropdown).
            PageLines.ExpandChoices(_lines, _shownLines, _openChoice);
            foreach (PageLine line in _shownLines) { Row r = ToRow(line); if (r != null) _rows.Add(r); }
        }

        private void HookText(List<PageLine> lines)
        {
            foreach (PageLine l in lines)
            {
                if (l == null || l.TextSet == null) continue;
                PageLine text = l;
                text.Click = () => OpenText(text);
            }
        }

        private void BuildHome()
        {
            List<Mod> favs = Favorites.Mods();
            if (favs.Count > 0)
                _rows.Add(new Row { Kind = RowKind.Open, Label = "Favorites", Value = favs.Count.ToString(CultureInfo.InvariantCulture), Click = OpenFavorites });
            int[] counts = EnabledPerTab();
            for (int i = 0; i < SimpleTabs.Tabs.Length; i++)
            {
                int captured = i;
                _rows.Add(new Row
                {
                    Kind = RowKind.Open,
                    Label = SimpleTabs.Tabs[i].Name,
                    Value = counts[i] > 0 ? counts[i] + " on" : "",
                    Click = () => OpenTab(captured)
                });
            }
        }

        private void BuildFavoriteRows()
        {
            string key = (_config != null ? _config.FavoriteMods.Value : "") + "|" + (Pages() != null ? Pages().GetHashCode() : 0);
            if (key != _favKey)
            {
                _favKey = key;
                _favLines.Clear();
                var found = new List<PageLine>();
                foreach (Mod mod in Favorites.Mods())
                {
                    found.Clear();
                    try { MenuSearch.Find(Pages(), mod.Name, found); }
                    catch { }
                    PageLine match = found.Find(l => (l.Kind == LineKind.On || l.Kind == LineKind.Off) &&
                                                     string.Equals(l.Label, mod.Name, StringComparison.OrdinalIgnoreCase));
                    if (match != null) _favLines.Add(match);
                }
            }
            if (_favLines.Count == 0)
            {
                _rows.Add(new Row { Kind = RowKind.Info, Label = "Tap a star to pin a mod here" });
                return;
            }
            foreach (PageLine line in _favLines) { Row r = ToRow(line); if (r != null) _rows.Add(r); }
        }

        private void BuildSearchRows()
        {
            string q = (_query ?? string.Empty).Trim();
            _rows.Add(new Row { Kind = RowKind.Action, Label = q.Length > 0 ? "Search: " + q : "Type to search", Click = OpenSearchKeys });
            if (q.Length == 0) return;
            if (q != _resultsFor)
            {
                _resultsFor = q;
                _results.Clear();
                try { MenuSearch.Find(Pages(), q, _results); }
                catch (Exception e) { Plugin.Log?.LogWarning("Synapse search: " + e.Message); }
            }
            if (_results.Count == 0) { _rows.Add(new Row { Kind = RowKind.Info, Label = "No matches" }); return; }
            foreach (PageLine line in _results) { Row r = ToRow(line); if (r != null) _rows.Add(r); }
        }

        private void StartSearch()
        {
            _searching = true;
            _favorites = false;
            _page = 0;
            OpenSearchKeys();
        }

        private void OpenSearchKeys()
        {
            _searching = true;
            _edit = new TextEdit("Search", _query, 32, "Type to search every tab", q => { _query = q; _page = 0; }, true);
            _dirty = true;
        }

        private void OpenText(PageLine line)
        {
            TextEdit edit = TextEdit.From(line);
            if (edit == null) return;
            _edit = edit;
            _dirty = true;
        }

        /// <summary>Done (saves / shows results) or Cancel (keeps the old text, leaves search).</summary>
        private void FinishKeys(bool save)
        {
            TextEdit edit = _edit;
            if (edit == null) return;
            if (save && !edit.Live) edit.Apply();
            if (!save && edit.Live) { _query = string.Empty; _resultsFor = null; _searching = false; }
            _edit = null;
            _linesKey = null;   // re-read the page so the new text shows
            _pokeDown = true;   // the finger that pressed Done must lift first
            _dirty = true;
        }

        private static int[] EnabledPerTab()
        {
            var counts = new int[SimpleTabs.Tabs.Length];
            try
            {
                foreach (Mod mod in ModRegistry.DiscoveredMods)
                {
                    if (mod == null || !mod.Enabled) continue;
                    int t = SimpleTabs.TabOfCategory(ModRegistry.CategoryOf(mod));
                    if (t >= 0 && t < counts.Length) counts[t]++;
                }
            }
            catch { }
            return counts;
        }

        private static Row ToRow(PageLine line)
        {
            var r = new Row { Label = line.Label, Click = line.Click, Dec = line.Dec, Inc = line.Inc };
            switch (line.Kind)
            {
                case LineKind.Image: return null;
                case LineKind.Header: r.Kind = RowKind.Header; r.Click = null; break;
                case LineKind.Info: r.Kind = RowKind.Info; r.Value = line.ValueText; break;
                case LineKind.On:
                case LineKind.Off:
                    r.Kind = RowKind.Toggle;
                    r.On = line.On;
                    if (ModRegistry.Find(line.Label) != null) r.Mod = line.Label;
                    break;
                case LineKind.Action: r.Kind = RowKind.Action; r.Value = line.ValueText; break;
                default:
                    r.Kind = r.Dec != null || r.Inc != null ? RowKind.Value : (r.Click != null ? RowKind.Action : RowKind.Info);
                    r.Value = line.ValueText;
                    break;
            }
            return r;
        }

        /// <summary>Settings → Synapse: this style's own options.</summary>
        private void BuildOwnSettings()
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            if (_theme != null)
            {
                ConfigEntry<int> t = _theme;
                _rows.Add(new Row
                {
                    Kind = RowKind.Value, Label = "Theme", Value = Th.Name,
                    Dec = () => t.Value = (t.Value + Themes.Length - 1) % Themes.Length,
                    Inc = () => t.Value = (t.Value + 1) % Themes.Length
                });
            }
            if (_size != null)
            {
                ConfigEntry<float> z = _size;
                _rows.Add(new Row
                {
                    Kind = RowKind.Value, Label = "Size", Value = Mathf.RoundToInt(z.Value * 100f).ToString(ci) + "%",
                    Dec = () => z.Value = Mathf.Clamp(Mathf.Round((z.Value - 0.1f) * 10f) / 10f, 0.6f, 1.6f),
                    Inc = () => z.Value = Mathf.Clamp(Mathf.Round((z.Value + 0.1f) * 10f) / 10f, 0.6f, 1.6f)
                });
            }
            _rows.Add(new Row
            {
                Kind = RowKind.Open, Label = "Shader menu", Value = ShaderNames[ShaderIndex],
                Click = () => OpenGroup(ShaderGroup)
            });
            AddSwitch("Hold to open", _holdToOpen);
            AddSwitch("Drop on close", _dropOnClose);
            AddSwitch("Laser pointer", _laserOn);
            AddSwitch("Favorite stars", _stars);
            AddSwitch("Animate", _animate);
            AddChoice("Motion", _motion, MotionNames);
            AddSwitch("Flip side", _flip);
            if (_config != null)
            {
                MenuConfig c = _config;
                _rows.Add(new Row
                {
                    Kind = RowKind.Value, Label = "Menu hand", Value = c.MenuHand.Value == 1 ? "Right" : "Left",
                    Dec = () => c.MenuHand.Value = 1 - Mathf.Clamp(c.MenuHand.Value, 0, 1),
                    Inc = () => c.MenuHand.Value = 1 - Mathf.Clamp(c.MenuHand.Value, 0, 1)
                });
            }
            _rows.Add(new Row { Kind = RowKind.Header, Label = "Menu style" });
            for (int si = 0; si < MenuStyles.Names.Length; si++)
            {
                int style = si;
                bool current = style == Style;
                _rows.Add(new Row
                {
                    Kind = RowKind.Action, Label = MenuStyles.Names[si], Value = current ? "in use" : "",
                    Click = current ? (Action)null : () => _menu.SetMenuStyle(style)
                });
            }
        }

        private void AddSwitch(string label, ConfigEntry<bool> entry)
        {
            if (entry == null) return;
            _rows.Add(new Row { Kind = RowKind.Toggle, Label = label, On = entry.Value, Click = () => entry.Value = !entry.Value });
        }

        /// <summary>Settings → Shader menu: live glass shader and glass look settings.</summary>
        private void BuildShaderMenu()
        {
            _rows.Add(new Row { Kind = RowKind.Header, Label = "Shader" });
            AddChoice("Menu shader", _shader, ShaderNames);
            int style = ShaderIndex;
            bool ready = style == 0 || PostShaders.Find(ShaderKeys[style]) != null;
            string status = style == 0 ? "Classic (no shader)" : ready ? (GlassBackdrop.Live ? "Running" : "Ready") : "Missing (solid fallback)";
            _rows.Add(new Row { Kind = RowKind.Info, Label = "Glass shader", Value = status });

            _rows.Add(new Row { Kind = RowKind.Header, Label = "Glass" });
            AddChoice("Glass tint", _glassTint, GlassTintNames);
            AddValue("Tint strength", _glassTintAmount, 0.05f, 0f, 1f, Percent);
            AddValue("Opacity", _glassOpacity, 0.05f, 0.35f, 1f, Percent);
            AddValue("Clarity", _glassClarity, 0.05f, 0.8f, 1.4f, Percent);
            AddValue("Grain", _glassGrain, 0.005f, 0f, 0.08f, v => (v * 1000f).ToString("0.#", CultureInfo.InvariantCulture));
            AddValue("Glow", _glassGlow, 0.05f, 0f, 1.5f, Percent);
            if (_glassRadius != null)
            {
                ConfigEntry<int> r = _glassRadius;
                _rows.Add(new Row
                {
                    Kind = RowKind.Value, Label = "Corner radius", Value = r.Value.ToString(CultureInfo.InvariantCulture),
                    Dec = () => r.Value = Mathf.Clamp(r.Value - 2, 18, 40),
                    Inc = () => r.Value = Mathf.Clamp(r.Value + 2, 18, 40)
                });
            }
            AddSwitch("Row glass", _rowGlass);
            AddSwitch("Glass sheen", _glassSheen);

            _rows.Add(new Row { Kind = RowKind.Header, Label = "Motion" });
            AddChoice("Menu motion", _motion, MotionNames);
            _rows.Add(new Row { Kind = RowKind.Info, Label = "Motion effects", Value = "hover, press, page slide, cursor" });

            _rows.Add(new Row { Kind = RowKind.Header, Label = "Presets" });
            for (int i = 0; i < GlassPresetNames.Length; i++)
            {
                int preset = i;
                _rows.Add(new Row
                {
                    Kind = RowKind.Action, Label = GlassPresetNames[i], Value = "apply",
                    Click = () => ApplyGlassPreset(preset)
                });
            }
            _rows.Add(new Row { Kind = RowKind.Info, Label = "Preview", Value = "changes apply live" });
        }

        private static string Percent(float v) { return Mathf.RoundToInt(v * 100f).ToString(CultureInfo.InvariantCulture) + "%"; }

        private void AddChoice(string label, ConfigEntry<int> entry, string[] names)
        {
            if (entry == null) return;
            ConfigEntry<int> e = entry;
            _rows.Add(new Row
            {
                Kind = RowKind.Value, Label = label, Value = names[Mathf.Clamp(e.Value, 0, names.Length - 1)],
                Dec = () => e.Value = (e.Value + names.Length - 1) % names.Length,
                Inc = () => e.Value = (e.Value + 1) % names.Length
            });
        }

        private void AddValue(string label, ConfigEntry<float> entry, float step, float min, float max, Func<float, string> fmt)
        {
            if (entry == null) return;
            ConfigEntry<float> e = entry;
            Func<float, float> clamp = v => Mathf.Clamp(Mathf.Round(v / step) * step, min, max);
            _rows.Add(new Row
            {
                Kind = RowKind.Value, Label = label, Value = fmt(clamp(e.Value)),
                Dec = () => e.Value = clamp(e.Value - step),
                Inc = () => e.Value = clamp(e.Value + step)
            });
        }

        private static void SetEntry<T>(ConfigEntry<T> entry, T value) { if (entry != null) entry.Value = value; }

        private void ApplyGlassPreset(int preset)
        {
            switch (preset)
            {
                case 0: // Liquid Glass
                    SetEntry(_shader, 2); SetEntry(_glassTint, 2); SetEntry(_glassTintAmount, 0.62f);
                    SetEntry(_glassOpacity, 0.90f); SetEntry(_glassClarity, 1f); SetEntry(_glassGrain, 0.015f);
                    SetEntry(_glassGlow, 1f); SetEntry(_glassRadius, 34); SetEntry(_rowGlass, true); SetEntry(_glassSheen, true);
                    break;
                case 1: // Polished Glass
                    SetEntry(_shader, 3); SetEntry(_glassTint, 2); SetEntry(_glassTintAmount, 0.58f);
                    SetEntry(_glassOpacity, 0.92f); SetEntry(_glassClarity, 1f); SetEntry(_glassGrain, 0.012f);
                    SetEntry(_glassGlow, 1.1f); SetEntry(_glassRadius, 34); SetEntry(_rowGlass, true); SetEntry(_glassSheen, true);
                    break;
                case 2: // Frosted Purple
                    SetEntry(_shader, 1); SetEntry(_glassTint, 2); SetEntry(_glassTintAmount, 0.55f);
                    SetEntry(_glassOpacity, 0.95f); SetEntry(_glassClarity, 1f); SetEntry(_glassGrain, 0.025f);
                    SetEntry(_glassGlow, 0.8f); SetEntry(_glassRadius, 34); SetEntry(_rowGlass, true); SetEntry(_glassSheen, false);
                    break;
                case 3: // Midnight Clear
                    SetEntry(_shader, 2); SetEntry(_glassTint, 0); SetEntry(_glassTintAmount, 0.40f);
                    SetEntry(_glassOpacity, 0.72f); SetEntry(_glassClarity, 1.05f); SetEntry(_glassGrain, 0.01f);
                    SetEntry(_glassGlow, 1.15f); SetEntry(_glassRadius, 24); SetEntry(_rowGlass, true); SetEntry(_glassSheen, true);
                    break;
                case 4: // Neon Glass
                    SetEntry(_shader, 3); SetEntry(_glassTint, 2); SetEntry(_glassTintAmount, 0.46f);
                    SetEntry(_glassOpacity, 0.82f); SetEntry(_glassClarity, 1.10f); SetEntry(_glassGrain, 0.01f);
                    SetEntry(_glassGlow, 1.4f); SetEntry(_glassRadius, 38); SetEntry(_rowGlass, true); SetEntry(_glassSheen, true);
                    break;
                default: // Classic Solid
                    SetEntry(_shader, 0); SetEntry(_rowGlass, false); SetEntry(_glassSheen, false);
                    break;
            }
            _dirty = true;
        }

        // -----------------------------------------------------------------
        // Glass surfaces
        // -----------------------------------------------------------------
        private int ShaderIndex { get { return _shader != null ? Mathf.Clamp(_shader.Value, 0, ShaderNames.Length - 1) : 0; } }
        private int PanelRadius { get { return _glassRadius != null ? Mathf.Clamp(_glassRadius.Value, 18, 40) : 34; } }
        private int RowRadius { get { return Mathf.Clamp(Mathf.RoundToInt(PanelRadius * 0.47f), 10, 22); } }
        private bool GlassPanels { get { int s = ShaderIndex; return s > 0 && PostShaders.Find(ShaderKeys[s]) != null; } }
        private bool GlassRows { get { return GlassPanels && (_rowGlass == null || _rowGlass.Value); } }

        private Color GlassTintColor(Theme th)
        {
            int t = _glassTint != null ? Mathf.Clamp(_glassTint.Value, 0, GlassTintNames.Length - 1) : 2;
            switch (t)
            {
                case 0: return new Color(0.05f, 0.06f, 0.08f, 1f);
                case 1: return new Color(0.90f, 0.92f, 0.96f, 1f);
                case 3: return new Color(th.On.r, th.On.g, th.On.b, 1f);
                default: return new Color(th.Panel.r, th.Panel.g, th.Panel.b, 1f);
            }
        }

        private Color GlassFaceColor(Color c)
        {
            if (ShaderIndex == 1) { c.a = 1f; return c; }
            float opacity = _glassOpacity != null ? Mathf.Clamp01(_glassOpacity.Value) : 0.90f;
            c.a = Mathf.Clamp01(c.a * opacity);
            return c;
        }

        private static bool StereoOn
        {
            get
            {
                return UnityEngine.XR.XRSettings.isDeviceActive &&
                       UnityEngine.XR.XRSettings.stereoRenderingMode != UnityEngine.XR.XRSettings.StereoRenderingMode.MultiPass;
            }
        }

        private static void SyncStereo(Material m)
        {
            if (m == null) return;
            if (StereoOn) m.EnableKeyword("NONSENSE_XR"); else m.DisableKeyword("NONSENSE_XR");
        }

        private void UpdateGlass()
        {
            if (!_built || !GlassPanels) return;
            GlassBackdrop.Request();
            foreach (Material m in _glassMats.Values) SyncStereo(m);
        }

        private Material GlassMaterial(float w, float h, int radius, bool panel)
        {
            int style = ShaderIndex;
            if (style <= 0) return null;
            Shader shader = PostShaders.Find(ShaderKeys[style]);
            if (shader == null) return null;
            Theme th = Th;
            float opacity = _glassOpacity != null ? Mathf.Clamp01(_glassOpacity.Value) : 0.90f;
            float amount = _glassTintAmount != null ? Mathf.Clamp01(_glassTintAmount.Value) : 0.62f;
            float clarity = _glassClarity != null ? Mathf.Clamp(_glassClarity.Value, 0.5f, 2f) : 1f;
            float grain = _glassGrain != null ? Mathf.Max(0f, _glassGrain.Value) : 0.015f;
            float glow = _glassGlow != null ? Mathf.Max(0f, _glassGlow.Value) : 1f;
            bool sheen = _glassSheen != null && _glassSheen.Value;
            int tintIdx = _glassTint != null ? _glassTint.Value : 2;
            int themeIdx = _theme != null ? _theme.Value : 0;
            int overlay = _screen ? 1 : 0;
            CultureInfo ci = CultureInfo.InvariantCulture;
            string key = style + "|" + Mathf.RoundToInt(w * 10f) + "|" + Mathf.RoundToInt(h * 10f) + "|" + radius + "|" + (panel ? 1 : 0)
                + "|" + tintIdx + "|" + themeIdx + "|" + overlay + "|" + opacity.ToString("0.###", ci) + "|" + amount.ToString("0.###", ci)
                + "|" + clarity.ToString("0.###", ci) + "|" + grain.ToString("0.####", ci) + "|" + glow.ToString("0.###", ci) + "|" + (sheen ? 1 : 0);
            Material m;
            if (_glassMats.TryGetValue(key, out m) && m != null) { _glassUsed.Add(key); return m; }
            m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, name = "SynapseGlass" };
            m.SetColor("_GlassTint", GlassTintColor(th));
            m.SetFloat("_TintAmount", amount);
            m.SetFloat("_Brightness", clarity);
            m.SetFloat("_Grain", grain);
            m.SetFloat("_Overlay", overlay);
            if (style == 1)
            {
                m.SetFloat("_AlphaScale", opacity);
            }
            else
            {
                m.SetVector("_Size", new Vector4(w, h, radius, 0f));
                m.SetVector("_Style", new Vector4(style == 3 && panel ? 2f : 1f, 1f, 1f, 0f));
                m.SetFloat("_Glow", glow);
                m.SetFloat("_Sheen", sheen ? 1f : 0f);
            }
            SyncStereo(m);
            _glassMats[key] = m;
            _glassUsed.Add(key);
            return m;
        }

        /// <summary>A rounded surface: glass when a glass shader is picked, otherwise the flat theme sprite.</summary>
        private Image Surface(string name, float x, float y, float w, float h, int radius, Color face, bool allowGlass, bool panel = false)
        {
            bool glass = allowGlass && (panel ? GlassPanels : GlassRows);
            Material mat = glass ? GlassMaterial(w, h, radius, panel) : null;
            if (mat == null)
                return NonsenseUI.Image(NonsenseUI.TopLeft(name, _parent, x, y, w, h), NonsenseSprites.Rounded(radius), face);
            Color col = GlassFaceColor(face);
            Image img = ShaderIndex == 1
                ? NonsenseUI.Image(NonsenseUI.TopLeft(name, _parent, x, y, w, h), NonsenseSprites.Rounded(radius), col)
                : NonsenseUI.Image(NonsenseUI.TopLeft(name, _parent, x, y, w, h), NonsenseSprites.White(), col, Image.Type.Simple);
            img.material = mat;
            return img;
        }

        private void GlassGc()
        {
            if (_glassMats.Count == 0) return;
            List<string> dead = null;
            foreach (KeyValuePair<string, Material> kv in _glassMats)
            {
                if (_glassUsed.Contains(kv.Key)) continue;
                if (dead == null) dead = new List<string>();
                dead.Add(kv.Key);
            }
            if (dead == null) return;
            for (int i = 0; i < dead.Count; i++)
            {
                Material m;
                if (_glassMats.TryGetValue(dead[i], out m) && m != null) Destroy(m);
                _glassMats.Remove(dead[i]);
            }
        }

        private int PageCount { get { return Mathf.Max(1, (_rows.Count + RowsPerPage - 1) / RowsPerPage); } }

        // Pages wrap around, like the classic menus.
        private void TurnPage(int delta)
        {
            int count = PageCount;
            if (count <= 1) return;
            _page = ((_page + delta) % count + count) % count;
            _dirty = true;
        }

        // -----------------------------------------------------------------
        // Building the view
        // -----------------------------------------------------------------
        private void Refresh()
        {
            if (!_dirty && Time.unscaledTime < _nextCheck) return;
            if (Time.unscaledTime - _lastBuild < 0.05f) return;
            _nextCheck = Time.unscaledTime + 0.25f;

            BuildRows();
            _page = Mathf.Clamp(_page, 0, PageCount - 1);

            var sb = new StringBuilder(256);
            sb.Append(_tab).Append('|').Append(_groupName).Append('|').Append(_page).Append('|').Append(_favorites)
              .Append('|').Append(ModRegistry.EnabledCount).Append('|').Append(_searching).Append('|').Append(_query)
              .Append('|').Append(_edit != null ? _edit.Title + "=" + _edit.Text + (_edit.Shift ? "^" : "") : "")
              .Append('|').Append(_theme != null ? _theme.Value : 0).Append('|').Append(_stars != null && _stars.Value)
              .Append('|').Append(_config != null ? _config.FavoriteMods.Value : "")
              .Append('|').Append(InRoom)
              .Append('|').Append(ShaderIndex).Append('|').Append(_glassTint != null ? _glassTint.Value : 2)
              .Append('|').Append(_glassTintAmount != null ? _glassTintAmount.Value : 0.62f)
              .Append('|').Append(_glassOpacity != null ? _glassOpacity.Value : 0.9f)
              .Append('|').Append(_glassClarity != null ? _glassClarity.Value : 1f)
              .Append('|').Append(_glassGrain != null ? _glassGrain.Value : 0.015f)
              .Append('|').Append(_glassGlow != null ? _glassGlow.Value : 1f)
              .Append('|').Append(PanelRadius).Append('|').Append(_rowGlass != null && _rowGlass.Value)
              .Append('|').Append(_glassSheen != null && _glassSheen.Value)
              .Append('|').Append(MotionIndex).Append('|').Append(_animate != null && _animate.Value)
              .Append('|').Append(_screen ? 1 : 0).Append('|').Append(GlassBackdrop.Live ? 1 : 0);
            foreach (Row r in _rows) sb.Append('|').Append(r.Label).Append(r.Value).Append(r.On ? '1' : '0');
            string sig = sb.ToString();
            if (!_dirty && sig == _signature) return;
            _signature = sig;
            _dirty = false;
            _lastBuild = Time.unscaledTime;
            Build();
            GlassGc();
        }

        private void Build()
        {
            string hoverName = _hover != null ? _hover.Name : null;
            string oldNav = _builtNavKey;
            for (int i = _root.childCount - 1; i >= 0; i--) Destroy(_root.GetChild(i).gameObject);
            _hits.Clear();
            _glassUsed.Clear();
            _hover = null;
            _sticky.Has = false;
            Theme th = Th;

            // The panel: a lighter rim around the fill (glass when a shader is picked).
            int panelR = PanelRadius;
            NonsenseUI.Image(NonsenseUI.TopLeft("Rim", _root, 0f, 0f, W, H), NonsenseSprites.Rounded(panelR + 6), th.Rim);
            _parent = _root;
            Surface("Fill", 6f, 6f, W - 12f, H - 12f, panelR, th.Panel, true, true);

            // Rows, pager, footer and the keyboard live in one group so a page
            // change can slide and fade them in together.
            _content = NonsenseUI.TopLeft("Content", _root, 0f, 0f, W, H);
            _contentGroup = _content.gameObject.AddComponent<CanvasGroup>();
            _contentGroup.blocksRaycasts = false;
            _contentGroup.interactable = false;

            if (_edit != null)
            {
                _parent = _content;
                BuildKeyboard(th);
            }
            else
            {
                // Top: Disconnect | Return | search (static while the rows animate).
                _parent = _root;
                float sw = 76f, bw = (W - 2f * M - sw - 20f) * 0.5f;
                Button("Dc", M, TopY, bw, TopH, "Disconnect", InRoom ? (Action)Disconnect : null, th.Btn, th.BtnHi, 25f, !InRoom);
                Button("Ret", M + bw + 10f, TopY, bw, TopH, "Return", AtHome && !_screen ? null : (Action)Back, th.Btn, th.BtnHi, 27f, AtHome && !_screen);
                Image sb = Button("Find", W - M - sw, TopY, sw, TopH, "", StartSearch, th.Btn, th.BtnHi, 25f, false);
                if (sb != null) Icon("FindI", SynapseArt.Search(), W - M - sw + (sw - 34f) * 0.5f, TopY + (TopH - Shade - 34f) * 0.5f, 34f, th.Text);

                _parent = _content;
                // Rows of this page.
                int start = _page * RowsPerPage;
                int end = Mathf.Min(_rows.Count, start + RowsPerPage);
                if (_rows.Count == 0) Lbl("Empty", "Nothing here yet.", 26f, th.Dim, M, RowsY, W - 2f * M, RowH, TextAlignmentOptions.Center);
                for (int i = start; i < end; i++) BuildRow(th, _rows[i], i, RowsY + (i - start) * RowStep);

                // Bottom: big < and > page buttons.
                float half = (W - 2f * M - 10f) * 0.5f;
                bool pages = PageCount > 1;
                Button("Prev", M, BottomY, half, BottomH, "<", pages ? (Action)(() => TurnPage(-1)) : null, th.Btn, th.BtnHi, 34f, !pages);
                Button("Next", M + half + 10f, BottomY, half, BottomH, ">", pages ? (Action)(() => TurnPage(1)) : null, th.Btn, th.BtnHi, 34f, !pages);

                // Footer: where you are, and the page number in the corner.
                Lbl("Where", Where(), 19f, th.Dim, M + 10f, FootY, W - 2f * M - 110f, FootH, TextAlignmentOptions.MidlineLeft);
                Lbl("Page", (_page + 1) + "/" + PageCount, 19f, th.Dim, W - M - 100f, FootY, 90f, FootH, TextAlignmentOptions.MidlineRight);
            }
            _parent = _root;

            // A new page/tab/group/keyboard slides in; value or toggle rebuilds don't.
            string navKey = _tab + "|" + _groupName + "|" + _page + "|" + _favorites + "|" + _searching + "|" + (_edit != null ? _edit.Title : "");
            if (navKey != oldNav)
            {
                _builtNavKey = navKey;
                _pageAnimAt = Time.unscaledTime;
            }
            else _builtNavKey = navKey;

            // Keep hover and the press pulse on the same control across a rebuild.
            if (navKey == oldNav && hoverName != null)
            {
                for (int i = 0; i < _hits.Count; i++)
                    if (_hits[i].Name == hoverName) { _hover = _hits[i]; _hover.HoverT = 1f; break; }
            }
            if (_pulseName != null && Time.unscaledTime - _pulseAt < 0.25f)
            {
                for (int i = 0; i < _hits.Count; i++)
                    if (_hits[i].Name == _pulseName) { _hits[i].PulseAt = _pulseAt; break; }
            }
            _pulseName = null;
        }

        private void BuildRow(Theme th, Row r, int i, float y)
        {
            string n = "R" + i;
            float x = M, w = W - 2f * M;
            if (r.Kind == RowKind.Header)
            {
                Lbl(n + "H", (r.Label ?? string.Empty).ToUpperInvariant(), 22f, th.Dim, x, y + 10f, w, RowH - 14f, TextAlignmentOptions.Center, true);
                return;
            }

            bool hasStar = r.Kind == RowKind.Toggle && r.Mod != null && _stars != null && _stars.Value;
            bool isValue = r.Kind == RowKind.Value;
            const float side = 70f;   // room kept at both ends so the label stays centred
            Action click = r.Click;
            if (isValue && click == null) click = r.Inc;
            bool info = r.Kind == RowKind.Info || click == null;

            Color face = r.Kind == RowKind.Toggle && r.On ? th.On : th.Btn;
            Color over = r.Kind == RowKind.Toggle && r.On ? th.OnHi : th.BtnHi;
            Button(n, x, y, w, RowH, "", info ? null : click, face, over, 28f, false, info);

            string label = r.Label ?? string.Empty;
            string text;
            switch (r.Kind)
            {
                case RowKind.Value:
                case RowKind.Info:
                    text = string.IsNullOrEmpty(r.Value) ? label : label + ": " + r.Value;
                    break;
                case RowKind.Action:
                case RowKind.Open:
                    text = string.IsNullOrEmpty(r.Value) ? label : label + "  <size=70%><color=#" + ColorUtility.ToHtmlStringRGB(th.Dim) + ">" + r.Value + "</color></size>";
                    break;
                default:
                    text = label;
                    break;
            }
            TextMeshProUGUI t = Lbl(n + "T", text, 29f, info && r.Kind == RowKind.Info ? th.Dim : th.Text, x + side, y, w - 2f * side, RowH - Shade, TextAlignmentOptions.Center);
            t.enableAutoSizing = true; t.fontSizeMin = 16f; t.fontSizeMax = 29f;

            if (r.Kind == RowKind.Open)
                Lbl(n + "C", "\u203A", 40f, th.Dim, x + w - side, y, side - 14f, RowH - Shade, TextAlignmentOptions.Center);

            float sb = 50f, sy = y + (RowH - Shade - sb) * 0.5f;
            if (isValue)
            {
                // The < and > pieces sit on top of the row.
                if (r.Dec != null) Button(n + "D", x + 10f, sy, sb, sb, "<", r.Dec, th.Small, th.SmallHi, 26f, false, false, 12, 3f);
                if (r.Inc != null) Button(n + "I", x + w - 10f - sb, sy, sb, sb, ">", r.Inc, th.Small, th.SmallHi, 26f, false, false, 12, 3f);
            }
            if (hasStar)
            {
                string mod = r.Mod;
                bool pinned = Favorites.Contains(mod);
                // A clear hit square around the star (on top of the row).
                float hs = 60f, hx = x + w - hs - 4f, hy = y + (RowH - Shade - hs) * 0.5f;
                RectTransform hr = NonsenseUI.TopLeft(n + "S", _parent, hx, hy, hs, hs);
                Image hi = NonsenseUI.Image(hr, NonsenseSprites.Rounded(12), new Color(1f, 1f, 1f, 0f));
                Icon(n + "SI", SynapseArt.Star(pinned), hx + (hs - 40f) * 0.5f, hy + (hs - 40f) * 0.5f, 40f, pinned ? new Color(1f, 0.86f, 0.35f, 1f) : th.Text);
                _hits.Add(new Hit
                {
                    Name = n + "S", X = hx, Y = hy, Bw = hs, Bh = hs, FaceW = hs, FaceH = hs, Img = hi, Rect = hr,
                    Base = new Color(1f, 1f, 1f, 0f), Over = new Color(1f, 1f, 1f, 0.16f),
                    Click = () => { Favorites.Toggle(mod); _favKey = null; _dirty = true; }
                });
            }
        }

        /// <summary>The keyboard: the text box, the keys, then Cancel and Done on top.</summary>
        private void BuildKeyboard(Theme th)
        {
            TextEdit edit = _edit;
            float half = (W - 2f * M - 10f) * 0.5f;
            int found = edit.Live ? CountResults(edit.Text) : -1;
            string done = edit.Live ? (found > 0 ? "Show " + found : "Done") : "Done";
            Button("Cancel", M, TopY, half, TopH, "Cancel", () => FinishKeys(false), th.Btn, th.BtnHi, 27f, false);
            Button("Done", M + half + 10f, TopY, half, TopH, done, () => FinishKeys(true), th.On, th.OnHi, 27f, false);

            float x = M, w = W - 2f * M, y = RowsY;
            Surface("Field", x, y, w, 80f, RowRadius, th.Lip, true);
            Lbl("FieldTitle", edit.Title, 17f, th.Dim, x + 18f, y + 6f, w - 36f, 22f, TextAlignmentOptions.TopLeft);
            Lbl("FieldT", edit.Shown(ColorUtility.ToHtmlStringRGB(th.OnHi)), 29f, edit.Empty ? th.Dim : th.Text, x + 18f, y + 24f, w - 36f, 52f, TextAlignmentOptions.MidlineLeft);
            y += 94f;

            const float gap = 9f, kh = 70f;
            string[] rows = TextEdit.Rows;
            int most = 1;
            foreach (string row in rows) most = Mathf.Max(most, row.Length);
            float kw = (w - gap * (most - 1)) / most;
            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                float rowW = row.Length * kw + (row.Length - 1) * gap;
                float kx = x + (w - rowW) * 0.5f;
                for (int k = 0; k < row.Length; k++)
                {
                    Key("K" + r + "_" + k, kx, y, kw, kh, edit.Label(row[k]), row[k].ToString(), false, th);
                    kx += kw + gap;
                }
                y += kh + gap;
            }
            float q = (w - gap * 3f) / 4f;
            Key("KSh", x, y, q, kh, "Shift", "SHIFT", edit.Shift, th);
            Key("KSp", x + q + gap, y, q, kh, "Space", "SPACE", false, th);
            Key("KDel", x + 2f * (q + gap), y, q, kh, "Delete", "DEL", false, th);
            Key("KClr", x + 3f * (q + gap), y, q, kh, "Clear", "CLEAR", false, th);
            y += kh + 16f;
            string hint = edit.Live ? (found == 0 && !edit.Empty ? "No matches yet" : found > 0 ? found + (found == 1 ? " match" : " matches") : "Finds every mod and setting")
                                    : "Done saves, Cancel keeps the old text";
            Lbl("Hint", hint, 21f, th.Dim, x, y, w, 34f, TextAlignmentOptions.Center);
        }

        private int CountResults(string text)
        {
            string q = (text ?? string.Empty).Trim();
            if (q.Length == 0) return -1;
            if (q != _resultsFor)
            {
                _resultsFor = q;
                _results.Clear();
                try { MenuSearch.Find(Pages(), q, _results); }
                catch { }
            }
            int n = 0;
            foreach (PageLine l in _results) if (l.Kind != LineKind.Header) n++;
            return n;
        }

        private void Key(string name, float x, float y, float w, float h, string label, string key, bool selected, Theme th)
        {
            Button(name, x, y, w, h, label, () => { if (_edit != null) { _edit.Press(key); _dirty = true; } },
                selected ? th.On : th.Btn, selected ? th.OnHi : th.BtnHi, label.Length > 1 ? 22f : 28f, false, false, 12, 4f);
        }

        /// <summary>
        /// A raised button: a darker lip under a rounded face. Null click = not
        /// pressable (<paramref name="dim"/> greys the label). Returns the face.
        /// </summary>
        private Image Button(string name, float x, float y, float w, float h, string label, Action click, Color face, Color over,
            float textSize, bool dim, bool flat = false, int radius = -1, float lip = Shade)
        {
            Theme th = Th;
            if (radius < 0) radius = RowRadius;
            NonsenseUI.Image(NonsenseUI.TopLeft(name + "L", _parent, x, y, w, h), NonsenseSprites.Rounded(radius), th.Lip);
            Color faceCol = flat ? Color.Lerp(face, th.Panel, 0.35f) : face;
            bool glass = GlassRows;
            Image img = Surface(name, x, y, w, h - lip, radius, faceCol, true);
            if (!string.IsNullOrEmpty(label))
            {
                TextMeshProUGUI t = Lbl(name + "T", label, textSize, dim ? th.Dim : th.Text, x + 6f, y, w - 12f, h - lip, TextAlignmentOptions.Center);
                if (dim) t.alpha = 0.6f;
            }
            if (click != null)
            {
                Color baseCol = glass ? GlassFaceColor(faceCol) : faceCol;
                Color overCol = glass ? GlassFaceColor(over) : over;
                _hits.Add(new Hit
                {
                    Name = name, X = x, Y = y, Bw = w, Bh = h, FaceW = w, FaceH = h - lip,
                    Click = click, Img = img, Rect = img.rectTransform, Base = baseCol, Over = overCol
                });
            }
            return img;
        }

        private void Icon(string name, Sprite sprite, float x, float y, float size, Color color)
        {
            NonsenseUI.Image(NonsenseUI.TopLeft(name, _parent, x, y, size, size), sprite, color, Image.Type.Simple);
        }

        private TextMeshProUGUI Lbl(string name, string text, float size, Color color, float x, float y, float w, float h,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
        {
            TextMeshProUGUI label = NonsenseUI.Label(_parent, name, text, size, color, x, y, w, h, align, bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = true;
            label.raycastTarget = false;
            return label;
        }

        private static bool InRoom { get { return NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom; } }

        private void Disconnect()
        {
            if (InRoom) NetworkSystem.Instance.ReturnToSinglePlayer();
            _dirty = true;
        }

        // -----------------------------------------------------------------
        // Pointer
        // -----------------------------------------------------------------
        private bool PointerFrame(bool inside, Vector2 local, bool pressed)
        {
            float tx = local.x + W * 0.5f, ty = H * 0.5f - local.y;
            Hit found = null;
            if (inside)
            {
                // Steady Aim's Button help: sticky hover and a little reach past the edges.
                int index = SteadyAim.Pick(_hits, RectOfHit, new Vector2(tx, ty), true, 24f, ref _sticky);
                found = index >= 0 ? _hits[index] : null;
            }
            else _sticky.Has = false;
            _hover = found;
            if (pressed && found != null && found.Click != null && SteadyAim.AllowPress(ref _lastPress))
            {
                found.PulseAt = Time.unscaledTime;
                _pulseName = found.Name;
                _pulseAt = found.PulseAt;
                MenuEvents.RaiseClicked();
                try { found.Click(); } catch (Exception e) { Plugin.Log?.LogWarning("Synapse click: " + e.Message); }
                _dirty = true;
                _nextCheck = 0f;
                return true;
            }
            return false;
        }

        private bool RayToPanel(Vector3 origin, Vector3 direction, out Vector3 hitWorld, out Vector2 local)
        {
            hitWorld = origin + direction; local = Vector2.zero;
            if (_panel == null) return false;
            Vector3 lo = _panel.InverseTransformPoint(origin);
            Vector3 ld = _panel.InverseTransformVector(direction);
            if (Mathf.Abs(ld.z) < 1e-6f) return false;
            float t = -lo.z / ld.z;
            if (t <= 0f) return false;
            Vector3 p = lo + ld * t;
            if (Mathf.Abs(p.x) > W * 0.5f || Mathf.Abs(p.y) > H * 0.5f) return false;
            hitWorld = _panel.TransformPoint(p);
            local = new Vector2(p.x, p.y);
            return true;
        }

        private void VrInput_()
        {
            if (GorillaTagger.Instance == null || _vis < 0.5f) { HideLaser(); return; }
            bool otherLeft = RightHanded;   // the pressing hand is the one not holding the menu
            Transform other = OtherHand, holder = MenuHand;

            // Touch to press: the tip of a finger touching the panel presses what's under it.
            // Held: the free hand. Floating (typing / search): either hand.
            if (PokeFrame(other, otherLeft) || (Floating && PokeFrame(holder, !otherLeft))) return;
            _pokeDown = false;

            // Thumbstick flick up / down turns the page.
            Vector2 stick = otherLeft ? VrInput.LeftStick() : VrInput.RightStick();
            bool flick = Mathf.Abs(stick.y) > 0.6f;
            if (flick && !_stickHeld && !Typing) TurnPage(stick.y > 0f ? -1 : 1);
            _stickHeld = Mathf.Abs(stick.y) > 0.35f && (_stickHeld || flick);

            if (_laserOn == null || !_laserOn.Value || other == null)
            {
                PointerFrame(false, Vector2.zero, false);
                HideLaser();
                return;
            }

            ControllerInputPoller poller = ControllerInputPoller.instance;
            float trigger = poller != null ? (otherLeft ? poller.leftControllerIndexFloat : poller.rightControllerIndexFloat) : 0f;
            bool bound = VrInput.Held(otherLeft ? VrButton.LeftTrigger : VrButton.RightTrigger);
            VrPointerRay.Get(other, otherLeft, PlayerScale, out Vector3 raw, out Vector3 pointerDirection);
            if (!_hasSmooth) _aim.Reset();
            _aim.Update(raw, pointerDirection, bound ? 1f : trigger, 18f, false);
            _hasSmooth = true;
            Vector3 origin = _aim.Origin, direction = _aim.Direction;
            bool click = bound || trigger > (_down ? 0.35f : 0.6f);
            bool pressed = click && !_down;
            _down = click;

            bool onPanel = RayToPanel(origin, direction, out Vector3 hitWorld, out Vector2 local);
            if (PointerFrame(onPanel, local, pressed)) Buzz(otherLeft, 0.3f);
            DrawLaser(origin, onPanel ? hitWorld : origin + direction * (0.6f * PlayerScale), onPanel, click);
            UpdateCursor(onPanel, local, _hover != null, click);
        }

        /// <summary>True while this hand is close enough to the panel to press it (the laser steps aside).</summary>
        private bool PokeFrame(Transform hand, bool left)
        {
            if (hand == null || _panel == null) return false;
            Vector3 tip = hand.TransformPoint(new Vector3(0f, -0.1f, 0f));
            Vector3 l = _panel.InverseTransformPoint(tip);
            float depth = Mathf.Abs(l.z) * Mathf.Abs(_panel.lossyScale.z);
            bool inside = Mathf.Abs(l.x) <= W * 0.5f + 20f && Mathf.Abs(l.y) <= H * 0.5f + 20f;
            float s = PlayerScale;
            if (!inside || depth > 0.08f * s) return false;
            // Lift a little further than the touch distance before the next press (shaky fingers).
            bool touching = depth < (_pokeDown ? 0.04f : 0.02f) * s;
            bool pressed = touching && !_pokeDown;
            _pokeDown = touching;
            var local = new Vector2(l.x, l.y);
            if (PointerFrame(true, local, pressed)) Buzz(left, 0.35f);
            HideLaser();
            UpdateCursor(true, local, _hover != null, touching);
            return true;
        }

        private void ScreenInput()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            KeepCursorFree();
            if (_scaler != null && Mathf.Abs(_scaler.scaleFactor - ScreenScale) > 0.001f) _scaler.scaleFactor = ScreenScale;

            Vector2 screen = mouse.position.ReadValue();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_panel, screen, null, out Vector2 local);
            bool inside = Mathf.Abs(local.x) <= W * 0.5f && Mathf.Abs(local.y) <= H * 0.5f;
            bool click = mouse.leftButton.isPressed;
            bool pressed = click && !_down;
            _down = click;
            if (RightClickMenu.Busy) { PointerFrame(false, local, false); return; }
            PointerFrame(inside, local, pressed);

            float wheel = mouse.scroll.ReadValue().y;
            if (inside && Mathf.Abs(wheel) > 0.01f && !Typing) TurnPage(wheel > 0f ? -1 : 1);
        }

        private static void Buzz(bool left, float strength)
        {
            if (GorillaTagger.Instance != null) GorillaTagger.Instance.StartVibration(left, strength, 0.03f);
        }

        private void DrawLaser(Vector3 from, Vector3 to, bool hit, bool pressed)
        {
            if (!_open) { HideLaser(); return; }
            if (_laser == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
                var go = new GameObject("NonsenseSynapseLaser");
                if (Plugin.Root != null) go.transform.SetParent(Plugin.Root.transform, false);
                _laser = go.AddComponent<LineRenderer>();
                _laser.positionCount = 2; _laser.useWorldSpace = true; _laser.numCapVertices = 6;
                _laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _laser.receiveShadows = false;
                _laser.sharedMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            Color c = Th.OnHi;
            float width = 0.006f * PlayerScale;
            _laser.enabled = true;
            _laser.SetPosition(0, from); _laser.SetPosition(1, to);
            _laser.startColor = new Color(c.r, c.g, c.b, hit ? 0.35f : 0.18f);
            _laser.endColor = new Color(c.r, c.g, c.b, hit ? (pressed ? 1f : 0.8f) : 0f);
            _laser.startWidth = width * 0.7f; _laser.endWidth = hit ? width : width * 0.4f;
        }

        private void HideLaser()
        {
            if (_laser != null) _laser.enabled = false;
            UpdateCursor(false, Vector2.zero, false, false);
        }

        private void UpdateCursor(bool show, Vector2 local, bool hot, bool pressed)
        {
            if (!show)
            {
                FixedPointer.Hide(this);
                _cursorInit = false;
                _cursorHot = 0f;
                _cursorPress = 0f;
                if (_cursorRect != null && _cursorRect.gameObject.activeSelf) _cursorRect.gameObject.SetActive(false);
                return;
            }
            bool motion = MotionIndex != 4;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!_cursorInit)
            {
                _cursorLocal = local;
                _cursorHot = hot ? 1f : 0f;
                _cursorPress = pressed ? 1f : 0f;
                _cursorInit = true;
            }
            else if (motion)
            {
                _cursorLocal = Vector2.Lerp(_cursorLocal, local, 1f - Mathf.Exp(-34f * dt));
                _cursorHot = Mathf.Lerp(_cursorHot, hot ? 1f : 0f, 1f - Mathf.Exp(-18f * dt));
                _cursorPress = Mathf.Lerp(_cursorPress, pressed ? 1f : 0f, 1f - Mathf.Exp(-24f * dt));
            }
            else
            {
                _cursorLocal = local;
                _cursorHot = hot ? 1f : 0f;
                _cursorPress = pressed ? 1f : 0f;
            }
            if (_panel != null)
                FixedPointer.Show(this, _panel.TransformPoint(new Vector3(_cursorLocal.x, _cursorLocal.y, 0f)),
                    true, hot, pressed, Th.OnHi);
            if (_cursorRect == null) return;
            if (!_cursorRect.gameObject.activeSelf) _cursorRect.gameObject.SetActive(true);
            float d = 20f * Mathf.Lerp(1f, 1.3f, _cursorHot) * Mathf.Lerp(1f, 0.8f, _cursorPress);
            float tx = _cursorLocal.x + W * 0.5f, ty = H * 0.5f - _cursorLocal.y;
            _cursorRect.anchoredPosition = new Vector2(tx - d * 0.5f, -(ty - d * 0.5f));
            _cursorRect.sizeDelta = new Vector2(d, d);
            _cursorRing.color = Color.Lerp(new Color(0f, 0f, 0f, 0.5f), Th.On, _cursorHot);
            _cursorRect.SetAsLastSibling();
        }

        // -----------------------------------------------------------------
        // Modes and setup
        // -----------------------------------------------------------------
        private void ApplyMode(bool screen)
        {
            if (_canvas == null) return;
            _screen = screen;
            _dirty = true;
            if (screen)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.worldCamera = null;
                if (_scaler != null) { _scaler.enabled = true; _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; _scaler.scaleFactor = ScreenScale; }
                _canvasRect.localScale = Vector3.one;
                _panel.anchoredPosition = Vector2.zero;
                _dropping = false;
                HideLaser();
                FreeCursor();
            }
            else
            {
                _canvas.renderMode = RenderMode.WorldSpace;
                _canvas.worldCamera = NonsenseMenuBehaviour.ResolveViewCamera();
                if (_scaler != null) _scaler.enabled = false;
                _canvasRect.sizeDelta = new Vector2(W, H);
                _panel.anchoredPosition = Vector2.zero;
                RestoreCursor();
                PlaceVr(true);
            }
        }

        private static float ScreenScale
        {
            get { return Mathf.Clamp(Mathf.Min(Screen.width * 0.9f / W, Screen.height * 0.9f / H), 0.35f, 1.6f); }
        }

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            var go = new GameObject("NonsenseSynapseMenu");
            if (Plugin.Root != null) go.transform.SetParent(Plugin.Root.transform, false);
            _canvasRect = go.AddComponent<RectTransform>();
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 112;
            _scaler = go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            _canvasRect.sizeDelta = new Vector2(W, H);

            _panel = NonsenseUI.Rect("Panel", _canvasRect);
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.sizeDelta = new Vector2(W, H);
            _panel.anchoredPosition = Vector2.zero;
            _root = NonsenseUI.TopLeft("Root", _panel, 0f, 0f, W, H);

            _cursorRect = NonsenseUI.TopLeft("Cursor", _panel, 0f, 0f, 20f, 20f);
            RectTransform fill = NonsenseUI.Rect("Fill", _cursorRect);
            NonsenseUI.Stretch(fill);
            NonsenseUI.Image(fill, NonsenseSprites.Circle(), Color.white, Image.Type.Simple);
            RectTransform ring = NonsenseUI.Rect("Ring", _cursorRect);
            NonsenseUI.Stretch(ring);
            _cursorRing = NonsenseUI.Image(ring, NonsenseSprites.CircleRing(2f), new Color(0f, 0f, 0f, 0.5f), Image.Type.Simple);
            _cursorRect.gameObject.SetActive(false);

            _panel.gameObject.SetActive(false);
        }

        private void FreeCursor()
        {
            if (!_cursorSaved) { _savedLock = Cursor.lockState; _savedVisible = Cursor.visible; _cursorSaved = true; }
            KeepCursorFree();
        }

        private static void KeepCursorFree()
        {
            if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        private void RestoreCursor()
        {
            if (!_cursorSaved) return;
            Cursor.lockState = _savedLock; Cursor.visible = _savedVisible; _cursorSaved = false;
        }

        // Controller highlight navigation (PadNav): every clickable box, in screen pixels.
        private void OnEnable() { PadNav.Register(this); }

        bool IPadNavSource.PadNavOpen { get { return _open && _screen && _built && _vis > 0.5f; } }

        void IPadNavSource.PadNavTargets(List<Rect> screenRects)
        {
            if (_panel == null) return;
            for (int i = 0; i < _hits.Count; i++)
            {
                Hit h = _hits[i];
                if (h == null || h.Click == null) continue;
                Vector2 a = PadNav.ScreenPoint(_panel, _canvas, new Vector2(h.X - W * 0.5f, H * 0.5f - (h.Y + h.Bh)));
                Vector2 b = PadNav.ScreenPoint(_panel, _canvas, new Vector2(h.X + h.Bw - W * 0.5f, H * 0.5f - h.Y));
                screenRects.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)));
            }
        }
    }
}
