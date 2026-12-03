using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public class GameUI : MonoBehaviour
    {
        struct FloatingText
        {
            public Vector3 position;
            public string text;
            public Color color;
            public float age, size;
        }

        static readonly List<FloatingText> texts = new List<FloatingText>();
        static string banner;
        static Color bannerColor;
        static float bannerTime, bannerDuration;

        static readonly Color Gold = new Color(1f, 0.82f, 0.45f);
        static readonly Color Panel = new Color(0.03f, 0.03f, 0.07f, 0.75f);

        Texture2D white;
        GUIStyle style;
        float s;

        public static void Popup(Vector3 worldPos, string text, Color color, float size)
        {
            if (texts.Count > 120) texts.RemoveAt(0);
            texts.Add(new FloatingText { position = worldPos, text = text, color = color, size = size });
        }

        public static void ShowBanner(string text, float duration, Color color)
        {
            banner = text;
            bannerColor = color;
            bannerDuration = duration;
            bannerTime = 0f;
        }

        void Awake()
        {
            texts.Clear();
            banner = null;
            white = Texture2D.whiteTexture;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bannerTime += dt;
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                var t = texts[i];
                t.age += dt;
                t.position += Vector3.up * dt * 1.5f;
                if (t.age > 0.9f) texts.RemoveAt(i);
                else texts[i] = t;
            }
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (!gm) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = false, fontStyle = FontStyle.Bold };
            }
            s = Screen.height / 1080f;

            DrawFloatingTexts();

            if (gm.State == GameState.Title)
            {
                DrawTitle(gm);
                return;
            }

            DrawEliteBars();
            DrawHud(gm);
            DrawBanner();

            switch (gm.State)
            {
                case GameState.LevelUp: DrawLevelUp(gm); break;
                case GameState.Paused: DrawPause(); break;
                case GameState.GameOver: DrawGameOver(gm); break;
            }
        }

        // ---------- HUD ----------

        void DrawHud(GameManager gm)
        {
            var player = PlayerController.Instance;
            var lantern = Lantern.Instance;
            float x = 28 * s, y = 26 * s, w = 380 * s, h = 26 * s;

            Rect(new Rect(x - 12 * s, y - 12 * s, w + 24 * s, 168 * s), Panel);
            if (player)
            {
                Label(new Rect(x, y, w, h), "СМОТРИТЕЛЬ", 18, Color.white, TextAnchor.UpperLeft);
                Bar(new Rect(x, y + 24 * s, w, h), player.hp / gm.stats.maxHP, new Color(0.85f, 0.2f, 0.25f),
                    Mathf.CeilToInt(player.hp) + " / " + Mathf.RoundToInt(gm.stats.maxHP));
            }
            if (lantern)
            {
                Label(new Rect(x, y + 58 * s, w, h), "ФОНАРЬ", 18, Gold, TextAnchor.UpperLeft);
                var lanternColor = lantern.UnderAttack && Mathf.Repeat(Time.unscaledTime * 4f, 1f) > 0.5f ? new Color(1f, 0.35f, 0.2f) : new Color(1f, 0.62f, 0.2f);
                Bar(new Rect(x, y + 82 * s, w, h), lantern.hp / lantern.maxHP, lanternColor,
                    Mathf.CeilToInt(lantern.hp) + " / " + Mathf.RoundToInt(lantern.maxHP));

                string flareText = lantern.FlareReady ? "ВСПЫШКА ГОТОВА  [Q]" : "ВСПЫШКА";
                var flareColor = lantern.FlareReady ? Color.Lerp(Gold, Color.white, Mathf.PingPong(Time.unscaledTime * 2f, 1f)) : new Color(0.7f, 0.7f, 0.8f);
                Label(new Rect(x, y + 114 * s, w, h), flareText, 16, flareColor, TextAnchor.UpperLeft);
                Bar(new Rect(x, y + 136 * s, w, 10 * s), lantern.flareCharge, new Color(1f, 0.85f, 0.45f), null);
            }

            // wave info
            string waveText = gm.wave > 0 ? "ВОЛНА " + gm.wave : "ПРИГОТОВЬТЕСЬ";
            Label(new Rect(0, 20 * s, Screen.width, 50 * s), waveText, 40, Gold, TextAnchor.UpperCenter);
            string sub = gm.State == GameState.WaveBreak
                ? "Следующая волна через " + Mathf.CeilToInt(Mathf.Max(0f, gm.breakTimer))
                : "Осталось нежити: " + gm.EnemiesRemaining;
            Label(new Rect(0, 70 * s, Screen.width, 30 * s), sub, 20, new Color(0.85f, 0.85f, 0.95f), TextAnchor.UpperCenter);

            if (lantern && lantern.UnderAttack && gm.IsPlaying)
            {
                float a = 0.6f + Mathf.Sin(Time.unscaledTime * 10f) * 0.4f;
                Label(new Rect(0, 104 * s, Screen.width, 30 * s), "ФОНАРЬ АТАКУЮТ!", 22, new Color(1f, 0.35f, 0.25f, a), TextAnchor.UpperCenter);
            }

            // boss bar
            if (gm.boss && gm.boss.Alive)
            {
                float bw = 720 * s;
                var r = new Rect((Screen.width - bw) * 0.5f, 140 * s, bw, 22 * s);
                Label(new Rect(0, r.y - 30 * s, Screen.width, 30 * s), gm.boss.def.displayName.ToUpper(), 22, new Color(1f, 0.35f, 0.4f), TextAnchor.UpperCenter);
                Bar(r, gm.boss.hp / gm.boss.maxHp, new Color(0.75f, 0.1f, 0.2f), null);
            }

            // right side stats
            float rx = Screen.width - 330 * s;
            Rect(new Rect(rx - 12 * s, 14 * s, 330 * s, 108 * s), Panel);
            Label(new Rect(rx, 22 * s, 300 * s, 30 * s), "Убито: " + gm.kills, 20, Color.white, TextAnchor.UpperLeft);
            Label(new Rect(rx, 50 * s, 300 * s, 30 * s), "Лучшая волна: " + gm.bestWave, 20, Gold, TextAnchor.UpperLeft);
            if (player)
                Label(new Rect(rx, 78 * s, 300 * s, 30 * s), "Автострельба [F]: " + (player.AutoFire ? "<color=#8f8>ВКЛ</color>" : "ВЫКЛ"), 18,
                    new Color(0.8f, 0.8f, 0.9f), TextAnchor.UpperLeft);

            // xp bar
            float xpY = Screen.height - 34 * s;
            var xpRect = new Rect(120 * s, xpY, Screen.width - 240 * s, 16 * s);
            Bar(xpRect, gm.xpToNext > 0 ? (float)gm.xp / gm.xpToNext : 0f, new Color(0.35f, 0.95f, 0.75f), null);
            Label(new Rect(20 * s, xpY - 8 * s, 100 * s, 30 * s), "УР " + gm.level, 22, new Color(0.5f, 1f, 0.8f), TextAnchor.UpperLeft);

            // dash
            if (player)
            {
                var dr = new Rect(Screen.width - 130 * s, xpY - 8 * s, 120 * s, 30 * s);
                var dc = player.DashReady01 >= 1f ? new Color(0.6f, 0.85f, 1f) : new Color(0.5f, 0.5f, 0.6f);
                Label(dr, "РЫВОК", 20, dc, TextAnchor.UpperRight);
            }

            // low health warning overlay
            if (player && player.hp / gm.stats.maxHP < 0.3f && !player.Dead)
            {
                float a = 0.12f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f;
                Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.6f, 0f, 0f, a));
            }
        }

        void DrawEliteBars()
        {
            var cam = CameraRig.Instance ? CameraRig.Instance.Cam : null;
            if (!cam) return;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.def.elite || e.def.boss || !e.Alive) continue;
                var sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.def.height + 0.4f));
                if (sp.z < 0f) continue;
                float w = 90 * s, h = 9 * s;
                var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h, w, h);
                Bar(r, e.hp / e.maxHp, new Color(0.9f, 0.3f, 0.25f), null);
            }
        }

        void DrawFloatingTexts()
        {
            var cam = CameraRig.Instance ? CameraRig.Instance.Cam : null;
            if (!cam) return;
            foreach (var t in texts)
            {
                var sp = cam.WorldToScreenPoint(t.position);
                if (sp.z < 0f) continue;
                var c = t.color;
                c.a = 1f - Mathf.Clamp01((t.age - 0.5f) / 0.4f);
                float pop = 1f + Mathf.Max(0f, 0.25f - t.age) * 2f;
                int size = Mathf.RoundToInt(22 * t.size * pop);
                Label(new Rect(sp.x - 100 * s, Screen.height - sp.y - 20 * s, 200 * s, 40 * s), t.text, size, c, TextAnchor.MiddleCenter);
            }
        }

        void DrawBanner()
        {
            if (string.IsNullOrEmpty(banner) || bannerTime > bannerDuration) return;
            float fadeIn = Mathf.Clamp01(bannerTime / 0.2f);
            float fadeOut = Mathf.Clamp01((bannerDuration - bannerTime) / 0.5f);
            var c = bannerColor;
            c.a = Mathf.Min(fadeIn, fadeOut);
            float y = Screen.height * 0.26f;
            Rect(new Rect(0, y - 8 * s, Screen.width, 66 * s), new Color(0f, 0f, 0f, 0.45f * c.a));
            Label(new Rect(0, y, Screen.width, 50 * s), banner, 36, c, TextAnchor.UpperCenter);
        }

        // ---------- Screens ----------

        void DrawTitle(GameManager gm)
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0.02f, 0.55f));
            float cy = Screen.height * 0.18f;
            float glow = 0.85f + Mathf.Sin(Time.unscaledTime * 2f) * 0.15f;
            Label(new Rect(0, cy, Screen.width, 120 * s), "ПОСЛЕДНИЙ ФОНАРЬ", 96, Gold * glow, TextAnchor.UpperCenter);
            Label(new Rect(0, cy + 120 * s, Screen.width, 40 * s),
                "Мертвецы жаждут погасить последний свет на кладбище. Не дайте ему угаснуть.", 24, new Color(0.85f, 0.85f, 0.95f), TextAnchor.UpperCenter);

            float bw = 900 * s, bx = (Screen.width - bw) * 0.5f, by = cy + 200 * s;
            Rect(new Rect(bx, by, bw, 330 * s), Panel);
            string[] lines =
            {
                "<color=#ffd27a>WASD</color>  движение          <color=#ffd27a>Мышь</color>  прицел          <color=#ffd27a>ЛКМ</color>  стрельба",
                "<color=#ffd27a>Пробел / ПКМ</color>  рывок          <color=#ffd27a>Q</color>  вспышка фонаря          <color=#ffd27a>F</color>  автострельба",
                "<color=#ffd27a>Esc</color>  пауза          <color=#ffd27a>1 / 2 / 3</color>  выбор благословения",
                "",
                "Свет фонаря <color=#ffd27a>сужается</color>, когда фонарь получает урон.",
                "Нежить в свете <color=#ffd27a>уязвима</color> и получает на 25% больше урона.",
                "<color=#9cc8ff>Призраков</color> можно ранить только в свете.",
                "Убийства заряжают <color=#ffd27a>Вспышку</color>, которая отбрасывает всех врагов в свете.",
            };
            for (int i = 0; i < lines.Length; i++)
                Label(new Rect(bx, by + 22 * s + i * 36 * s, bw, 36 * s), lines[i], 21, Color.white, TextAnchor.UpperCenter);

            float a = 0.6f + Mathf.Sin(Time.unscaledTime * 4f) * 0.4f;
            Label(new Rect(0, by + 360 * s, Screen.width, 40 * s), "Щёлкните или нажмите ПРОБЕЛ, чтобы начать", 30, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter);
            if (gm.bestWave > 0)
                Label(new Rect(0, by + 410 * s, Screen.width, 30 * s), "Рекорд: волна " + gm.bestWave, 20, Gold, TextAnchor.UpperCenter);
            Label(new Rect(0, Screen.height - 40 * s, Screen.width - 20 * s, 30 * s), "3D-модели, частицы и звуки: Kenney.nl (CC0)", 16,
                new Color(1f, 1f, 1f, 0.5f), TextAnchor.UpperRight);
            Label(new Rect(20 * s, Screen.height - 40 * s, 300 * s, 30 * s), "Esc - выход", 16,
                new Color(1f, 1f, 1f, 0.5f), TextAnchor.UpperLeft);
        }

        void DrawLevelUp(GameManager gm)
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0.03f, 0.65f));
            Label(new Rect(0, Screen.height * 0.16f, Screen.width, 70 * s), "УРОВЕНЬ " + gm.level, 60, new Color(0.5f, 1f, 0.8f), TextAnchor.UpperCenter);
            Label(new Rect(0, Screen.height * 0.16f + 74 * s, Screen.width, 40 * s), "Выберите благословение", 26, Color.white, TextAnchor.UpperCenter);

            int n = gm.offer.Length;
            float cw = 360 * s, ch = 250 * s, gap = 30 * s;
            float total = n * cw + (n - 1) * gap;
            float x0 = (Screen.width - total) * 0.5f, y0 = Screen.height * 0.38f;
            var mouse = Event.current.mousePosition;
            for (int i = 0; i < n; i++)
            {
                var u = gm.offer[i];
                var r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                bool hover = r.Contains(mouse);
                Rect(r, hover ? new Color(0.12f, 0.12f, 0.2f, 0.95f) : new Color(0.06f, 0.06f, 0.11f, 0.92f));
                Rect(new Rect(r.x, r.y, r.width, 6 * s), u.color);
                if (hover) Outline(r, u.color);
                Label(new Rect(r.x + 16 * s, r.y + 16 * s, 60 * s, 30 * s), "[" + (i + 1) + "]", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
                Label(new Rect(r.x, r.y + 50 * s, r.width, 40 * s), u.title, 27, u.color, TextAnchor.UpperCenter);
                WrappedLabel(new Rect(r.x + 24 * s, r.y + 104 * s, r.width - 48 * s, 90 * s), u.description, 21, Color.white);
                Label(new Rect(r.x, r.y + ch - 42 * s, r.width, 30 * s), "Ранг " + u.stacks + " / " + u.maxStacks, 18, new Color(0.7f, 0.7f, 0.8f), TextAnchor.UpperCenter);

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
                {
                    Event.current.Use();
                    gm.ChooseUpgrade(i);
                    return;
                }
            }
        }

        void DrawPause()
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0.03f, 0.6f));
            Label(new Rect(0, Screen.height * 0.38f, Screen.width, 80 * s), "ПАУЗА", 70, Gold, TextAnchor.UpperCenter);
            Label(new Rect(0, Screen.height * 0.38f + 90 * s, Screen.width, 40 * s), "Esc - продолжить      R - начать заново      Q - выйти", 26, Color.white, TextAnchor.UpperCenter);
        }

        void DrawGameOver(GameManager gm)
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0f, 0f, 0.6f));
            float y = Screen.height * 0.3f;
            Label(new Rect(0, y, Screen.width, 90 * s), gm.gameOverTitle, 76, new Color(1f, 0.35f, 0.3f), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 100 * s, Screen.width, 40 * s), gm.gameOverReason, 24, new Color(0.9f, 0.85f, 0.85f), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 160 * s, Screen.width, 40 * s),
                "Волна " + gm.wave + "     Убито " + gm.kills + "     Уровень " + gm.level, 28, Color.white, TextAnchor.UpperCenter);
            Label(new Rect(0, y + 204 * s, Screen.width, 40 * s), "Рекорд: волна " + gm.bestWave, 24, Gold, TextAnchor.UpperCenter);
            float a = 0.6f + Mathf.Sin(Time.unscaledTime * 4f) * 0.4f;
            Label(new Rect(0, y + 270 * s, Screen.width, 40 * s), "Нажмите R, чтобы снова зажечь фонарь", 30, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 320 * s, Screen.width, 30 * s), "Q - выйти из игры", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperCenter);
        }

        // ---------- helpers ----------

        void Rect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        void Outline(Rect r, Color c)
        {
            float t = 2f * s;
            Rect(new Rect(r.x, r.y, r.width, t), c);
            Rect(new Rect(r.x, r.yMax - t, r.width, t), c);
            Rect(new Rect(r.x, r.y, t, r.height), c);
            Rect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        void Bar(Rect r, float t, Color fill, string text)
        {
            Rect(r, new Color(0f, 0f, 0f, 0.6f));
            var inner = new Rect(r.x + 2 * s, r.y + 2 * s, (r.width - 4 * s) * Mathf.Clamp01(t), r.height - 4 * s);
            Rect(inner, fill);
            Rect(new Rect(inner.x, inner.y, inner.width, inner.height * 0.4f), new Color(1f, 1f, 1f, 0.15f));
            if (!string.IsNullOrEmpty(text)) Label(r, text, 16, Color.white, TextAnchor.MiddleCenter);
        }

        void Label(Rect r, string text, int size, Color color, TextAnchor anchor)
        {
            style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
            style.alignment = anchor;
            style.wordWrap = false;
            var shadow = new Color(0f, 0f, 0f, color.a * 0.85f);
            style.normal.textColor = shadow;
            GUI.Label(new Rect(r.x + 2 * s, r.y + 2 * s, r.width, r.height), StripColorTags(text), style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }

        void WrappedLabel(Rect r, string text, int size, Color color)
        {
            style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
            style.alignment = TextAnchor.UpperCenter;
            style.wordWrap = true;
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.wordWrap = false;
        }

        static string StripColorTags(string text)
        {
            if (text.IndexOf('<') < 0) return text;
            var sb = new System.Text.StringBuilder(text.Length);
            bool inTag = false;
            foreach (char ch in text)
            {
                if (ch == '<') inTag = true;
                else if (ch == '>') inTag = false;
                else if (!inTag) sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
