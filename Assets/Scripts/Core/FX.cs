using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLantern
{
    public static class FX
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Transform root;
        static Mesh quad;
        static Texture2D softLine;
        static ParticleSystem sparks, smoke, souls, dirt, magic, stars, embers;

        public static Mesh Quad
        {
            get
            {
                if (quad) return quad;
                quad = new Mesh { name = "FXQuad" };
                quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                quad.RecalculateBounds();
                return quad;
            }
        }

        public static Texture2D SoftLine
        {
            get
            {
                if (softLine) return softLine;
                softLine = new Texture2D(4, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftLine" };
                for (int y = 0; y < 32; y++)
                {
                    float a = Mathf.Pow(Mathf.Sin(Mathf.PI * (y + 0.5f) / 32f), 2f);
                    for (int x = 0; x < 4; x++) softLine.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                softLine.Apply();
                return softLine;
            }
        }

        public static Material SoftLineMaterial
        {
            get
            {
                if (materials.TryGetValue("__softline", out var m) && m) return m;
                m = MatFromTexture(SoftLine, true);
                materials["__softline"] = m;
                return m;
            }
        }

        public static void Init()
        {
            materials.Clear();
            root = new GameObject("FX").transform;
            sparks = CreatePool("Sparks", "spark_04", true, 2.2f, new Vector2(0.2f, 0.45f), new Vector2(3f, 9f), new Vector2(0.25f, 0.6f), 0.4f, 0.15f, 0.2f);
            smoke = CreatePool("Smoke", "smoke_04", false, 1f, new Vector2(0.6f, 1.1f), new Vector2(0.5f, 1.8f), new Vector2(0.8f, 1.6f), -0.05f, 0.4f, 1.6f);
            souls = CreatePool("Souls", "light_01", true, 2.5f, new Vector2(0.5f, 1.0f), new Vector2(1f, 3.5f), new Vector2(0.3f, 0.7f), -0.6f, 0.3f, 0.1f);
            dirt = CreatePool("Dirt", "smoke_04", false, 1f, new Vector2(0.5f, 0.9f), new Vector2(1f, 3f), new Vector2(0.5f, 1.1f), 0.6f, 0.5f, 1.4f);
            magic = CreatePool("Magic", "magic_02", true, 2f, new Vector2(0.15f, 0.3f), new Vector2(0.5f, 2f), new Vector2(0.5f, 0.9f), 0f, 0.1f, 1.5f);
            stars = CreatePool("Stars", "star_06", true, 3f, new Vector2(0.3f, 0.5f), new Vector2(2f, 5f), new Vector2(0.4f, 0.8f), 0f, 0.2f, 0.2f);
            embers = CreatePool("Embers", "flame_03", true, 2.5f, new Vector2(0.3f, 0.6f), new Vector2(0.5f, 2.5f), new Vector2(0.3f, 0.7f), -0.3f, 0.3f, 0.2f);
        }

        public static Material Mat(string texture, bool additive)
        {
            string key = texture + (additive ? "+" : "-");
            if (materials.TryGetValue(key, out var m) && m) return m;
            m = MatFromTexture(Resources.Load<Texture2D>("FX/" + texture), additive);
            materials[key] = m;
            return m;
        }

        public static Material MatFromTexture(Texture texture, bool additive)
        {
            var shader = Shader.Find(additive ? "LastLantern/Additive" : "LastLantern/Alpha");
            if (!shader) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { mainTexture = texture };
            return m;
        }

        static ParticleSystem CreatePool(string name, string texture, bool additive, float intensity, Vector2 life, Vector2 speed,
            Vector2 size, float gravity, float shapeRadius, float sizeEnd)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.maxParticles = 3000;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = shapeRadius;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, sizeEnd));

            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Mat(texture, additive));
            mat.SetColor(ColorId, Color.white * intensity);
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, int count, Color color)
        {
            if (!ps) return;
            var ep = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = true, startColor = color };
            ps.Emit(ep, count);
        }

        public static void Hit(Vector3 pos, Color color) => Emit(sparks, pos, 8, color);
        public static void Crit(Vector3 pos) => Emit(stars, pos, 6, new Color(1f, 0.85f, 0.3f));
        public static void Magic(Vector3 pos, Color color, int count = 3) => Emit(magic, pos, count, color);
        public static void Embers(Vector3 pos, int count = 12) => Emit(embers, pos, count, new Color(1f, 0.55f, 0.2f));

        public static void Death(Vector3 pos, Color color)
        {
            Emit(smoke, pos + Vector3.up * 0.6f, 6, new Color(0.35f, 0.3f, 0.4f, 0.8f));
            Emit(souls, pos + Vector3.up * 0.8f, 6, color);
        }

        public static void Dirt(Vector3 pos)
        {
            Emit(dirt, pos + Vector3.up * 0.2f, 10, new Color(0.3f, 0.24f, 0.18f, 0.9f));
        }

        public static void Ring(Vector3 pos, float radius, Color color, float duration)
        {
            var go = new GameObject("Ring");
            go.transform.SetPositionAndRotation(pos + Vector3.up * 0.08f, Quaternion.Euler(90f, 0f, 0f));
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat("circle_03", true);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var ring = go.AddComponent<RingFX>();
            ring.Init(radius, color, duration);
        }

        public static GameObject GlowQuad(Transform parent, string texture, Color color, float size, bool billboard = true)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat(texture, true);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            SetColor(mr, color);
            if (billboard) go.AddComponent<Billboard>();
            return go;
        }

        public static void SetColor(Renderer r, Color color)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            r.SetPropertyBlock(block);
        }

        public static ParticleSystem Flame(Transform parent, Vector3 localPos, float scale, Color color)
        {
            var go = new GameObject("Flame");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f * scale, 1.0f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f * scale, 0.8f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.15f;
            main.startColor = color;
            var em = ps.emission;
            em.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.08f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Mat("flame_03", true));
            mat.SetColor(ColorId, Color.white * 2.5f);
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = CameraRig.Instance ? CameraRig.Instance.Cam : Camera.main;
            if (cam) transform.rotation = cam.transform.rotation;
        }
    }

    public class RingFX : MonoBehaviour
    {
        float radius, duration, t;
        Color color;
        MeshRenderer mr;

        public void Init(float radius, Color color, float duration)
        {
            this.radius = radius;
            this.color = color;
            this.duration = duration;
            mr = GetComponent<MeshRenderer>();
            Update();
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float ease = 1f - (1f - k) * (1f - k);
            transform.localScale = Vector3.one * Mathf.Lerp(0.5f, radius * 2.2f, ease);
            var c = color;
            c.a *= 1f - k;
            FX.SetColor(mr, c);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
