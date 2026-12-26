using System.Collections.Generic;
using NonsenseMenu.Mods.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NonsenseMenu.Mods.Visual.World
{
    /// <summary>
    /// Night sky: a dome of twinkling stars, a soft moon and animated aurora
    /// ribbons. Drawn as one transparent mesh at a fixed distance around the
    /// camera with no depth write, so the map still hides it and the Real
    /// shaders' clouds and fog draw over it.
    /// </summary>
    internal sealed class WorldSky
    {
        private struct Star
        {
            public Vector3 Dir;
            public float Size;
            public Color Color;
            public float Phase;
            public float Speed;
        }

        private const int MaxStars = 1000;
        private const float Radius = 170f;

        private GameObject _root;
        private Mesh _starMesh;
        private Mesh _auroraMesh;
        private MeshRenderer _starRenderer;
        private MeshRenderer _auroraRenderer;
        private Material _starMat;
        private Material _auroraMat;
        private Texture2D _auroraTex;
        private readonly List<Star> _stars = new List<Star>(MaxStars);
        private readonly List<Vector3> _verts = new List<Vector3>(4096);
        private readonly List<Vector2> _uvs = new List<Vector2>(4096);
        private readonly List<Color> _colors = new List<Color>(4096);
        private readonly List<int> _tris = new List<int>(8192);
        private int _lastDensityTenths = -1;
        private bool _failed;

        internal int StarCount { get; private set; }
        internal bool Active { get { return _root != null && _root.activeSelf; } }

        internal void Update(WorldFxSettings s, bool active)
        {
            if (_failed) return;
            if (!active || !s.NightSkyEnabled)
            {
                if (_root != null) _root.SetActive(false);
                StarCount = 0;
                return;
            }

            Camera camera = ModKit.ViewCamera;
            if (camera == null) return;
            if (_root == null && !Build()) return;
            if (!_root.activeSelf) _root.SetActive(true);

            Transform view = camera.transform;
            _root.transform.SetPositionAndRotation(view.position, Quaternion.identity);

            float time = Time.unscaledTime;
            int densityTenths = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(s.StarDensity) * 10f), 0, 10);
            if (densityTenths != _lastDensityTenths)
            {
                _lastDensityTenths = densityTenths;
                RegenerateStars();
            }

            UpdateStars(view, s, time);
            UpdateAurora(view, s, time);
        }

        internal void Restore()
        {
            Destroy();
        }

        private bool Build()
        {
            try
            {
                _root = new GameObject("NonsenseWorldSky");
                if (Plugin.Root != null) _root.transform.SetParent(Plugin.Root.transform, false);

                _starMesh = new Mesh { name = "NonsenseStars" };
                _starMesh.MarkDynamic();
                _starRenderer = MakeRenderer("Stars", _starMesh, out _starMat);
                _starMat.mainTexture = ModKit.SoftCircleTexture();

                _auroraTex = BuildAuroraTexture();
                _auroraMesh = new Mesh { name = "NonsenseAurora" };
                _auroraMesh.MarkDynamic();
                _auroraRenderer = MakeRenderer("Aurora", _auroraMesh, out _auroraMat);
                _auroraMat.mainTexture = _auroraTex;
                // After the stars, before weather particles.
                _auroraMat.renderQueue = 2410;
                _root.SetActive(false);
                _failed = false;
                return true;
            }
            catch (System.Exception exception)
            {
                _failed = true;
                Plugin.Log?.LogWarning("World FX: night sky setup failed: " + exception.Message);
                Destroy();
                return false;
            }
        }

        private MeshRenderer MakeRenderer(string name, Mesh mesh, out Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            material = ModKit.UnlitMaterial(Color.white);
            material.renderQueue = 2400;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void RegenerateStars()
        {
            _stars.Clear();
            int wanted = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0f, MaxStars, Mathf.Clamp01(_lastDensityTenths / 10f))), 0, MaxStars);
            if (wanted <= 0) return;

            // Deterministic sky: same stars every time the density changes.
            var random = new System.Random(1337);
            for (int i = 0; i < MaxStars && _stars.Count < wanted; i++)
            {
                float y = 0.03f + (float)random.NextDouble() * 0.97f;
                float azimuth = (float)random.NextDouble() * Mathf.PI * 2f;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                Vector3 dir = new Vector3(Mathf.Sin(azimuth) * ring, y, Mathf.Cos(azimuth) * ring).normalized;

                float roll = (float)random.NextDouble();
                Color color;
                if (roll < 0.62f) color = new Color(0.82f, 0.90f, 1f, 1f);
                else if (roll < 0.84f) color = Color.white;
                else if (roll < 0.94f) color = new Color(1f, 0.80f, 0.90f, 1f);
                else color = new Color(1f, 0.92f, 0.72f, 1f);

                float big = (float)random.NextDouble();
                big = big * big * big;
                var star = new Star
                {
                    Dir = dir,
                    Size = 0.55f + big * 1.7f,
                    Color = color,
                    Phase = (float)random.NextDouble() * Mathf.PI * 2f,
                    Speed = 0.8f + (float)random.NextDouble() * 2.4f
                };
                _stars.Add(star);
            }
        }

        private void UpdateStars(Transform view, WorldFxSettings s, float time)
        {
            _verts.Clear();
            _uvs.Clear();
            _colors.Clear();
            _tris.Clear();

            Vector3 right = view.right;
            Vector3 up = view.up;
            float brightness = Mathf.Max(0f, s.StarBrightness);
            int count = _stars.Count;
            StarCount = count;

            for (int i = 0; i < count; i++)
            {
                Star star = _stars[i];
                Color color = star.Color;
                float twinkle = 0.72f + 0.28f * Mathf.Sin(time * star.Speed + star.Phase);
                color.a = Mathf.Clamp01((0.55f + 0.45f * twinkle) * brightness);
                AddQuad(star.Dir * Radius, star.Size, right, up, color);
            }

            // Moon: a fixed spot in the sky, away from the main aurora band.
            float moon = Mathf.Clamp01(s.Moon);
            if (moon > 0.001f)
            {
                float azimuth = 0.85f;
                float altitude = 0.62f;
                float ring = Mathf.Cos(altitude);
                Vector3 dir = new Vector3(Mathf.Sin(azimuth) * ring, Mathf.Sin(altitude), Mathf.Cos(azimuth) * ring).normalized;
                Vector3 pos = dir * (Radius * 0.96f);
                AddQuad(pos, 7.5f, right, up, new Color(1f, 0.95f, 0.82f, 0.92f * moon));
                AddQuad(pos, 24f, right, up, new Color(0.65f, 0.74f, 1f, 0.16f * moon));
            }

            bool show = _verts.Count > 0;
            Apply(_starMesh, _verts, _uvs, _colors, _tris);
            _starRenderer.enabled = show;
        }

        private void UpdateAurora(Transform view, WorldFxSettings s, float time)
        {
            float intensity = Mathf.Clamp01(s.Aurora);
            if (intensity <= 0.001f)
            {
                _auroraRenderer.enabled = false;
                return;
            }
            _auroraRenderer.enabled = true;

            _verts.Clear();
            _uvs.Clear();
            _colors.Clear();
            _tris.Clear();

            AddRibbon(intensity, time, 0f, 2.9f, 0.16f, 0.78f, 0f,
                new Color(0.20f, 1.00f, 0.52f), new Color(0.18f, 0.78f, 0.95f), new Color(0.64f, 0.34f, 1.00f));
            AddRibbon(intensity * 0.8f, time, 2.35f, 2.2f, 0.12f, 0.62f, 1.7f,
                new Color(0.28f, 0.95f, 0.76f), new Color(0.86f, 0.34f, 0.95f), new Color(1.00f, 0.46f, 0.72f));

            Apply(_auroraMesh, _verts, _uvs, _colors, _tris);
        }

        private void AddRibbon(float intensity, float time, float centerAzimuth, float span,
            float bottomAltitude, float topAltitude, float phase, Color bottom, Color middle, Color top)
        {
            const int columns = 56;
            const int rows = 6;
            int baseIndex = _verts.Count;

            for (int c = 0; c <= columns; c++)
            {
                float t = c / (float)columns;
                float azimuth = centerAzimuth + (t - 0.5f) * span;
                float topWave = Mathf.Sin(t * 9.5f + time * 0.35f + phase) * 0.075f +
                                Mathf.Sin(t * 17.0f - time * 0.22f + phase * 1.7f) * 0.035f;
                float bottomWave = Mathf.Sin(t * 7.0f + time * 0.28f + phase * 0.8f) * 0.035f;
                float low = bottomAltitude + bottomWave;
                float high = topAltitude + topWave;
                float edgeFade = Mathf.Sin(t * Mathf.PI);
                edgeFade = Mathf.Clamp01(edgeFade * 1.4f);

                float sinAz = Mathf.Sin(azimuth);
                float cosAz = Mathf.Cos(azimuth);
                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows;
                    float altitude = Mathf.Lerp(low, high, v);
                    float ring = Mathf.Cos(altitude);
                    _verts.Add(new Vector3(sinAz * ring * Radius, Mathf.Sin(altitude) * Radius, cosAz * ring * Radius));
                    _uvs.Add(new Vector2(t * 3f + time * 0.012f + phase, v));

                    Color color = v < 0.5f ? Color.Lerp(bottom, middle, v * 2f) : Color.Lerp(middle, top, (v - 0.5f) * 2f);
                    float vertical = v < 0.12f ? Mathf.InverseLerp(0f, 0.12f, v) : Mathf.InverseLerp(1f, 0.55f, v);
                    float pulse = 0.82f + 0.18f * Mathf.Sin(t * 13f + time * 0.7f + phase);
                    color.a = Mathf.Clamp01(intensity * vertical * edgeFade * pulse * 0.75f);
                    _colors.Add(color);
                }
            }

            int stride = rows + 1;
            for (int c = 0; c < columns; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    int a = baseIndex + c * stride + r;
                    int b = a + stride;
                    _tris.Add(a);
                    _tris.Add(b);
                    _tris.Add(a + 1);
                    _tris.Add(a + 1);
                    _tris.Add(b);
                    _tris.Add(b + 1);
                }
            }
        }

        private void AddQuad(Vector3 point, float size, Vector3 right, Vector3 up, Color color)
        {
            float half = Mathf.Max(0.001f, size * 0.5f);
            Vector3 offsetRight = right * half;
            Vector3 offsetUp = up * half;
            int baseIndex = _verts.Count;

            _verts.Add(point - offsetRight - offsetUp);
            _verts.Add(point - offsetRight + offsetUp);
            _verts.Add(point + offsetRight + offsetUp);
            _verts.Add(point + offsetRight - offsetUp);

            _uvs.Add(new Vector2(0f, 0f));
            _uvs.Add(new Vector2(0f, 1f));
            _uvs.Add(new Vector2(1f, 1f));
            _uvs.Add(new Vector2(1f, 0f));

            _colors.Add(color);
            _colors.Add(color);
            _colors.Add(color);
            _colors.Add(color);

            _tris.Add(baseIndex);
            _tris.Add(baseIndex + 2);
            _tris.Add(baseIndex + 1);
            _tris.Add(baseIndex);
            _tris.Add(baseIndex + 3);
            _tris.Add(baseIndex + 2);
        }

        private static void Apply(Mesh mesh, List<Vector3> vertices, List<Vector2> uvs, List<Color> colors, List<int> triangles)
        {
            if (mesh == null) return;
            if (vertices.Count == 0)
            {
                mesh.Clear();
                return;
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
        }

        private static Texture2D BuildAuroraTexture()
        {
            const int width = 256;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "NonsenseAurora";
            texture.wrapModeU = TextureWrapMode.Repeat;
            texture.wrapModeV = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float rays = 0.50f +
                                 0.25f * Mathf.Sin(u * Mathf.PI * 2f * 7f + Mathf.Sin(v * 5f) * 1.3f) +
                                 0.16f * Mathf.Sin(u * Mathf.PI * 2f * 17f + v * 7f) +
                                 0.10f * Mathf.Sin(u * Mathf.PI * 2f * 43f + 1.1f);
                    float fine = 0.72f + 0.28f * Mathf.Sin(u * Mathf.PI * 2f * 97f + Mathf.Sin(v * 9f) * 2f);
                    float alpha = Mathf.Clamp01(rays) * Mathf.Clamp01(fine);
                    alpha *= Mathf.Clamp01(v / 0.16f);
                    alpha *= 1f - Mathf.Clamp01((v - 0.50f) / 0.50f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private void Destroy()
        {
            if (_root != null) Object.Destroy(_root);
            if (_starMat != null) Object.Destroy(_starMat);
            if (_auroraMat != null) Object.Destroy(_auroraMat);
            if (_auroraTex != null) Object.Destroy(_auroraTex);
            if (_starMesh != null) Object.Destroy(_starMesh);
            if (_auroraMesh != null) Object.Destroy(_auroraMesh);
            _root = null;
            _starMesh = null;
            _auroraMesh = null;
            _starRenderer = null;
            _auroraRenderer = null;
            _starMat = null;
            _auroraMat = null;
            _auroraTex = null;
            _stars.Clear();
            _lastDensityTenths = -1;
            StarCount = 0;
        }
    }
}
