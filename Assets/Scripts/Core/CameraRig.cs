using UnityEngine;

namespace LastLantern
{
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        public Camera Cam { get; private set; }

        static readonly Vector3 Offset = new Vector3(0f, 17f, -11f);
        Vector3 focus, velocity;
        float trauma;

        public static CameraRig Create(Color background)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var rig = go.AddComponent<CameraRig>();
            var cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            rig.Cam = cam;
            go.transform.SetPositionAndRotation(Offset, Quaternion.LookRotation(-Offset));
            PostFX.Setup(cam);
            return rig;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Shake(float amount)
        {
            if (Instance) Instance.trauma = Mathf.Min(1f, Instance.trauma + amount);
        }

        void LateUpdate()
        {
            var player = PlayerController.Instance;
            var target = Vector3.zero;
            if (player)
            {
                target = player.transform.position;
                var lead = player.AimPoint - target;
                lead.y = 0f;
                target += Vector3.ClampMagnitude(lead * 0.15f, 2.5f);
            }
            focus = Vector3.SmoothDamp(focus, target, ref velocity, 0.15f, Mathf.Infinity, Time.unscaledDeltaTime);

            trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.6f);
            float shake = trauma * trauma;
            float t = Time.unscaledTime * 25f;
            var shakeOffset = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, Mathf.PerlinNoise(t, 0.7f) - 0.5f) * shake * 1.6f;

            transform.position = focus + Offset + shakeOffset;
            transform.rotation = Quaternion.LookRotation(-Offset + Vector3.up * 1f);
        }
    }
}
