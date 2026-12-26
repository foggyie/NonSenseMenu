using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NonsenseMenu.Mods.Tools
{
    /// <summary>
    /// World-space aim marker for GunLib. It mirrors the fixed menu pointer's
    /// look (ring, centre dot and classic arrow tip) with one camera-facing
    /// procedural mesh and vertex colours, sitting on the accepted hit point in
    /// world space. Unlike FixedPointer it works on desktop and VR and keeps
    /// its own object, so it never fights the menu pointer for visibility.
    /// </summary>
    internal sealed class GunMarker
    {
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

        private readonly string _name;
        private GameObject _go;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Material _material;

        internal GunMarker(string name)
        {
            _name = name;
        }

        private void Ensure()
        {
            if (_go != null) return;
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? Shader.Find("Unlit/Color");
            if (shader == null) return;
            _go = new GameObject(_name);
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
            _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, name = _name + "Mesh" };
            _filter = _go.AddComponent<MeshFilter>();
            _filter.sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sharedMaterial = _material;
            _renderer.enabled = false;
        }

        /// <summary>Shows the marker at a world-space point with the given ring radius (metres).</summary>
        internal void Show(Camera cam, Vector3 target, float radius, Color accent, Color arrow)
        {
            if (cam == null) { Hide(); return; }
            Ensure();
            if (_renderer == null) return;
            if (!_renderer.enabled) _renderer.enabled = true;
            Build(cam, target, radius, accent, arrow);
        }

        internal void Hide()
        {
            if (_renderer != null && _renderer.enabled) _renderer.enabled = false;
        }

        internal void Destroy()
        {
            if (_go != null) Object.Destroy(_go);
            if (_material != null) Object.Destroy(_material);
            if (_mesh != null) Object.Destroy(_mesh);
            _go = null;
            _mesh = null;
            _material = null;
            _renderer = null;
            _filter = null;
        }

        private void Build(Camera cam, Vector3 target, float radius, Color accent, Color arrow)
        {
            Verts.Clear();
            Cols.Clear();
            Tris.Clear();

            float r = Mathf.Clamp(radius, 0.12f, 0.9f);
            float thickness = Mathf.Clamp(r * 0.065f, 0.006f, 0.032f);
            float dotR = Mathf.Clamp(r * 0.18f, 0.012f, 0.09f);
            float arrowUnit = r * 0.82f;

            Transform ct = cam.transform;
            Vector3 right = ct.right;
            Vector3 up = ct.up;
            Vector3 viewN = (target - ct.position).normalized;
            if (viewN.sqrMagnitude < 0.001f) viewN = ct.forward;

            // Sit a hair in front of the surface so the marker never z-fights.
            Vector3 origin = target - viewN * 0.004f;
            Vector3 fillOrigin = origin - viewN * 0.0006f;

            float alpha = Mathf.Clamp01(accent.a <= 0f ? 0.95f : accent.a);
            Color ringCol = accent;
            ringCol.a = alpha;
            Color arrowCol = arrow;
            arrowCol.a = Mathf.Clamp01(arrow.a <= 0f ? 1f : arrow.a);
            Color dark = new Color(0f, 0f, 0f, alpha * 0.85f);
            Color darkSoft = new Color(0f, 0f, 0f, alpha * 0.55f);

            // Ring around the exact aim point.
            AddRing(origin, right, up, r + thickness * 0.75f, thickness * 2.0f, dark);
            AddRing(fillOrigin, right, up, r, thickness, ringCol);

            // Center dot.
            AddDisc(origin, right, up, dotR * 1.65f, dark);
            AddDisc(fillOrigin, right, up, dotR, ringCol);

            // Classic arrow cursor, tip exactly on the target.
            AddArrow(fillOrigin - right * 0.0006f, right, up, arrowUnit * 1.26f, darkSoft);
            AddArrow(fillOrigin, right, up, arrowUnit, arrowCol);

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
