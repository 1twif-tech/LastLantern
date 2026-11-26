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
        public bool gameOver;
        public string gameOverTitle, gameOverReason;
        public bool IsPlaying => !gameOver;

        float spawnTimer = 3f;
        float elapsed;
        bool ghostHintShown;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Enemy.All.Clear();

            SetupWorldLighting();
            FX.Init();
            arena = new Arena();
            arena.Build();
            Lantern.Create();
            PlayerController.Create(new Vector3(0f, 0f, -3.5f));
            CameraRig.Create(FogColor);
            gameObject.AddComponent<GameUI>();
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
            if (gameOver) return;
            float dt = Time.deltaTime;
            elapsed += dt;

            // TODO: proper waves
            spawnTimer -= dt;
            if (spawnTimer <= 0f && Enemy.All.Count < 25)
            {
                spawnTimer = Mathf.Max(0.5f, 2.2f - elapsed * 0.01f) * Random.Range(0.6f, 1.4f);
                float r = Random.value;
                if (elapsed > 45f && r < 0.2f) SpawnGhost();
                else SpawnAtGate(r < 0.5f ? EnemyKind.Skeleton : EnemyKind.Zombie);
            }
        }

        void SpawnAtGate(EnemyKind kind)
        {
            var gate = arena.gateSpawns[Random.Range(0, 4)];
            var side = Vector3.Cross(Vector3.up, gate.normalized);
            var pos = gate + side * Random.Range(-1.5f, 1.5f) + gate.normalized * Random.Range(0f, 2f);
            Enemy.Spawn(EnemyDef.Get(kind), pos);
        }

        void SpawnGhost()
        {
            Enemy.Spawn(EnemyDef.Get(EnemyKind.Ghost), Arena.Dir(Random.Range(0f, 360f)) * (Arena.Radius + 3f));
            if (!ghostHintShown)
            {
                ghostHintShown = true;
                GameUI.ShowBanner("Призраков можно ранить только в свете фонаря!", 4f, new Color(0.6f, 0.8f, 1f));
            }
        }

        public void DealDamage(Enemy e, float amount, Vector3 knockback, bool canCrit)
        {
            if (!e || !e.CanBeHit) return;
            if (e.IsLit) amount *= 1.25f;
            e.TakeDamage(amount, knockback);

            var p = e.transform.position + Vector3.up * (e.def.height + 0.2f);
            GameUI.Popup(p, Mathf.RoundToInt(amount).ToString(), e.IsLit ? new Color(1f, 0.9f, 0.7f) : new Color(0.75f, 0.8f, 0.95f), 1f);
        }

        public void OnEnemyKilled(Enemy e)
        {
            kills++;
        }

        public void OnPlayerDied()
        {
            GameOver("ВЫ ПАЛИ", "Смотритель погиб, и тьма поглотила кладбище.");
        }

        public void OnLanternDestroyed()
        {
            GameOver("СВЕТ ПОГАС", "Последний фонарь потух. Теперь мертвецы бродят свободно.");
        }

        void GameOver(string title, string reason)
        {
            if (gameOver) return;
            gameOver = true;
            gameOverTitle = title;
            gameOverReason = reason;
            Time.timeScale = 0.4f;
        }
    }
}
