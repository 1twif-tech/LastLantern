using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public enum EnemyKind { Zombie, Skeleton, Ghost, Brute, VampireLord }

    public class EnemyDef
    {
        public EnemyKind kind;
        public string displayName;
        public string model;
        public float height, hp, speed, damage, attackCooldown, radius, mass;
        public int xp, cost;
        public bool targetsPlayer, ghost, elite, boss;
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
                        damage = 7f, attackCooldown = 0.9f, radius = 0.35f, mass = 1f, xp = 2, cost = 1, targetsPlayer = true,
                        soulColor = new Color(0.9f, 0.9f, 1f)
                    };
                case EnemyKind.Ghost:
                    return new EnemyDef
                    {
                        kind = kind, displayName = "Призрак", model = "character-ghost", height = 1.5f, hp = 22f, speed = 2.6f,
                        damage = 12f, attackCooldown = 1.3f, radius = 0.4f, mass = 1f, xp = 3, cost = 2, ghost = true,
                        tint = new Color(0.75f, 0.9f, 1f), soulColor = new Color(0.6f, 0.8f, 1f)
                    };
                case EnemyKind.Brute:
                    return new EnemyDef
                    {
                        kind = kind, displayName = "Могильный громила", model = "character-zombie", height = 2.5f, hp = 170f, speed = 1.9f,
                        damage = 28f, attackCooldown = 1.6f, radius = 0.65f, mass = 8f, xp = 12, cost = 6, elite = true,
                        tint = new Color(1f, 0.62f, 0.55f), soulColor = new Color(1f, 0.5f, 0.4f)
                    };
                case EnemyKind.VampireLord:
                    return new EnemyDef
                    {
                        kind = kind, displayName = "Повелитель вампиров", model = "character-vampire", height = 2.7f, hp = 900f, speed = 3.4f,
                        damage = 22f, attackCooldown = 1.1f, radius = 0.6f, mass = 25f, xp = 60, cost = 0, targetsPlayer = true,
                        boss = true, elite = true, soulColor = new Color(1f, 0.25f, 0.35f)
                    };
                default:
                    return new EnemyDef
                    {
                        kind = EnemyKind.Zombie, displayName = "Зомби", model = "character-zombie", height = 1.6f, hp = 30f, speed = 2.2f,
                        damage = 9f, attackCooldown = 1.2f, radius = 0.38f, mass = 2f, xp = 2, cost = 1
                    };
            }
        }
    }

    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        enum State { Rising, Moving, Attacking, Dying }

        const float RiseTime = 1f;

        [System.NonSerialized] public EnemyDef def;
        public float hp, maxHp;

        public bool Alive => state != State.Dying;
        public bool IsLit { get; private set; }
        public bool CanBeHit => Alive && state != State.Rising && (!def.ghost || IsLit || Time.time < revealedUntil);

        State state;
        float stateTimer, attackTimer, pendingHit = -1f, flash, speedMultiplier = 1f, revealedUntil;
        float summonTimer = 6f, blinkTimer = 4f;
        bool attackingPlayer;
        Vector3 moveDir, knock;
        Rigidbody rb;
        CapsuleCollider col;
        Transform visual;
        CharacterAnimator anim;
        ModelTint tint;
        float seed;

        public static Enemy Spawn(EnemyDef def, Vector3 position, bool rise, float hpMultiplier, float speedMultiplier)
        {
            var go = new GameObject(def.displayName);
            go.transform.position = new Vector3(position.x, 0f, position.z);
            var e = go.AddComponent<Enemy>();
            e.Init(def, rise, hpMultiplier, speedMultiplier);
            return e;
        }

        void Init(EnemyDef d, bool rise, float hpMultiplier, float speedMul)
        {
            def = d;
            maxHp = hp = d.hp * hpMultiplier;
            speedMultiplier = speedMul * Random.Range(0.92f, 1.08f);
            seed = Random.value * 100f;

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

            if (d.ghost)
            {
                rb.isKinematic = true;
                col.isTrigger = true;
            }

            if (rise)
            {
                state = State.Rising;
                rb.isKinematic = true;
                visual.localPosition = new Vector3(0f, -d.height, 0f);
                FX.Dirt(transform.position);
                Sfx.PlayAt("impactSoft_medium", transform.position, 0.6f, 0.7f);
                anim.Loop("idle");
            }
            else
            {
                state = State.Moving;
            }

            if (d.boss)
            {
                FX.Ring(transform.position, 4f, new Color(1f, 0.2f, 0.3f) * 2f, 1f);
                Sfx.Play("lowFrequency_explosion", 1f, 0.7f);
                var l = new GameObject("BossAura").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.localPosition = new Vector3(0f, 2f, 0f);
                l.type = LightType.Point;
                l.color = new Color(1f, 0.15f, 0.25f);
                l.range = 5f;
                l.intensity = 3f;
            }

            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        public void Reveal()
        {
            revealedUntil = Time.time + 5f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            IsLit = Lantern.Instance && Lantern.Instance.IsLit(transform.position);
            flash = Mathf.Max(0f, flash - dt * 7f);
            tint.SetFlash(Color.white, flash * 0.9f);
            if (def.ghost) UpdateGhost();

            switch (state)
            {
                case State.Rising:
                    stateTimer += dt;
                    float t = Mathf.Clamp01(stateTimer / RiseTime);
                    float ease = 1f - (1f - t) * (1f - t);
                    visual.localPosition = new Vector3(Mathf.Sin(stateTimer * 40f) * 0.04f * (1f - t), Mathf.Lerp(-def.height, 0f, ease), 0f);
                    if (Random.value < 0.3f) FX.Dirt(transform.position);
                    if (t >= 1f)
                    {
                        visual.localPosition = Vector3.zero;
                        state = State.Moving;
                        if (!def.ghost) rb.isKinematic = false;
                    }
                    break;

                case State.Dying:
                    stateTimer += dt;
                    if (stateTimer > 1.1f) visual.localPosition += Vector3.down * dt * 1.2f;
                    if (stateTimer > 2.2f) Destroy(gameObject);
                    break;

                default:
                    Think(dt);
                    break;
            }
        }

        void UpdateGhost()
        {
            if (state == State.Dying) return;
            bool visible = CanBeHit || state == State.Rising;
            float bob = Mathf.Sin(Time.time * 2.5f + seed) * 0.15f + 0.35f;
            if (state != State.Rising) visual.localPosition = new Vector3(0f, bob, 0f);
            if (visible)
            {
                tint.SetVisible(true);
                tint.SetBaseColor(def.tint);
            }
            else
            {
                // in darkness ghosts are just a faint flicker
                tint.SetVisible(Mathf.PerlinNoise(Time.time * 4f, seed) > 0.72f);
                tint.SetBaseColor(new Color(0.4f, 0.5f, 0.9f));
                if (Random.value < 0.08f) FX.Magic(transform.position + Vector3.up * 0.9f, new Color(0.4f, 0.55f, 1f, 0.5f), 1);
            }
        }

        Vector3 TargetPosition(out float reach, out bool isPlayer)
        {
            var player = PlayerController.Instance;
            var lantern = Lantern.Instance;
            isPlayer = def.targetsPlayer && player && !player.Dead;
            if (isPlayer)
            {
                reach = def.radius + 0.45f + 0.35f;
                return player.transform.position;
            }
            reach = Lantern.BodyRadius + def.radius + 0.3f;
            return lantern ? lantern.transform.position : Vector3.zero;
        }

        void Think(float dt)
        {
            attackTimer -= dt;
            var target = TargetPosition(out float reach, out bool isPlayer);
            var pos = transform.position;

            // walkers outside the fence head for the nearest gate first
            var waypoint = target;
            var flatPos = new Vector3(pos.x, 0f, pos.z);
            if (!def.ghost && flatPos.magnitude > Arena.Radius + 0.3f && GameManager.Instance && GameManager.Instance.arena != null)
                waypoint = GameManager.Instance.arena.NearestGateInside(flatPos);

            var to = target - pos;
            to.y = 0f;
            float dist = to.magnitude;

            if (pendingHit >= 0f)
            {
                pendingHit -= dt;
                if (pendingHit < 0f && dist <= reach * 1.4f) ApplyHit(isPlayer);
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
                    attackingPlayer = isPlayer;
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

            if (def.boss) BossAbilities(dt, isPlayer, dist);
        }

        void ApplyHit(bool isPlayer)
        {
            if (attackingPlayer && isPlayer && PlayerController.Instance)
                PlayerController.Instance.TakeDamage(def.damage, transform.position);
            else if (!attackingPlayer && Lantern.Instance)
                Lantern.Instance.TakeDamage(def.damage * 0.6f);
        }

        void BossAbilities(float dt, bool chasingPlayer, float dist)
        {
            summonTimer -= dt;
            blinkTimer -= dt;
            var gm = GameManager.Instance;
            if (summonTimer <= 0f && gm)
            {
                summonTimer = 7f;
                anim.OneShot("emote-yes");
                Sfx.PlayAt("forceField", transform.position, 0.7f, 0.6f);
                for (int i = 0; i < 3; i++)
                {
                    var p = transform.position + Quaternion.Euler(0f, i * 120f + Random.Range(-20f, 20f), 0f) * Vector3.forward * 2.5f;
                    if (p.magnitude > Arena.Radius - 1.5f) p = p.normalized * (Arena.Radius - 1.5f);
                    gm.SpawnEnemy(EnemyKind.Skeleton, p, true);
                }
            }
            if (chasingPlayer && blinkTimer <= 0f && dist > 7f && PlayerController.Instance)
            {
                blinkTimer = 5f;
                FX.Death(transform.position, def.soulColor);
                var pp = PlayerController.Instance.transform.position;
                var offset = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 3.5f;
                var np = pp + offset;
                if (np.magnitude > Arena.Radius - 1.5f) np = np.normalized * (Arena.Radius - 1.5f);
                rb.position = new Vector3(np.x, 0f, np.z);
                transform.position = rb.position;
                FX.Death(transform.position, def.soulColor);
                FX.Ring(transform.position, 2.5f, new Color(1f, 0.2f, 0.3f) * 2f, 0.5f);
                Sfx.Play("forceField", 0.8f, 1.3f);
            }
        }

        Vector3 Steer(Vector3 dir)
        {
            if (def.ghost || dir.sqrMagnitude < 0.0001f) return dir;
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
            if (rb == null || state == State.Dying || state == State.Rising) return;
            var v = (state == State.Moving ? moveDir * def.speed * speedMultiplier : Vector3.zero) + knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 30f * Time.fixedDeltaTime);
            if (rb.isKinematic) rb.MovePosition(rb.position + v * Time.fixedDeltaTime);
            else rb.linearVelocity = v;
        }

        public void TakeDamage(float amount, Vector3 knockback)
        {
            if (!CanBeHit) return;
            hp -= amount;
            flash = 1f;
            float resist = def.boss ? 0.1f : (def.elite ? 0.3f : 1f);
            knock += knockback * resist;
            if (hp <= 0f) Die();
            else Sfx.PlayAt("impactPunch_medium", transform.position, 0.35f, def.elite ? 0.75f : 1f, 0.04f);
        }

        void Die()
        {
            state = State.Dying;
            stateTimer = 0f;
            moveDir = Vector3.zero;
            All.Remove(this);
            col.enabled = false;
            rb.isKinematic = true;
            tint.SetVisible(true);
            anim.OneShot("die", 1f, true);
            FX.Death(transform.position, def.soulColor);
            Sfx.PlayAt(def.ghost ? "forceField" : "impactPlank_medium", transform.position, def.ghost ? 0.35f : 0.55f,
                def.elite || def.boss ? 0.7f : 1f, 0.05f);
            if (GameManager.Instance) GameManager.Instance.OnEnemyKilled(this);
        }
    }
}
