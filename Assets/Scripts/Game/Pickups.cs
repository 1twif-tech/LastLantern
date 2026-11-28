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
}
