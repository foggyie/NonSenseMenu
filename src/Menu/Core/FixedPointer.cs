using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NonsenseMenu.Menu
{
    /// <summary>
    /// One world-fixed pointer cursor for every menu style. It lives under the
    /// plugin root in world space (never parented to a hand or a menu canvas),
    /// so moving the hand or the menu does not drag the cursor along: the
    /// pointer simply sits on the spot the hand is aiming at.
    ///
    /// Drawn as a small camera-facing arrow with a ring around its tip, using
    /// vertex colours on one procedural mesh (no textures, no per-frame
    /// allocations). Each style calls Show() from its VR pointer frame; a short
    /// timeout hides it if the menu closes without saying goodbye.
    /// </summary>
    internal static class FixedPointer
    {
        private const float HideAfter = 0.15f;

        private static GameObject _go;
        private static MeshFilter _filter;
        private static MeshRenderer _renderer;
        private static Mesh _mesh;
        private static Material _material;
        private static object _owner;
        private static float _lastShow = -10f;

        private static readonly List<Vector3> Verts = new List<Vector3>(256);
        private static readonly List<Color32> Cols = new List<Color32>(256);
        private static readonly List<int> Tris = new List<int>(512);

        private static readonly Vector2[] ArrowHead =
        {
            new Vector2(0f, 0f),
            new Vector2(0f, -1.55f),
            new Vector2(1.08f, -1.10f)
        };

        private static readonly Vector2[] ArrowTail =
        {
            new Vector2(0.32f, -1.22f),
            new Vector2(0.55f, -1.80f),
            new Vector2(0.84f, -1.70f),
            new Vector2(0.60f, -1.14f)
        };

        private sealed class Driver : MonoBehaviour
        {
            private void LateUpdate()
            {
                FixedPointer.Tick();
            }
        }

        private static void Ensure()
        {
            if (_go != null) return;
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? Shader.Find("Unlit/Color");
            if (shader == null) return;
            _go = new GameObject("NonsenseFixedPointer");
            if (Plugin.Root != null) _go.transform.SetParent(Plugin.Root.transform, false);
            _go.transform.localPosition = Vector3.zero;
            _go.transform.localRotation = Quaternion.identity;
            _go.transform.localScale = Vector3.one;
            _material = new Material(shader)
            {
                hideFlags = HideFlags.HideAndDontSave,
                renderQueue = 4500,
                color = Color.white
            };
            if (_material.HasProperty("_ZTest")) _material.SetFloat("_ZTest", (float)CompareFunction.Always);
            if (_material.HasProperty("unity_GUIZTestMode")) _material.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, name = "NonsenseFixedPointerMesh" };
            _filter = _go.AddComponent<MeshFilter>();
            _filter.sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sharedMaterial = _material;
            _renderer.enabled = false;
            _go.AddComponent<Driver>();
        }

        /// <summary>Shows the fixed pointer at a world-space target.</summary>
        internal static void Show(object owner, Vector3 target, bool onTarget, bool hot, bool pressed, Color accent)
        {
            Camera cam = NonsenseMenuBehaviour.ResolveViewCamera();
            if (cam == null || !NonsenseMenuBehaviour.IsVrActive())
            {
                Hide(owner);
                return;
            }
            Ensure();
            if (_renderer == null) return;
            _owner = owner;
            _lastShow = Time.unscaledTime;
            if (!_renderer.enabled) _renderer.enabled = true;
            Build(cam, target, onTarget, hot, pressed, accent);
        }

        internal static void Hide(object owner)
        {
            if (owner != null && !ReferenceEquals(_owner, owner))
            {
                // A closed style must not hide the pointer of the style that is open.
                if (_owner != null) return;
            }
            _owner = null;
            _lastShow = -10f;
            if (_renderer != null && _renderer.enabled) _renderer.enabled = false;
        }

        private static void Tick()
        {
            if (_renderer == null || !_renderer.enabled) return;
            if (Time.unscaledTime - _lastShow > HideAfter) Hide(null);
        }

        private static void Build(Camera cam, Vector3 target, bool onTarget, bool hot, bool pressed, Color accent)
        {
            Verts.Clear();
            Cols.Clear();
            Tris.Clear();

            float s = Mathf.Max(0.05f, MenuAnchor.PlayerScale);
            Transform ct = cam.transform;
            Vector3 right = ct.right;
            Vector3 up = ct.up;
            Vector3 viewN = (target - ct.position).normalized;
            if (viewN.sqrMagnitude < 0.001f) viewN = ct.forward;

            // Sit a hair in front of the surface so the marker never z-fights.
            Vector3 origin = target - viewN * (0.0025f * s);
            Vector3 fillOrigin = origin - viewN * (0.00025f * s);

            float alpha = onTarget ? 1f : 0.48f;
            Color ringCol = accent;
            ringCol.a = alpha;
            Color arrowCol = hot ? Color.Lerp(accent, Color.white, 0.35f) : Color.white;
            arrowCol.a = alpha;
            if (pressed) arrowCol = accent;
            arrowCol.a = alpha;
            Color dark = new Color(0f, 0f, 0f, alpha * 0.85f);
            Color darkSoft = new Color(0f, 0f, 0f, alpha * 0.55f);

            // Ring around the exact aim point.
            float radius = 0.0135f * s * (pressed ? 0.78f : (hot ? 1.18f : 1f));
            float thickness = 0.0022f * s;
            AddRing(origin, right, up, radius + thickness * 0.75f, thickness * 2.0f, dark);
            AddRing(fillOrigin, right, up, radius, thickness, ringCol);

            // Center dot.
            float dotR = 0.0036f * s;
            AddDisc(origin, right, up, dotR * 1.65f, dark);
            AddDisc(fillOrigin, right, up, dotR, ringCol);

            // Classic arrow cursor, tip exactly on the target.
            float unit = 0.0118f * s;
            AddArrow(fillOrigin - right * (0.00002f * s), right, up, unit * 1.26f, dark);
            AddArrow(fillOrigin, right, up, unit, arrowCol);

            if (_mesh == null) return;
            _mesh.Clear();
            _mesh.SetVertices(Verts);
            _mesh.SetColors(Cols);
            _mesh.SetTriangles(Tris, 0);
            _mesh.RecalculateBounds();
        }

        private static void AddRing(Vector3 origin, Vector3 right, Vector3 up, float radius, float thickness, Color col)
        {
            const int Segments = 28;
            float inner = Mathf.Max(0f, radius - thickness * 0.5f);
            float outer = radius + thickness * 0.5f;
            Color32 c = col;
            int baseIndex = Verts.Count;
            for (int i = 0; i <= Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                Verts.Add(origin + right * (cs * inner) + up * (sn * inner));
                Cols.Add(c);
                Verts.Add(origin + right * (cs * outer) + up * (sn * outer));
                Cols.Add(c);
            }
            for (int i = 0; i < Segments; i++)
            {
                int a = baseIndex + i * 2;
                int b = a + 1;
                int cIndex = a + 2;
                int d = a + 3;
                Tris.Add(a); Tris.Add(b); Tris.Add(d);
                Tris.Add(a); Tris.Add(d); Tris.Add(cIndex);
            }
        }

        private static void AddDisc(Vector3 origin, Vector3 right, Vector3 up, float radius, Color col)
        {
            const int Segments = 18;
            Color32 c = col;
            int center = Verts.Count;
            Verts.Add(origin);
            Cols.Add(c);
            for (int i = 0; i <= Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f;
                Verts.Add(origin + right * (Mathf.Cos(a) * radius) + up * (Mathf.Sin(a) * radius));
                Cols.Add(c);
            }
            for (int i = 0; i < Segments; i++)
            {
                Tris.Add(center);
                Tris.Add(center + 1 + i);
                Tris.Add(center + 2 + i);
            }
        }

        private static void AddArrow(Vector3 origin, Vector3 right, Vector3 up, float unit, Color col)
        {
            AddPoly(origin, right, up, unit, ArrowHead, col);
            AddPoly(origin, right, up, unit, ArrowTail, col);
        }

        private static void AddPoly(Vector3 origin, Vector3 right, Vector3 up, float unit, Vector2[] points, Color col)
        {
            Color32 c = col;
            for (int i = 1; i + 1 < points.Length; i++)
            {
                Vector2 a = points[0] * unit;
                Vector2 b = points[i] * unit;
                Vector2 d = points[i + 1] * unit;
                int index = Verts.Count;
                Verts.Add(origin + right * a.x + up * a.y);
                Verts.Add(origin + right * b.x + up * b.y);
                Verts.Add(origin + right * d.x + up * d.y);
                Cols.Add(c); Cols.Add(c); Cols.Add(c);
                Tris.Add(index); Tris.Add(index + 1); Tris.Add(index + 2);
            }
        }
    }
}
