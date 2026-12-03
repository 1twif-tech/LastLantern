using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public class SoulOrb : MonoBehaviour
    {
        public static readonly List<SoulOrb> All = new List<SoulOrb>();

        int value;
        bool magnet;
        float speed, t, seed;

        public static void Spawn(Vector3 pos, int value, Color color)
        {
            var go = new GameObject("Soul");
            go.transform.position = pos + Vector3.up * 0.5f + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
            var orb = go.AddComponent<SoulOrb>();
            orb.value = value;
            orb.seed = Random.value * 10f;
            float size = 0.45f + Mathf.Min(value, 20) * 0.04f;
            FX.GlowQuad(go.transform, "light_01", color * 2f, size * 1.6f);
            FX.GlowQuad(go.transform, "star_06", Color.Lerp(color, Color.white, 0.6f) * 1.5f, size);
            All.Add(orb);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        void Update()
        {
            var player = PlayerController.Instance;
            var gm = GameManager.Instance;
            if (!player || !gm) return;
            float dt = Time.deltaTime;
            t += dt;

            var target = player.transform.position + Vector3.up * 0.8f;
            float d = Vector3.Distance(transform.position, target);
            if (!magnet && !player.Dead && (d < gm.stats.pickupRadius || gm.CollectAllSouls)) magnet = true;

            if (magnet)
            {
                speed += dt * 35f;
                transform.position = Vector3.MoveTowards(transform.position, target, (speed + 4f) * dt);
                if (d < 0.45f)
                {
                    gm.AddXP(value);
                    FX.Magic(target, new Color(0.5f, 1f, 0.8f), 2);
                    Sfx.Play("glass", 0.18f, 1.3f, 0.04f);
                    Destroy(gameObject);
                }
            }
            else
            {
                var p = transform.position;
                p.y = 0.5f + Mathf.Sin((t + seed) * 3f) * 0.12f;
                transform.position = p;
            }
        }
    }

    public class OrbitFlames : MonoBehaviour
    {
        static readonly Collider[] Buffer = new Collider[16];
        readonly List<Transform> wisps = new List<Transform>();
        readonly Dictionary<Enemy, float> cooldowns = new Dictionary<Enemy, float>();
        readonly List<Enemy> expired = new List<Enemy>();
        float angle;

        void Update()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            int count = gm.stats.orbitFlames;
            while (wisps.Count < count) wisps.Add(CreateWisp());
            if (count == 0) return;

            float dt = Time.deltaTime;
            angle += dt * 170f;
            const float radius = 2.2f;
            for (int i = 0; i < wisps.Count; i++)
            {
                float a = (angle + i * 360f / wisps.Count) * Mathf.Deg2Rad;
                wisps[i].position = transform.position + new Vector3(Mathf.Cos(a) * radius, 0.9f, Mathf.Sin(a) * radius);
                if (Random.value < 0.25f) FX.Embers(wisps[i].position, 1);
                Burn(wisps[i].position, gm);
            }

            expired.Clear();
            foreach (var kv in cooldowns) if (Time.time > kv.Value || !kv.Key) expired.Add(kv.Key);
            foreach (var e in expired) cooldowns.Remove(e);
        }

        void Burn(Vector3 pos, GameManager gm)
        {
            int n = Physics.OverlapSphereNonAlloc(pos, 0.6f, Buffer, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var e = Buffer[i].GetComponentInParent<Enemy>();
                if (e == null || !e.CanBeHit || cooldowns.ContainsKey(e)) continue;
                cooldowns[e] = Time.time + 0.45f;
                var push = e.transform.position - transform.position;
                push.y = 0f;
                gm.DealDamage(e, gm.stats.damage * 0.7f, push.normalized * 3f, false);
                FX.Hit(pos, new Color(1f, 0.6f, 0.2f));
                Sfx.Play("impactGeneric_light", 0.25f, 1.2f, 0.1f);
            }
        }

        Transform CreateWisp()
        {
            var go = new GameObject("Wisp");
            FX.GlowQuad(go.transform, "light_01", new Color(1f, 0.55f, 0.2f) * 2.5f, 1.3f);
            FX.GlowQuad(go.transform, "flame_03", new Color(1f, 0.8f, 0.4f) * 2f, 0.8f);
            return go.transform;
        }

        void OnDestroy()
        {
            foreach (var w in wisps) if (w) Destroy(w.gameObject);
        }
    }
}
