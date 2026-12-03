using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastLantern
{
    public enum GameState { Title, WaveBreak, WaveActive, LevelUp, Paused, GameOver }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        const string BestWaveKey = "LastLantern_BestWave";
        static readonly Color FogColor = new Color(0.03f, 0.04f, 0.09f);

        public GameState State { get; private set; } = GameState.Title;
        public bool IsPlaying => State == GameState.WaveBreak || State == GameState.WaveActive;

        public readonly PlayerStats stats = new PlayerStats();
        [System.NonSerialized] public Arena arena;
        [System.NonSerialized] public List<Upgrade> upgrades;
        [System.NonSerialized] public Upgrade[] offer = new Upgrade[0];

        public int wave, kills, level = 1, xp, xpToNext, bestWave;
        public float breakTimer;
        public string gameOverTitle, gameOverReason;
        public Enemy boss;
        public bool CollectAllSouls => State == GameState.WaveBreak;
        public int EnemiesRemaining => Enemy.All.Count + spawnQueue.Count;

        GameState resumeState;
        int pendingLevelUps;
        readonly Queue<EnemyKind> spawnQueue = new Queue<EnemyKind>();
        float spawnTimer;
        bool ghostHintShown, bruteHintShown;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Enemy.All.Clear();
            SoulOrb.All.Clear();

            SetupWorldLighting();
            FX.Init();
            arena = new Arena();
            arena.Build();
            Lantern.Create();
            PlayerController.Create(new Vector3(0f, 0f, -3.5f));
            CameraRig.Create(FogColor);
            gameObject.AddComponent<GameUI>();

            upgrades = UpgradeCatalog.Create();
            xpToNext = XPForLevel(level);
            bestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void SetupWorldLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.22f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.fogColor = FogColor;

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.intensity = 0.8f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        }

        static int XPForLevel(int lvl) => 6 + (lvl - 1) * 5 + (lvl - 1) * (lvl - 1) / 2;

        void Update()
        {
            switch (State)
            {
                case GameState.Title:
                    if (GameInput.ConfirmPressed) StartGame();
                    else if (GameInput.EscPressed || GameInput.QuitPressed) QuitGame();
                    break;

                case GameState.WaveBreak:
                case GameState.WaveActive:
                    UpdatePlaying();
                    break;

                case GameState.LevelUp:
                    int choice = GameInput.ChoicePressed;
                    if (choice >= 0 && choice < offer.Length) ChooseUpgrade(choice);
                    break;

                case GameState.Paused:
                    if (GameInput.PausePressed) Resume();
                    else if (GameInput.RestartPressed) Restart();
                    else if (GameInput.QuitPressed) QuitGame();
                    break;

                case GameState.GameOver:
                    if (GameInput.RestartPressed) Restart();
                    else if (GameInput.QuitPressed) QuitGame();
                    break;
            }
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void UpdatePlaying()
        {
            if (GameInput.PausePressed)
            {
                resumeState = State;
                State = GameState.Paused;
                Time.timeScale = 0f;
                Sfx.Play("click", 0.5f, 0.85f);
                return;
            }

            if (GameInput.FlarePressed && Lantern.Instance)
            {
                if (Lantern.Instance.FlareReady) Lantern.Instance.Flare(45f + wave * 9f + stats.damage * 1.5f);
                else GameUI.ShowBanner("Вспышка ещё не заряжена", 0.8f, new Color(0.7f, 0.7f, 0.8f));
            }

            float dt = Time.deltaTime;
            if (State == GameState.WaveBreak)
            {
                breakTimer -= dt;
                if (breakTimer <= 0f) StartWave();
                return;
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0f && spawnQueue.Count > 0)
            {
                int burst = Mathf.Min(spawnQueue.Count, 1 + wave / 4);
                for (int i = 0; i < burst; i++) SpawnFromQueue(spawnQueue.Dequeue());
                spawnTimer = Mathf.Max(0.3f, 2f - wave * 0.12f) * Random.Range(0.6f, 1.4f);
            }

            if (spawnQueue.Count == 0 && Enemy.All.Count == 0) EndWave();
        }

        void StartGame()
        {
            wave = 0;
            State = GameState.WaveBreak;
            breakTimer = 3f;
            GameUI.ShowBanner("Защитите фонарь!", 2.5f, new Color(1f, 0.85f, 0.5f));
            Sfx.Play("confirmation", 0.6f);
        }

        void StartWave()
        {
            wave++;
            State = GameState.WaveActive;
            BuildWave(wave);
            spawnTimer = 0.5f;
            bool bossWave = wave % 5 == 0;
            GameUI.ShowBanner(bossWave ? "ВОЛНА " + wave + "  -  ПОВЕЛИТЕЛЬ ВАМПИРОВ ПРОБУДИЛСЯ" : "ВОЛНА " + wave, 2.5f,
                bossWave ? new Color(1f, 0.3f, 0.35f) : new Color(1f, 0.85f, 0.5f));
            Sfx.Play("impactBell_heavy", 0.7f, bossWave ? 0.6f : 0.8f);
        }

        void BuildWave(int w)
        {
            spawnQueue.Clear();
            int budget = 4 + w * 4 + w * w / 4;
            bool bossWave = w % 5 == 0;
            if (bossWave) budget = budget * 2 / 3;

            var list = new List<EnemyKind>();
            while (budget > 0)
            {
                var kind = PickKind(w);
                int cost = EnemyDef.Get(kind).cost;
                if (cost > budget) kind = EnemyKind.Zombie;
                list.Add(kind);
                budget -= Mathf.Max(1, EnemyDef.Get(kind).cost);
            }
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            if (bossWave) list.Insert(Mathf.Min(3, list.Count), EnemyKind.VampireLord);
            foreach (var k in list) spawnQueue.Enqueue(k);
        }

        static EnemyKind PickKind(int w)
        {
            float zombie = 3f, skeleton = w >= 2 ? 3f : 0f, ghost = w >= 3 ? 2f : 0f, brute = w >= 4 ? 0.8f + w * 0.05f : 0f;
            float r = Random.value * (zombie + skeleton + ghost + brute);
            if ((r -= zombie) < 0f) return EnemyKind.Zombie;
            if ((r -= skeleton) < 0f) return EnemyKind.Skeleton;
            if ((r -= ghost) < 0f) return EnemyKind.Ghost;
            return EnemyKind.Brute;
        }

        void SpawnFromQueue(EnemyKind kind)
        {
            var def = EnemyDef.Get(kind);
            bool rise = kind == EnemyKind.Zombie && wave >= 3 && Random.value < 0.3f && arena.graveSpots.Count > 0;
            Vector3 pos;
            if (rise)
            {
                pos = arena.graveSpots[Random.Range(0, arena.graveSpots.Count)];
                var player = PlayerController.Instance;
                if (player && (pos - player.transform.position).sqrMagnitude < 36f)
                    pos = arena.graveSpots[Random.Range(0, arena.graveSpots.Count)];
            }
            else if (def.ghost)
            {
                pos = Arena.Dir(Random.Range(0f, 360f)) * (Arena.Radius + 3f);
            }
            else
            {
                var gate = arena.gateSpawns[Random.Range(0, 4)];
                var side = Vector3.Cross(Vector3.up, gate.normalized);
                pos = gate + side * Random.Range(-1.5f, 1.5f) + gate.normalized * Random.Range(0f, 2f);
            }
            SpawnEnemy(kind, pos, rise);
        }

        public Enemy SpawnEnemy(EnemyKind kind, Vector3 pos, bool rise)
        {
            var def = EnemyDef.Get(kind);
            float hpMul = 1f + 0.14f * (wave - 1);
            float speedMul = Mathf.Min(1.3f, 1f + 0.015f * (wave - 1));
            if (def.boss) hpMul = 1f + 0.5f * (wave / 5 - 1);
            var e = Enemy.Spawn(def, pos, rise, hpMul, speedMul);
            if (def.boss) boss = e;

            if (def.ghost && !ghostHintShown)
            {
                ghostHintShown = true;
                GameUI.ShowBanner("Призраков можно ранить только в свете фонаря!", 4f, new Color(0.6f, 0.8f, 1f));
            }
            if (kind == EnemyKind.Brute && !bruteHintShown)
            {
                bruteHintShown = true;
                GameUI.ShowBanner("К фонарю идёт могильный громила!", 3f, new Color(1f, 0.55f, 0.45f));
            }
            return e;
        }

        void EndWave()
        {
            State = GameState.WaveBreak;
            breakTimer = 6f;
            boss = null;
            if (Lantern.Instance) Lantern.Instance.Heal(Lantern.Instance.maxHP * 0.15f);
            if (wave > bestWave)
            {
                bestWave = wave;
                PlayerPrefs.SetInt(BestWaveKey, bestWave);
                PlayerPrefs.Save();
            }
            GameUI.ShowBanner("ВОЛНА " + wave + " ОТБИТА", 2.5f, new Color(0.6f, 1f, 0.7f));
            Sfx.Play("impactBell_heavy", 0.5f, 1.25f);
        }

        public void DealDamage(Enemy e, float amount, Vector3 knockback, bool canCrit)
        {
            if (!e || !e.CanBeHit) return;
            bool crit = canCrit && Random.value < stats.critChance;
            if (crit) amount *= stats.critMultiplier;
            if (e.IsLit) amount *= 1.25f;
            e.TakeDamage(amount, knockback);

            var p = e.transform.position + Vector3.up * (e.def.height + 0.2f);
            if (crit)
            {
                FX.Crit(p);
                GameUI.Popup(p, Mathf.RoundToInt(amount) + "!", new Color(1f, 0.85f, 0.3f), 1.35f);
            }
            else
            {
                GameUI.Popup(p, Mathf.RoundToInt(amount).ToString(), e.IsLit ? new Color(1f, 0.9f, 0.7f) : new Color(0.75f, 0.8f, 0.95f), 1f);
            }
        }

        public void OnEnemyKilled(Enemy e)
        {
            kills++;
            SoulOrb.Spawn(e.transform.position, e.def.xp, e.def.soulColor);
            if (Lantern.Instance) Lantern.Instance.AddFlareCharge(e.def.boss ? 0.5f : (e.def.elite ? 0.12f : 0.035f));
            if (e == boss)
            {
                boss = null;
                CameraRig.Shake(0.6f);
                GameUI.ShowBanner("ПОВЕЛИТЕЛЬ ВАМПИРОВ ПОВЕРЖЕН", 3f, new Color(1f, 0.85f, 0.5f));
                Sfx.Play("lowFrequency_explosion", 1f, 0.9f);
            }

            if (stats.emberBurst > 0)
            {
                float radius = 2.2f + stats.emberBurst * 0.3f;
                float dmg = stats.damage * 0.35f * stats.emberBurst;
                FX.Embers(e.transform.position + Vector3.up * 0.6f, 14);
                FX.Ring(e.transform.position, radius, new Color(1f, 0.5f, 0.15f) * 1.5f, 0.35f);
                Sfx.PlayAt("explosionCrunch", e.transform.position, 0.35f, 1.1f, 0.08f);
                foreach (var other in Enemy.All.ToArray())
                {
                    if (!other || other == e) continue;
                    var d = other.transform.position - e.transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude <= radius * radius) DealDamage(other, dmg, d.normalized * 3f, false);
                }
            }
        }

        public void AddXP(int amount)
        {
            xp += amount;
            while (xp >= xpToNext)
            {
                xp -= xpToNext;
                level++;
                xpToNext = XPForLevel(level);
                pendingLevelUps++;
            }
            if (pendingLevelUps > 0 && IsPlaying) OpenLevelUp();
        }

        void OpenLevelUp()
        {
            var pool = upgrades.FindAll(u => u.Available);
            if (pool.Count == 0)
            {
                pendingLevelUps = 0;
                if (PlayerController.Instance) PlayerController.Instance.Heal(30f);
                return;
            }
            resumeState = State;
            State = GameState.LevelUp;
            Time.timeScale = 0f;
            Sfx.Play("confirmation", 0.7f, 1.1f);

            int n = Mathf.Min(3, pool.Count);
            offer = new Upgrade[n];
            for (int i = 0; i < n; i++)
            {
                int idx = Random.Range(0, pool.Count);
                offer[i] = pool[idx];
                pool.RemoveAt(idx);
            }
        }

        public void ChooseUpgrade(int index)
        {
            if (State != GameState.LevelUp || index < 0 || index >= offer.Length) return;
            var u = offer[index];
            u.stacks++;
            u.apply(this);
            pendingLevelUps--;
            FX.Magic(PlayerController.Instance ? PlayerController.Instance.transform.position + Vector3.up : Vector3.zero, u.color, 20);
            Sfx.Play("select", 0.7f);

            State = resumeState;
            Time.timeScale = 1f;
            if (pendingLevelUps > 0) OpenLevelUp();
        }

        void Resume()
        {
            State = resumeState;
            Time.timeScale = 1f;
            Sfx.Play("click", 0.5f);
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
            if (State == GameState.GameOver) return;
            State = GameState.GameOver;
            gameOverTitle = title;
            gameOverReason = reason;
            int survived = Mathf.Max(0, wave - 1);
            if (survived > bestWave)
            {
                bestWave = survived;
                PlayerPrefs.SetInt(BestWaveKey, bestWave);
                PlayerPrefs.Save();
            }
            Time.timeScale = 0.4f;
            CameraRig.Shake(0.5f);
            Sfx.Play("impactBell_heavy", 0.9f, 0.5f);
            Sfx.Play("lowFrequency_explosion", 0.7f, 0.6f);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                Destroy(go);
            new GameObject("Game").AddComponent<GameManager>();
        }
    }
}
