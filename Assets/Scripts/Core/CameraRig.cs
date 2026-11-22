using UnityEngine;

namespace LastLantern
{
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        public Camera Cam { get; private set; }

        static readonly Vector3 Offset = new Vector3(0f, 17f, -11f);
        Vector3 focus, velocity;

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

        void LateUpdate()
        {
            var player = PlayerController.Instance;
            var target = player ? player.transform.position : Vector3.zero;
            focus = Vector3.SmoothDamp(focus, target, ref velocity, 0.15f);
            transform.position = focus + Offset;
            transform.rotation = Quaternion.LookRotation(-Offset + Vector3.up * 1f);
        }
    }
}
