using UnityEngine;

namespace LastLantern
{
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        static readonly Color BoltColor = new Color(0.45f, 0.8f, 1f);
        const float Radius = 0.4f;

        public float hp;
        public bool Dead { get; private set; }
        public bool AutoFire { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public float DashReady01 => 1f - Mathf.Clamp01(dashCooldownTimer / Stats.dashCooldown);

        Rigidbody rb;
        Transform visual;
        CharacterAnimator anim;
        ModelTint tint;
        Light personalLight;
        Vector3 aimDir = Vector3.forward;
        Vector3 moveInput;
        Vector3 dashDir;
        Vector3 knock;
        float fireTimer, dashTimer, dashCooldownTimer, invulnTimer, lastFireTime = -10f, flash, stepTimer;

        PlayerStats Stats => GameManager.Instance.stats;
        bool InLight => Lantern.Instance && Lantern.Instance.IsLit(transform.position);

        public static PlayerController Create(Vector3 position)
        {
            var go = new GameObject("Keeper");
            go.transform.position = position;
            var p = go.AddComponent<PlayerController>();
            p.Build();
            return p;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            hp = Stats.maxHP;
            visual = ModelLibrary.Spawn("character-keeper", transform.position, 0f, 1.6f, transform).transform;
            visual.localPosition = Vector3.zero;
            var model = visual.Find("Model");
            if (model) model.localRotation *= Quaternion.Euler(0f, ModelLibrary.CharacterYawOffset, 0f);
            anim = new CharacterAnimator(visual.gameObject);
            tint = new ModelTint(visual.gameObject);
            anim.Loop("idle");

            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = Radius;
            col.height = 1.6f;
            col.center = new Vector3(0f, 0.8f, 0f);

            var lightGo = new GameObject("KeeperLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            personalLight = lightGo.AddComponent<Light>();
            personalLight.type = LightType.Point;
            personalLight.color = new Color(0.6f, 0.75f, 1f);
            personalLight.range = 6f;
            personalLight.intensity = 4f;

            gameObject.AddComponent<OrbitFlames>();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (Dead || gm == null) return;
            float dt = Time.deltaTime;

            flash = Mathf.Max(0f, flash - dt * 6f);
            tint.SetFlash(new Color(1f, 0.25f, 0.2f), flash);
            invulnTimer -= dt;
            if (invulnTimer > 0f && dashTimer <= 0f) tint.SetVisible(Mathf.Repeat(Time.time * 14f, 1f) > 0.3f);
            else tint.SetVisible(true);

            if (!gm.IsPlaying)
            {
                moveInput = Vector3.zero;
                anim.Loop("idle");
                return;
            }

            if (Stats.regen > 0f) Heal(Stats.regen * dt);

            UpdateAim();
            var m = GameInput.Move;
            moveInput = new Vector3(m.x, 0f, m.y);

            if (GameInput.AutoFireToggle)
            {
                AutoFire = !AutoFire;
                GameUI.ShowBanner(AutoFire ? "Автострельба: ВКЛ" : "Автострельба: ВЫКЛ", 1f, Color.white);
                Sfx.Play("switch", 0.5f);
            }

            dashCooldownTimer -= dt;
            dashTimer -= dt;
            if (GameInput.DashPressed && dashCooldownTimer <= 0f)
            {
                dashDir = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : aimDir;
                dashTimer = 0.18f;
                dashCooldownTimer = Stats.dashCooldown;
                FX.Magic(transform.position + Vector3.up * 0.8f, BoltColor, 8);
                Sfx.Play("cloth", 0.9f, 1.2f);
            }

            stepTimer -= dt;
            if (dashTimer <= 0f && moveInput.sqrMagnitude > 0.01f && stepTimer <= 0f)
            {
                stepTimer = 1.3f / Stats.moveSpeed;
                Sfx.Play("footstep_grass", 0.3f);
            }
            if (dashTimer > 0f) FX.Magic(transform.position + Vector3.up * 0.8f, BoltColor, 1);

            fireTimer -= dt;
            if ((GameInput.FireHeld || AutoFire) && fireTimer <= 0f)
            {
                Shoot();
                float rate = Stats.fireRate * (Stats.sanctuary && InLight ? 1.15f : 1f);
                fireTimer = 1f / rate;
            }

            bool firing = Time.time - lastFireTime < 0.25f;
            Vector3 face = firing ? aimDir : (moveInput.sqrMagnitude > 0.01f ? moveInput : visual.forward);
            if (face.sqrMagnitude > 0.001f)
                visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-18f * dt));

            if (dashTimer > 0f) anim.Loop("sprint", 1.6f);
            else if (moveInput.sqrMagnitude > 0.01f) anim.Loop("walk", Stats.moveSpeed / 4f);
            else if (firing) anim.Loop("holding-right-shoot");
            else anim.Loop("idle");
        }

        void UpdateAim()
        {
            var stick = GameInput.AimStick;
            if (stick.sqrMagnitude > 0.1f)
            {
                aimDir = new Vector3(stick.x, 0f, stick.y).normalized;
                AimPoint = transform.position + aimDir * 6f;
                return;
            }
            var cam = CameraRig.Instance ? CameraRig.Instance.Cam : Camera.main;
            if (!cam) return;
            var ray = cam.ScreenPointToRay(GameInput.PointerScreen);
            var plane = new Plane(Vector3.up, new Vector3(0f, 0.9f, 0f));
            if (plane.Raycast(ray, out float enter))
            {
                var p = ray.GetPoint(enter);
                AimPoint = new Vector3(p.x, 0f, p.z);
                var d = AimPoint - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.04f) aimDir = d.normalized;
            }
        }

        void Shoot()
        {
            lastFireTime = Time.time;
            var s = Stats;
            int n = Mathf.Max(1, s.projectiles);
            float spread = n > 1 ? Mathf.Min(9f * (n - 1), 36f) : 0f;
            var origin = transform.position + Vector3.up * 0.9f + aimDir * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = n > 1 ? -spread * 0.5f + spread * i / (n - 1) : 0f;
                var dir = Quaternion.Euler(0f, a, 0f) * aimDir;
                Projectile.Spawn(origin, dir, s.damage, s.projectileSpeed, s.pierce, s.projectileSize, BoltColor);
            }
            FX.Magic(origin, BoltColor, 2);
            Sfx.Play("laserSmall", 0.22f, 1.1f, 0.05f);
        }

        void FixedUpdate()
        {
            if (rb == null) return;
            if (Dead || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            var v = moveInput * Stats.moveSpeed;
            if (dashTimer > 0f) v = dashDir * 22f;
            v += knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 40f * Time.fixedDeltaTime);
            rb.linearVelocity = v;

            var p = rb.position;
            var flat = new Vector3(p.x, 0f, p.z);
            float max = Arena.Radius - 0.8f;
            if (flat.magnitude > max)
            {
                flat = flat.normalized * max;
                rb.position = new Vector3(flat.x, p.y, flat.z);
            }
        }

        public void TakeDamage(float amount, Vector3 from)
        {
            if (Dead || invulnTimer > 0f || dashTimer > 0f) return;
            if (Stats.sanctuary && InLight) amount *= 0.75f;
            hp -= amount;
            invulnTimer = 0.6f;
            flash = 1f;
            var away = transform.position - from;
            away.y = 0f;
            knock = away.normalized * 7f;
            FX.Hit(transform.position + Vector3.up, new Color(1f, 0.3f, 0.25f));
            Sfx.Play("impactSoft_heavy", 0.8f, 0.9f);
            CameraRig.Shake(0.3f);
            PostFX.HurtPulse();
            GameUI.Popup(transform.position + Vector3.up * 2f, "-" + Mathf.RoundToInt(amount), new Color(1f, 0.35f, 0.3f), 1.1f);
            if (hp <= 0f)
            {
                hp = 0f;
                Dead = true;
                anim.OneShot("die", 1f, true);
                rb.linearVelocity = Vector3.zero;
                GameManager.Instance.OnPlayerDied();
            }
        }

        public void Heal(float amount)
        {
            if (Dead) return;
            hp = Mathf.Min(Stats.maxHP, hp + amount);
        }
    }
}
