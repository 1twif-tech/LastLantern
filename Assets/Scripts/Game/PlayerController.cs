using UnityEngine;

namespace LastLantern
{
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        const float Radius = 0.4f;
        const float MoveSpeed = 6f;

        public Vector3 AimPoint { get; private set; }

        Rigidbody rb;
        Transform visual;
        CharacterAnimator anim;
        Light personalLight;
        Vector3 aimDir = Vector3.forward;
        Vector3 moveInput;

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
            visual = ModelLibrary.Spawn("character-keeper", transform.position, 0f, 1.6f, transform).transform;
            visual.localPosition = Vector3.zero;
            var model = visual.Find("Model");
            if (model) model.localRotation *= Quaternion.Euler(0f, ModelLibrary.CharacterYawOffset, 0f);
            anim = new CharacterAnimator(visual.gameObject);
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
            personalLight.range = 4f;
            personalLight.intensity = 1.5f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateAim();
            var m = GameInput.Move;
            moveInput = new Vector3(m.x, 0f, m.y);

            Vector3 face = moveInput.sqrMagnitude > 0.01f ? moveInput : aimDir;
            if (face.sqrMagnitude > 0.001f)
                visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-18f * dt));

            if (moveInput.sqrMagnitude > 0.01f) anim.Loop("walk", MoveSpeed / 4f);
            else anim.Loop("idle");
        }

        void UpdateAim()
        {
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

        void FixedUpdate()
        {
            if (rb == null) return;
            rb.linearVelocity = moveInput * MoveSpeed;

            var p = rb.position;
            var flat = new Vector3(p.x, 0f, p.z);
            float max = Arena.Radius - 0.8f;
            if (flat.magnitude > max)
            {
                flat = flat.normalized * max;
                rb.position = new Vector3(flat.x, p.y, flat.z);
            }
        }
    }
}
