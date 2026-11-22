using UnityEngine;

namespace LastLantern
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        static readonly Color FogColor = new Color(0.03f, 0.04f, 0.09f);

        void Awake()
        {
            Instance = this;

            var sun = new GameObject("Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1f;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            ground.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = new Color(0.15f, 0.22f, 0.14f) };

            PlayerController.Create(Vector3.zero);
            CameraRig.Create(FogColor);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
