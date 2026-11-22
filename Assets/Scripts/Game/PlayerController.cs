using UnityEngine;

namespace LastLantern
{
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        const float Radius = 0.4f;
        const float MoveSpeed = 6f;
        const float ArenaRadius = 20f;

        Rigidbody rb;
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
            // placeholder until the real model is in
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);

            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = Radius;
            col.height = 1.6f;
            col.center = new Vector3(0f, 0.8f, 0f);
        }

        void Update()
        {
            var m = GameInput.Move;
            moveInput = new Vector3(m.x, 0f, m.y);
        }

        void FixedUpdate()
        {
            rb.linearVelocity = moveInput * MoveSpeed;

            var p = rb.position;
            var flat = new Vector3(p.x, 0f, p.z);
            if (flat.magnitude > ArenaRadius)
            {
                flat = flat.normalized * ArenaRadius;
                rb.position = new Vector3(flat.x, p.y, flat.z);
            }
        }
    }
}
