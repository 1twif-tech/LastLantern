using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLantern
{
    public class Projectile : MonoBehaviour
    {
        static readonly Collider[] Buffer = new Collider[24];

        Vector3 dir;
        float speed, damage, life, radius;
        int pierceLeft;
        Color color;
        readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

        public static void Spawn(Vector3 pos, Vector3 dir, float damage, float speed, int pierce, float size, Color color)
        {
            var go = new GameObject("Bolt");
            go.transform.position = pos;
            var p = go.AddComponent<Projectile>();
            p.dir = dir.normalized;
            p.speed = speed;
            p.damage = damage;
            p.pierceLeft = pierce;
            p.radius = size;
            p.life = 1.4f;
            p.color = color;

            FX.GlowQuad(go.transform, "light_01", color * 2.2f, size * 3.2f);
            FX.GlowQuad(go.transform, "magic_02", Color.Lerp(color, Color.white, 0.5f) * 1.5f, size * 2f);

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.14f;
            tr.minVertexDistance = 0.1f;
            tr.widthMultiplier = size * 1.4f;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.sharedMaterial = FX.SoftLineMaterial;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.receiveShadows = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            transform.position += dir * speed * dt;
            life -= dt;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            int n = Physics.OverlapSphereNonAlloc(transform.position, radius + 0.15f, Buffer, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var e = Buffer[i].GetComponentInParent<Enemy>();
                if (e == null || alreadyHit.Contains(e) || !e.CanBeHit) continue;
                alreadyHit.Add(e);
                GameManager.Instance.DealDamage(e, damage, dir * 4f, true);
                FX.Hit(transform.position, color);
                if (pierceLeft-- <= 0)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
