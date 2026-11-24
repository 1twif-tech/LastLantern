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

            SetupWorldLighting();
            FX.Init();
            arena = new Arena();
            arena.Build();
            Lantern.Create();
            PlayerController.Create(new Vector3(0f, 0f, -3.5f));
            CameraRig.Create(FogColor);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void SetupWorldLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.fogColor = FogColor;

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        }
    }
}
