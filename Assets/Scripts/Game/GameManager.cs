using UnityEngine;
using UnityEngine.Rendering;

namespace LastLantern
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        static readonly Color FogColor = new Color(0.03f, 0.04f, 0.09f);

        public Arena arena;
        public int kills;

        float spawnTimer = 3f;

        void Awake()
        {
            Instance = this;
            Enemy.All.Clear();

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

        void Update()
        {
            var player = PlayerController.Instance;
            if (!player || player.Dead) return;

            // TODO: proper waves
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f && Enemy.All.Count < 25)
            {
                spawnTimer = Random.Range(1f, 2.2f);
                var kind = Random.value < 0.3f ? EnemyKind.Skeleton : EnemyKind.Zombie;
                var gate = arena.gateSpawns[Random.Range(0, 4)];
                var side = Vector3.Cross(Vector3.up, gate.normalized);
                Enemy.Spawn(EnemyDef.Get(kind), gate + side * Random.Range(-1.5f, 1.5f));
            }
        }

        public void DealDamage(Enemy e, float amount, Vector3 knockback, bool canCrit)
        {
            if (!e || !e.CanBeHit) return;
            e.TakeDamage(amount, knockback);
        }

        public void OnEnemyKilled(Enemy e)
        {
            kills++;
        }

        public void OnPlayerDied()
        {
            Debug.Log("Keeper died. Kills: " + kills);
        }
    }
}
