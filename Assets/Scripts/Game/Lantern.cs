using UnityEngine;
using UnityEngine.Rendering;

namespace LastLantern
{
    public class Lantern : MonoBehaviour
    {
        public static Lantern Instance { get; private set; }

        public const float BodyRadius = 0.9f;
        static readonly Color LightColor = new Color(1f, 0.72f, 0.38f);

        public float maxHP = 400f;
        public float hp;
        public float baseRadius = 9.5f;
        public float radiusMultiplier = 1f;
        public float flareCharge;
        public float flareChargeMultiplier = 1f;

        public float CurrentRadius { get; private set; }
        public bool FlareReady => flareCharge >= 1f;
        public bool Revealing => Time.time < revealUntil;
        public bool UnderAttack => Time.time - lastHitTime < 1.5f;
        public bool Destroyed => hp <= 0f;
        public float TargetRadius => baseRadius * radiusMultiplier * Mathf.Lerp(0.4f, 1f, hp / maxHP);

        float revealUntil;
        float lastHitTime = -10f;
        float flash;
        float flareLightBoost;
        Light glow;
        LineRenderer ring;
        ModelTint tint;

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
            hp = maxHP;
            CurrentRadius = TargetRadius;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            var baseModel = ModelLibrary.Spawn("altar-stone", Vector3.zero, 0f, 0.9f, out var baseSize, transform);
            float top = baseSize.y;
            var lamp = ModelLibrary.Spawn("lantern-candle", new Vector3(0f, top, 0f), 0f, 1.4f, transform);
            tint = new ModelTint(gameObject);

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
            float dt = Time.deltaTime;
            CurrentRadius = Mathf.Lerp(CurrentRadius, Destroyed ? 0f : TargetRadius, 1f - Mathf.Exp(-4f * dt));

            if (!Destroyed && GameManager.Instance && GameManager.Instance.State == GameState.WaveActive)
                flareCharge = Mathf.Min(1f, flareCharge + dt * 0.012f * flareChargeMultiplier);

            flash = Mathf.Max(0f, flash - dt * 5f);
            flareLightBoost = Mathf.Max(0f, flareLightBoost - dt * 6f);
            tint.SetFlash(new Color(1f, 0.3f, 0.2f), flash * 0.8f);

            float flicker = Mathf.PerlinNoise(Time.time * 3.1f, 0.37f) * 0.35f + Mathf.PerlinNoise(Time.time * 11f, 1.7f) * 0.15f;
            glow.intensity = Destroyed ? 0f : (28f + flicker * 10f + flareLightBoost * 120f) * Mathf.Lerp(0.6f, 1f, hp / maxHP);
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
            float pulse = 0.35f + Mathf.Sin(Time.time * 2f) * 0.1f + (UnderAttack ? 0.3f : 0f);
            var col = UnderAttack ? Color.Lerp(LightColor, new Color(1f, 0.25f, 0.15f), 0.6f) : LightColor;
            col.a = pulse;
            col *= Revealing ? 2f : 1.2f;
            ring.startColor = col;
            ring.endColor = col;
        }

        public bool IsLit(Vector3 p)
        {
            if (Revealing) return true;
            var d = p - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= CurrentRadius * CurrentRadius;
        }

        public void AddFlareCharge(float amount)
        {
            flareCharge = Mathf.Min(1f, flareCharge + amount * flareChargeMultiplier);
        }

        public void TakeDamage(float amount)
        {
            if (Destroyed) return;
            hp -= amount;
            lastHitTime = Time.time;
            flash = 1f;
            FX.Hit(transform.position + Vector3.up * 1.5f, new Color(1f, 0.6f, 0.3f));
            Sfx.PlayAt("impactGlass_light", transform.position, 0.45f, 1f, 0.12f);
            CameraRig.Shake(0.12f);
            if (hp <= 0f)
            {
                hp = 0f;
                FX.Embers(transform.position + Vector3.up * 1.5f, 60);
                Sfx.Play("impactGlass_heavy", 1f, 0.8f);
                if (GameManager.Instance) GameManager.Instance.OnLanternDestroyed();
            }
        }

        public void Heal(float amount)
        {
            if (Destroyed) return;
            hp = Mathf.Min(maxHP, hp + amount);
        }

        public void Flare(float damage)
        {
            if (!FlareReady || Destroyed) return;
            flareCharge = 0f;
            flareLightBoost = 1f;
            revealUntil = Time.time + 5f;
            float radius = CurrentRadius * 1.15f + 1f;
            FX.Ring(transform.position, radius, new Color(1f, 0.8f, 0.45f, 1f) * 2.5f, 0.7f);
            FX.Embers(transform.position + Vector3.up * 1.5f, 40);
            Sfx.Play("forceField", 1f, 0.8f);
            Sfx.Play("lowFrequency_explosion", 0.8f, 1.2f);
            CameraRig.Shake(0.55f);

            var enemies = Enemy.All.ToArray();
            foreach (var e in enemies)
            {
                if (!e || !e.Alive) continue;
                var d = e.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > radius) continue;
                e.Reveal();
                GameManager.Instance.DealDamage(e, damage, d.normalized * 14f, false);
            }
            GameUI.ShowBanner("ВСПЫШКА!", 1.2f, new Color(1f, 0.85f, 0.45f));
        }
    }
}
