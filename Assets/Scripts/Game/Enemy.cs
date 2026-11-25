using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public enum EnemyKind { Zombie, Skeleton }

    public class EnemyDef
    {
        public EnemyKind kind;
        public string displayName;
        public string model;
        public float height, hp, speed, damage, attackCooldown, radius, mass;
        public int xp;
        public Color tint = Color.white;
        public Color soulColor = new Color(0.5f, 1f, 0.8f);

        public static EnemyDef Get(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Skeleton:
                    return new EnemyDef
                    {
                        kind = kind, displayName = "Скелет", model = "character-skeleton", height = 1.5f, hp = 16f, speed = 4.3f,
                        damage = 7f, attackCooldown = 0.9f, radius = 0.35f, mass = 1f, xp = 2,
                        soulColor = new Color(0.9f, 0.9f, 1f)
                    };
                default:
                    return new EnemyDef
                    {
                        kind = EnemyKind.Zombie, displayName = "Зомби", model = "character-zombie", height = 1.6f, hp = 30f, speed = 2.2f,
                        damage = 9f, attackCooldown = 1.2f, radius = 0.38f, mass = 2f, xp = 2
                    };
            }
        }
    }

    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        enum State { Moving, Attacking, Dying }

        public EnemyDef def;
        public float hp, maxHp;

        public bool Alive => state != State.Dying;
        public bool CanBeHit => Alive;

        State state;
        float stateTimer, attackTimer, pendingHit = -1f, flash, speedMultiplier = 1f;
        Vector3 moveDir, knock;
        Rigidbody rb;
        CapsuleCollider col;
        Transform visual;
        CharacterAnimator anim;
        ModelTint tint;

        public static Enemy Spawn(EnemyDef def, Vector3 position)
        {
            var go = new GameObject(def.displayName);
            go.transform.position = new Vector3(position.x, 0f, position.z);
            var e = go.AddComponent<Enemy>();
            e.Init(def);
            return e;
        }

        void Init(EnemyDef d)
        {
            def = d;
            maxHp = hp = d.hp;
            speedMultiplier = Random.Range(0.92f, 1.08f);

            visual = ModelLibrary.Spawn(d.model, transform.position, 0f, d.height, transform).transform;
            visual.localPosition = Vector3.zero;
            var model = visual.Find("Model");
            if (model) model.localRotation *= Quaternion.Euler(0f, ModelLibrary.CharacterYawOffset, 0f);
            anim = new CharacterAnimator(visual.gameObject);
            tint = new ModelTint(visual.gameObject);
            if (d.tint != Color.white) tint.SetBaseColor(d.tint);

            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass = d.mass;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = d.radius;
            col.height = d.height;
            col.center = new Vector3(0f, d.height * 0.5f, 0f);

            state = State.Moving;
            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            flash = Mathf.Max(0f, flash - dt * 7f);
            tint.SetFlash(Color.white, flash * 0.9f);

            if (state == State.Dying)
            {
                stateTimer += dt;
                if (stateTimer > 1.1f) visual.localPosition += Vector3.down * dt * 1.2f;
                if (stateTimer > 2.2f) Destroy(gameObject);
                return;
            }
            Think(dt);
        }

        void Think(float dt)
        {
            attackTimer -= dt;
            var player = PlayerController.Instance;
            if (!player || player.Dead)
            {
                anim.Loop("idle");
                moveDir = Vector3.zero;
                return;
            }
            var target = player.transform.position;
            float reach = def.radius + 0.45f + 0.35f;
            var pos = transform.position;

            // walkers outside the fence head for the nearest gate first
            var waypoint = target;
            var flatPos = new Vector3(pos.x, 0f, pos.z);
            if (flatPos.magnitude > Arena.Radius + 0.3f && GameManager.Instance && GameManager.Instance.arena != null)
                waypoint = GameManager.Instance.arena.NearestGateInside(flatPos);

            var to = target - pos;
            to.y = 0f;
            float dist = to.magnitude;

            if (pendingHit >= 0f)
            {
                pendingHit -= dt;
                if (pendingHit < 0f && dist <= reach * 1.4f) player.TakeDamage(def.damage, transform.position);
            }

            if (dist <= reach && waypoint == target)
            {
                state = State.Attacking;
                moveDir = Vector3.zero;
                Face(to);
                if (attackTimer <= 0f)
                {
                    attackTimer = def.attackCooldown;
                    pendingHit = 0.3f;
                    anim.OneShot("attack-melee-right", 1.2f);
                }
                else anim.Loop("idle");
            }
            else
            {
                state = State.Moving;
                var w = waypoint - pos;
                w.y = 0f;
                moveDir = Steer(w.normalized);
                Face(moveDir);
                float spd = def.speed * speedMultiplier;
                anim.Loop(spd > 3.5f ? "sprint" : "walk", spd / (spd > 3.5f ? 5f : 2.2f));
            }
        }

        Vector3 Steer(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return dir;
            var origin = transform.position + Vector3.up * 0.5f;
            if (Physics.SphereCast(origin, def.radius * 0.8f, dir, out var hit, 1.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                var c = hit.collider;
                if (!c.GetComponentInParent<Enemy>() && !c.GetComponentInParent<PlayerController>() && !c.GetComponentInParent<Lantern>())
                {
                    var n = hit.normal;
                    n.y = 0f;
                    var tangent = Vector3.Cross(Vector3.up, n).normalized;
                    if (Vector3.Dot(tangent, dir) < 0f) tangent = -tangent;
                    return (tangent * 1.3f + dir * 0.4f).normalized;
                }
            }
            return dir;
        }

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        void FixedUpdate()
        {
            if (rb == null || state == State.Dying) return;
            var v = (state == State.Moving ? moveDir * def.speed * speedMultiplier : Vector3.zero) + knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 30f * Time.fixedDeltaTime);
            rb.linearVelocity = v;
        }

        public void TakeDamage(float amount, Vector3 knockback)
        {
            if (!CanBeHit) return;
            hp -= amount;
            flash = 1f;
            knock += knockback;
            if (hp <= 0f) Die();
        }

        void Die()
        {
            state = State.Dying;
            stateTimer = 0f;
            moveDir = Vector3.zero;
            All.Remove(this);
            col.enabled = false;
            rb.isKinematic = true;
            anim.OneShot("die", 1f, true);
            FX.Death(transform.position, def.soulColor);
            if (GameManager.Instance) GameManager.Instance.OnEnemyKilled(this);
        }
    }
}
