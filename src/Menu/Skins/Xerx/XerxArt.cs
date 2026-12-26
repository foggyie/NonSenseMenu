using System.Collections.Generic;
using UnityEngine;

namespace NonsenseMenu.Menu.Skins
{
    /// <summary>
    /// Stroke icons and small procedural pictures for the Xerx menu. Icons
    /// are drawn once as signed-distance shapes on a 24-unit grid (y down)
    /// with a soft edge, then tinted by the Image.
    /// </summary>
    internal static class XerxArt
    {
        private const int Size = 96;
        private const float Px = Size / 24f;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private delegate float Sdf(float x, float y);

        internal static Sprite Logo() { return Get("logo", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 8.6f, 0.9f), Mathf.Min(LineD(x, y, 8.5f, 8.5f, 15.5f, 15.5f, 0.9f), LineD(x, y, 15.5f, 8.5f, 8.5f, 15.5f, 0.9f)))); }
        internal static Sprite Hand() { return Get("hand", (x, y) => Mathf.Min(Min(BoxD(x, y, 6f, 9f, 16f, 20f, 3f), BoxD(x, y, 8f, 3f, 10f, 11f, 1f)), Mathf.Min(BoxD(x, y, 10.5f, 2f, 12.5f, 11f, 1f), Mathf.Min(BoxD(x, y, 13f, 3f, 15f, 11f, 1f), BoxD(x, y, 15f, 9f, 21f, 13f, 2f))))); }
        internal static Sprite Refresh() { return Get("refresh", (x, y) => Mathf.Min(ArcD(x, y, 12f, 12f, 7f, 0.95f, 30f, 165f), Mathf.Min(ArcD(x, y, 12f, 12f, 7f, 0.95f, 210f, 345f), Mathf.Min(LineD(x, y, 16f, 3f, 19.5f, 7f, 0.85f), LineD(x, y, 19.5f, 7f, 15.5f, 8.5f, 0.85f))))); }
        internal static Sprite Login() { return Get("login", (x, y) => Mathf.Min(BoxStroke(x, y, 4f, 4f, 13f, 20f, 2f, 0.85f), Mathf.Min(LineD(x, y, 9f, 12f, 21f, 12f, 0.9f), Mathf.Min(LineD(x, y, 16.5f, 7.5f, 21f, 12f, 0.9f), LineD(x, y, 16.5f, 16.5f, 21f, 12f, 0.9f))))); }
        internal static Sprite Logout() { return Get("logout", (x, y) => Mathf.Min(BoxStroke(x, y, 11f, 4f, 20f, 20f, 2f, 0.85f), Mathf.Min(LineD(x, y, 15f, 12f, 3f, 12f, 0.9f), Mathf.Min(LineD(x, y, 7.5f, 7.5f, 3f, 12f, 0.9f), LineD(x, y, 7.5f, 16.5f, 3f, 12f, 0.9f))))); }
        internal static Sprite Sparkles() { return Get("sparkles", (x, y) => Mathf.Min(Star(x, y, 12f, 11f, 5f), Mathf.Min(Star(x, y, 18.5f, 5.5f, 2.2f), Star(x, y, 5.5f, 18.5f, 1.7f)))); }
        internal static Sprite Camera() { return Get("camera", (x, y) => Mathf.Min(BoxStroke(x, y, 3f, 7f, 21f, 19f, 2.5f, 0.85f), Mathf.Min(Ring(x, y, 12f, 13f, 3.4f, 0.85f), Mathf.Min(LineD(x, y, 8f, 7f, 9.5f, 4.5f, 0.85f), LineD(x, y, 9.5f, 4.5f, 14.5f, 4.5f, 0.85f))))); }
        internal static Sprite Music() { return Get("music", (x, y) => Mathf.Min(Ring(x, y, 7f, 17f, 2.8f, 0.9f), Mathf.Min(Ring(x, y, 17f, 15f, 2.8f, 0.9f), Mathf.Min(LineD(x, y, 9.4f, 17f, 9.4f, 5f, 0.9f), Mathf.Min(LineD(x, y, 19.4f, 15f, 19.4f, 3f, 0.9f), LineD(x, y, 9.4f, 5f, 19.4f, 3f, 1.2f)))))); }
        internal static Sprite Globe() { return Get("globe", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 8.6f, 0.85f), Mathf.Min(LineD(x, y, 3.6f, 12f, 20.4f, 12f, 0.7f), Mathf.Min(ArcD(x, y, 12f, 12f, 8.4f, 0.7f, 0f, 360f), Mathf.Min(LineD(x, y, 12f, 3.4f, 12f, 20.6f, 0.7f), ArcD(x, y, 12f, 12f, 4f, 0.6f, 0f, 360f)))))); }
        internal static Sprite PlayPause() { return Get("playpause", (x, y) => Mathf.Min(Tri(x, y, 4f, 5f, 4f, 19f, 12f, 12f), Mathf.Min(BoxD(x, y, 14f, 5f, 16.5f, 19f, 0.7f), BoxD(x, y, 18.5f, 5f, 21f, 19f, 0.7f)))); }
        internal static Sprite Play() { return Get("play", (x, y) => Tri(x, y, 7f, 4.5f, 7f, 19.5f, 20f, 12f)); }
        internal static Sprite Pause() { return Get("pause", (x, y) => Mathf.Min(BoxD(x, y, 6f, 4f, 10f, 20f, 1f), BoxD(x, y, 14f, 4f, 18f, 20f, 1f))); }
        internal static Sprite Prev() { return Get("prev", (x, y) => Mathf.Min(Tri(x, y, 19f, 5f, 19f, 19f, 9f, 12f), BoxD(x, y, 5f, 5f, 7.5f, 19f, 0.7f))); }
        internal static Sprite Next() { return Get("next", (x, y) => Mathf.Min(Tri(x, y, 5f, 5f, 5f, 19f, 15f, 12f), BoxD(x, y, 16.5f, 5f, 19f, 19f, 0.7f))); }
        internal static Sprite Replay() { return Get("replay", (x, y) => Mathf.Min(ArcD(x, y, 12f, 12f, 7f, 0.9f, 55f, 340f), Mathf.Min(LineD(x, y, 6f, 5f, 4.5f, 10f, 0.9f), LineD(x, y, 4.5f, 10f, 9.5f, 9f, 0.9f)))); }
        internal static Sprite Plus() { return Get("plus", (x, y) => Mathf.Min(LineD(x, y, 12f, 5f, 12f, 19f, 0.95f), LineD(x, y, 5f, 12f, 19f, 12f, 0.95f))); }
        internal static Sprite Check() { return Get("check", (x, y) => Mathf.Min(LineD(x, y, 4.5f, 12.5f, 10f, 18f, 1f), LineD(x, y, 10f, 18f, 19.5f, 6.5f, 1f))); }
        internal static Sprite Left() { return Get("left", (x, y) => Mathf.Min(LineD(x, y, 14.5f, 5.5f, 7.5f, 12f, 1f), LineD(x, y, 7.5f, 12f, 14.5f, 18.5f, 1f))); }
        internal static Sprite Right() { return Get("right", (x, y) => Mathf.Min(LineD(x, y, 9.5f, 5.5f, 16.5f, 12f, 1f), LineD(x, y, 16.5f, 12f, 9.5f, 18.5f, 1f))); }
        internal static Sprite Down() { return Get("down", (x, y) => Mathf.Min(LineD(x, y, 5.5f, 9.5f, 12f, 16.5f, 1f), LineD(x, y, 12f, 16.5f, 18.5f, 9.5f, 1f))); }
        internal static Sprite Search() { return Get("search", (x, y) => Mathf.Min(Ring(x, y, 10.5f, 10.5f, 6f, 0.9f), LineD(x, y, 15f, 15f, 20f, 20f, 1f))); }
        internal static Sprite Mic() { return Get("mic", (x, y) => Mathf.Min(BoxStroke(x, y, 9f, 3f, 15f, 13f, 3f, 0.9f), Mathf.Min(ArcD(x, y, 12f, 11f, 6.5f, 0.85f, 20f, 160f), Mathf.Min(LineD(x, y, 12f, 17.5f, 12f, 21f, 0.85f), LineD(x, y, 8.5f, 21f, 15.5f, 21f, 0.85f))))); }
        internal static Sprite Mute() { return Get("mute", (x, y) => Mathf.Min(BoxD(x, y, 3f, 9.5f, 7f, 14.5f, 1f), Mathf.Min(LineD(x, y, 7f, 12f, 13f, 7f, 0.9f), Mathf.Min(LineD(x, y, 7f, 12f, 13f, 17f, 0.9f), Mathf.Min(LineD(x, y, 16f, 9f, 21f, 15f, 0.9f), LineD(x, y, 21f, 9f, 16f, 15f, 0.9f)))))); }
        internal static Sprite Speaker() { return Get("speaker", (x, y) => Mathf.Min(BoxD(x, y, 3f, 9.5f, 7f, 14.5f, 1f), Mathf.Min(LineD(x, y, 7f, 12f, 13f, 7f, 0.9f), Mathf.Min(LineD(x, y, 7f, 12f, 13f, 17f, 0.9f), Mathf.Min(ArcD(x, y, 13f, 12f, 4f, 0.8f, -55f, 55f), ArcD(x, y, 13f, 12f, 8f, 0.8f, -50f, 50f)))))); }
        internal static Sprite Flag() { return Get("flag", (x, y) => Mathf.Min(LineD(x, y, 5f, 3f, 5f, 21f, 0.95f), Mathf.Min(LineD(x, y, 5f, 4f, 19f, 4f, 0.9f), Mathf.Min(LineD(x, y, 19f, 4f, 15.5f, 8f, 0.9f), Mathf.Min(LineD(x, y, 15.5f, 8f, 19f, 12f, 0.9f), LineD(x, y, 19f, 12f, 5f, 12f, 0.9f)))))); }
        internal static Sprite Wave() { return Get("wave", (x, y) => Mathf.Min(LineD(x, y, 3f, 10f, 3f, 14f, 0.9f), Mathf.Min(LineD(x, y, 7f, 7f, 7f, 17f, 0.9f), Mathf.Min(LineD(x, y, 11f, 4f, 11f, 20f, 0.9f), Mathf.Min(LineD(x, y, 15f, 8f, 15f, 16f, 0.9f), Mathf.Min(LineD(x, y, 19f, 10f, 19f, 14f, 0.9f), LineD(x, y, 22f, 11f, 22f, 13f, 0.8f))))))); }
        internal static Sprite Chat() { return Get("chat", (x, y) => Mathf.Min(BoxStroke(x, y, 3f, 4f, 21f, 16f, 3f, 0.85f), LineD(x, y, 8f, 16f, 6f, 21f, 0.85f))); }
        internal static Sprite Record() { return Get("record", (x, y) => Mathf.Min(CirD(x, y, 12f, 12f, 5f), Ring(x, y, 12f, 12f, 7.8f, 0.9f))); }
        internal static Sprite Aperture() { return Get("aperture", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 8.6f, 0.85f), Mathf.Min(LineD(x, y, 12f, 3.4f, 16f, 9f, 0.8f), Mathf.Min(LineD(x, y, 20.6f, 12f, 14f, 12f, 0.8f), Mathf.Min(LineD(x, y, 16f, 20.6f, 12f, 15f, 0.8f), Mathf.Min(LineD(x, y, 3.4f, 12f, 10f, 12f, 0.8f), LineD(x, y, 8f, 3.4f, 12f, 9f, 0.8f))))))); }
        internal static Sprite Sun() { return Get("sun", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 4f, 0.9f), Mathf.Min(LineD(x, y, 12f, 2f, 12f, 4.5f, 0.85f), Mathf.Min(LineD(x, y, 12f, 19.5f, 12f, 22f, 0.85f), Mathf.Min(LineD(x, y, 2f, 12f, 4.5f, 12f, 0.85f), Mathf.Min(LineD(x, y, 19.5f, 12f, 22f, 12f, 0.85f), Mathf.Min(LineD(x, y, 4.9f, 4.9f, 6.7f, 6.7f, 0.85f), LineD(x, y, 17.3f, 17.3f, 19.1f, 19.1f, 0.85f)))))))); }
        internal static Sprite Rain() { return Get("rain", (x, y) => Mathf.Min(BoxD(x, y, 4f, 5f, 20f, 13f, 4f), Mathf.Min(LineD(x, y, 8f, 15f, 7f, 20f, 0.9f), Mathf.Min(LineD(x, y, 13f, 15f, 12f, 20f, 0.9f), LineD(x, y, 18f, 15f, 17f, 20f, 0.9f))))); }
        internal static Sprite Storm() { return Get("storm", (x, y) => Mathf.Min(BoxD(x, y, 4f, 4f, 20f, 12f, 4f), Mathf.Min(LineD(x, y, 13f, 11f, 9f, 16f, 0.95f), Mathf.Min(LineD(x, y, 9f, 16f, 14f, 16f, 0.95f), LineD(x, y, 14f, 16f, 10f, 21f, 0.95f))))); }
        internal static Sprite Snow() { return Get("snow", (x, y) => Mathf.Min(LineD(x, y, 12f, 3f, 12f, 21f, 0.85f), Mathf.Min(LineD(x, y, 4.2f, 7.5f, 19.8f, 16.5f, 0.85f), LineD(x, y, 19.8f, 7.5f, 4.2f, 16.5f, 0.85f)))); }
        internal static Sprite Leaf() { return Get("leaf", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 8.4f, 0.9f), LineD(x, y, 5.5f, 18.5f, 18.5f, 5.5f, 0.8f))); }
        internal static Sprite Shield() { return Get("shield", (x, y) => Mathf.Min(LineD(x, y, 5f, 5f, 19f, 5f, 0.85f), Mathf.Min(LineD(x, y, 5f, 5f, 5f, 12f, 0.85f), Mathf.Min(LineD(x, y, 19f, 5f, 19f, 12f, 0.85f), Mathf.Min(LineD(x, y, 5f, 12f, 12f, 20f, 0.85f), LineD(x, y, 19f, 12f, 12f, 20f, 0.85f)))))); }
        internal static Sprite User() { return Get("user", (x, y) => Mathf.Min(Ring(x, y, 12f, 8f, 3.8f, 0.9f), ArcD(x, y, 12f, 20f, 7.5f, 0.9f, 200f, 340f))); }
        internal static Sprite Bell() { return Get("bell", (x, y) => Mathf.Min(ArcD(x, y, 12f, 11f, 6.5f, 0.9f, 180f, 360f), Mathf.Min(LineD(x, y, 5.5f, 11f, 5.5f, 17f, 0.9f), Mathf.Min(LineD(x, y, 18.5f, 11f, 18.5f, 17f, 0.9f), Mathf.Min(LineD(x, y, 5.5f, 17f, 18.5f, 17f, 0.9f), CirD(x, y, 12f, 20f, 1.4f)))))); }
        internal static Sprite Tag() { return Get("tag", (x, y) => Mathf.Min(BoxStroke(x, y, 4f, 8f, 14f, 18f, 1.5f, 0.85f), Mathf.Min(LineD(x, y, 14f, 8f, 20f, 8f, 0.85f), LineD(x, y, 20f, 8f, 20f, 14f, 0.85f)))); }
        internal static Sprite Follow() { return Get("follow", (x, y) => Mathf.Min(Ring(x, y, 8f, 8f, 3.2f, 0.9f), Mathf.Min(Ring(x, y, 17f, 16f, 3.2f, 0.9f), LineD(x, y, 10.2f, 10.4f, 14.8f, 13.6f, 0.8f)))); }
        internal static Sprite Undo() { return Get("undo", (x, y) => Mathf.Min(ArcD(x, y, 12f, 13f, 7f, 0.9f, 190f, 420f), Mathf.Min(LineD(x, y, 4f, 8f, 5f, 13f, 0.9f), LineD(x, y, 5f, 13f, 9.5f, 10.5f, 0.9f)))); }
        internal static Sprite Swipe() { return Get("swipe", (x, y) => Mathf.Min(LineD(x, y, 4f, 9f, 20f, 9f, 0.85f), Mathf.Min(LineD(x, y, 7f, 6f, 4f, 9f, 0.85f), Mathf.Min(LineD(x, y, 7f, 12f, 4f, 9f, 0.85f), Mathf.Min(LineD(x, y, 20f, 15f, 4f, 15f, 0.85f), Mathf.Min(LineD(x, y, 17f, 12f, 20f, 15f, 0.85f), LineD(x, y, 17f, 18f, 20f, 15f, 0.85f))))))); }
        internal static Sprite Enter() { return Get("enter", (x, y) => Mathf.Min(LineD(x, y, 18f, 5f, 18f, 13f, 0.9f), Mathf.Min(LineD(x, y, 18f, 13f, 6f, 13f, 0.9f), Mathf.Min(LineD(x, y, 10f, 8.5f, 6f, 13f, 0.9f), LineD(x, y, 10f, 17.5f, 6f, 13f, 0.9f))))); }
        internal static Sprite Backspace() { return Get("backspace", (x, y) => Mathf.Min(BoxStroke(x, y, 4f, 6f, 20f, 18f, 2.5f, 0.85f), Mathf.Min(LineD(x, y, 11f, 9.5f, 15.5f, 14.5f, 0.9f), LineD(x, y, 15.5f, 9.5f, 11f, 14.5f, 0.9f)))); }
        internal static Sprite Dots() { return Get("dots", (x, y) => Mathf.Min(CirD(x, y, 6f, 12f, 1.7f), Mathf.Min(CirD(x, y, 12f, 12f, 1.7f), CirD(x, y, 18f, 12f, 1.7f)))); }
        internal static Sprite Settings() { return Get("settings", (x, y) => Mathf.Min(Ring(x, y, 12f, 12f, 7.4f, 0.85f), Mathf.Min(Ring(x, y, 12f, 12f, 3f, 0.85f), Mathf.Min(LineD(x, y, 12f, 2.5f, 12f, 5f, 0.8f), Mathf.Min(LineD(x, y, 12f, 19f, 12f, 21.5f, 0.8f), Mathf.Min(LineD(x, y, 2.5f, 12f, 5f, 12f, 0.8f), LineD(x, y, 19f, 12f, 21.5f, 12f, 0.8f))))))); }
        internal static Sprite Keyboard() { return Get("keyboard", (x, y) => Mathf.Min(BoxStroke(x, y, 2.5f, 6f, 21.5f, 18f, 2.5f, 0.85f), Mathf.Min(CirD(x, y, 7f, 10.5f, 1f), Mathf.Min(CirD(x, y, 12f, 10.5f, 1f), Mathf.Min(CirD(x, y, 17f, 10.5f, 1f), LineD(x, y, 8f, 14.5f, 16f, 14.5f, 0.8f)))))); }
        internal static Sprite Lock() { return Get("lock", (x, y) => Mathf.Min(BoxStroke(x, y, 5f, 10f, 19f, 20f, 2.5f, 0.85f), ArcD(x, y, 12f, 10f, 4.2f, 0.85f, 180f, 360f))); }
        internal static Sprite CameraSmall() { return Camera(); }

        internal static Sprite Icon(string name)
        {
            switch (name)
            {
                case "hand": return Hand();
                case "refresh": return Refresh();
                case "login": return Login();
                case "logout": return Logout();
                case "sparkles": return Sparkles();
                case "camera": return Camera();
                case "music": return Music();
                case "globe": return Globe();
                case "playpause": return PlayPause();
                case "play": return Play();
                case "pause": return Pause();
                case "prev": return Prev();
                case "next": return Next();
                case "replay": return Replay();
                case "plus": return Plus();
                case "check": return Check();
                case "left": return Left();
                case "right": return Right();
                case "down": return Down();
                case "search": return Search();
                case "mic": return Mic();
                case "mute": return Mute();
                case "speaker": return Speaker();
                case "flag": return Flag();
                case "wave": return Wave();
                case "chat": return Chat();
                case "record": return Record();
                case "aperture": return Aperture();
                case "sun": return Sun();
                case "rain": return Rain();
                case "storm": return Storm();
                case "snow": return Snow();
                case "leaf": return Leaf();
                case "shield": return Shield();
                case "user": return User();
                case "bell": return Bell();
                case "tag": return Tag();
                case "follow": return Follow();
                case "undo": return Undo();
                case "swipe": return Swipe();
                case "enter": return Enter();
                case "backspace": return Backspace();
                case "dots": return Dots();
                case "settings": return Settings();
                case "keyboard": return Keyboard();
                case "lock": return Lock();
                default: return Logo();
            }
        }

        // ---- small procedural pictures ---------------------------------------
        private static readonly Dictionary<string, Sprite> GradCache = new Dictionary<string, Sprite>();

        /// <summary>A vertical gradient (top to bottom) used behind tiles and covers.</summary>
        internal static Sprite Gradient(string key, Color top, Color bottom)
        {
            if (GradCache.TryGetValue(key, out Sprite s) && s != null) return s;
            const int w = 4, h = 64;
            var tex = NewTex(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.HideAndDontSave;
            GradCache[key] = s;
            return s;
        }

        // ---- distance helpers -------------------------------------------------
        private static float Min(float a, float b) { return a < b ? a : b; }
        private static float Min(float a, float b, float c, float d) { return Min(Min(a, b), Min(c, d)); }

        private static float CirD(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Ring(float x, float y, float cx, float cy, float r, float thick)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) - thick;
        }

        private static float LineD(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / Mathf.Max(1e-5f, vx * vx + vy * vy));
            float dx = x - (ax + vx * t), dy = y - (ay + vy * t);
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float ArcD(float x, float y, float cx, float cy, float r, float thick, float a0, float a1)
        {
            float dx = x - cx, dy = y - cy;
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            float span = a1 - a0;
            float rel = Mathf.Repeat(ang - a0, 360f);
            if (span >= 359.5f || rel <= span)
                return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) - thick;
            float a0r = a0 * Mathf.Deg2Rad, a1r = a1 * Mathf.Deg2Rad;
            float p0x = cx + Mathf.Cos(a0r) * r, p0y = cy + Mathf.Sin(a0r) * r;
            float p1x = cx + Mathf.Cos(a1r) * r, p1y = cy + Mathf.Sin(a1r) * r;
            return Mathf.Min(Dist(x, y, p0x, p0y) - thick, Dist(x, y, p1x, p1y) - thick);
        }

        private static float Dist(float x, float y, float cx, float cy)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float BoxD(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            float hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }

        private static float BoxStroke(float x, float y, float x0, float y0, float x1, float y1, float r, float thick)
        {
            return Mathf.Abs(BoxD(x, y, x0, y0, x1, y1, r)) - thick;
        }

        private static float Star(float x, float y, float cx, float cy, float r)
        {
            float dx = Mathf.Abs(x - cx), dy = Mathf.Abs(y - cy);
            return (dx + dy) * 0.7f - r;
        }

        private static float Tri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = EdgeD(x, y, ax, ay, bx, by);
            float d2 = EdgeD(x, y, bx, by, cx, cy);
            float d3 = EdgeD(x, y, cx, cy, ax, ay);
            return Mathf.Max(Mathf.Max(d1, d2), d3);
        }

        private static float EdgeD(float px, float py, float ax, float ay, float bx, float by)
        {
            float ex = bx - ax, ey = by - ay;
            float len = Mathf.Sqrt(ex * ex + ey * ey);
            if (len < 1e-5f) return 0f;
            return ((px - ax) * ey - (py - ay) * ex) / len;
        }

        private static Sprite Get(string key, Sdf shape)
        {
            if (Cache.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            var tex = NewTex(Size, Size);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float gx = (x + (sx + 0.5f) / 2f) / Px;
                            float gy = (y + (sy + 0.5f) / 2f) / Px;
                            float d = shape(gx, gy) * Px;
                            a += Mathf.Clamp01(0.5f - d);
                        }
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, a * 0.25f * 2f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D NewTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        // ---- colour picker (same helpers the Onyx menu uses) ------------------
        private static Sprite _hue;
        internal static Sprite HueBar()
        {
            if (_hue != null) return _hue;
            const int h = 128;
            var tex = NewTex(1, h);
            for (int y = 0; y < h; y++) tex.SetPixel(0, y, Color.HSVToRGB(1f - y / (float)(h - 1), 1f, 1f));
            tex.Apply(false, true);
            _hue = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _hue.hideFlags = HideFlags.HideAndDontSave;
            return _hue;
        }

        private static Texture2D _svTex;
        private static Sprite _sv;
        private static float _svHue = -1f;
        internal static Sprite SvSquare(float hue)
        {
            const int n = 48;
            if (_svTex == null)
            {
                _svTex = NewTex(n, n);
                _sv = Sprite.Create(_svTex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                _sv.hideFlags = HideFlags.HideAndDontSave;
            }
            if (Mathf.Abs(hue - _svHue) > 0.001f)
            {
                _svHue = hue;
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        px[y * n + x] = Color.HSVToRGB(hue, x / (float)(n - 1), y / (float)(n - 1));
                _svTex.SetPixels(px);
                _svTex.Apply(false, false);
            }
            return _sv;
        }
    }
}
