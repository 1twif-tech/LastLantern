using UnityEngine;
using UnityEngine.Rendering;

namespace LastLantern
{
    public class Lantern : MonoBehaviour
    {
        public static Lantern Instance { get; private set; }

        public const float BodyRadius = 0.9f;
        static readonly Color LightColor = new Color(1f, 0.72f, 0.38f);

        public float baseRadius = 9.5f;
        public float CurrentRadius { get; private set; }

        Light glow;
        LineRenderer ring;

        public static Lantern Create()
        {
            var go = new GameObject("Lantern");
            var l = go.AddComponent<Lantern>();
            l.Build();
            return l;
        }

        void Awake()
        {
            Instance = this;
            CurrentRadius = baseRadius;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            ModelLibrary.Spawn("altar-stone", Vector3.zero, 0f, 0.9f, out var baseSize, transform);
            float top = baseSize.y;
            ModelLibrary.Spawn("lantern-candle", new Vector3(0f, top, 0f), 0f, 1.4f, transform);

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = BodyRadius;
            col.height = 2.5f;
            col.center = new Vector3(0f, 1.25f, 0f);

            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, top + 1.1f, 0f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = LightColor;
            glow.intensity = 6f;
            glow.shadows = LightShadows.Soft;
            glow.shadowStrength = 0.7f;

            FX.Flame(transform, new Vector3(0f, top + 0.45f, 0f), 0.7f, new Color(1f, 0.75f, 0.35f));
            FX.GlowQuad(transform, "light_01", new Color(1f, 0.6f, 0.25f) * 1.6f, 2.2f).transform.localPosition = new Vector3(0f, top + 0.7f, 0f);

            var ringGo = new GameObject("LightRing");
            ringGo.transform.SetParent(transform, false);
            ring = ringGo.AddComponent<LineRenderer>();
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = 96;
            ring.widthMultiplier = 0.18f;
            ring.sharedMaterial = FX.SoftLineMaterial;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.textureMode = LineTextureMode.Stretch;
            ring.alignment = LineAlignment.TransformZ;
            ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        void Update()
        {
            float flicker = Mathf.PerlinNoise(Time.time * 3.1f, 0.37f) * 0.35f + Mathf.PerlinNoise(Time.time * 11f, 1.7f) * 0.15f;
            glow.intensity = 6f + flicker * 3f;
            glow.range = CurrentRadius * 1.45f + 1f;
            UpdateRing();
        }

        void UpdateRing()
        {
            float r = CurrentRadius;
            int n = ring.positionCount;
            var c = transform.position;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                float wobble = Mathf.Sin(a * 7f + Time.time * 1.3f) * 0.06f;
                ring.SetPosition(i, c + new Vector3(Mathf.Cos(a) * (r + wobble), 0.06f, Mathf.Sin(a) * (r + wobble)));
            }
            var col = LightColor;
            col.a = 0.35f + Mathf.Sin(Time.time * 2f) * 0.1f;
            col *= 1.2f;
            ring.startColor = col;
            ring.endColor = col;
        }

        public bool IsLit(Vector3 p)
        {
            var d = p - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= CurrentRadius * CurrentRadius;
        }
    }
}
