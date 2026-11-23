using UnityEngine;
using UnityEngine.Rendering;

namespace LastLantern
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        static readonly Color FogColor = new Color(0.03f, 0.04f, 0.09f);

        public Arena arena;

        void Awake()
        {
            Instance = this;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.4f);

            var sun = new GameObject("Moonlight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.55f, 0.65f, 1f);
            sun.intensity = 1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            arena = new Arena();
            arena.Build();
            PlayerController.Create(new Vector3(0f, 0f, -3.5f));
            CameraRig.Create(FogColor);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
