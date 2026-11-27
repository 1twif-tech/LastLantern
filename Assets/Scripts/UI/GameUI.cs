using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    // IMGUI for now, good enough until the game itself is done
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

            if (gm.State == GameState.GameOver) DrawGameOver(gm);
        }

        // ---------- HUD ----------

        void DrawHud(GameManager gm)
        {
            var player = PlayerController.Instance;
            var lantern = Lantern.Instance;
            float x = 28 * s, y = 26 * s, w = 380 * s, h = 26 * s;

            Rect(new Rect(x - 12 * s, y - 12 * s, w + 24 * s, 130 * s), Panel);
            if (player)
            {
                Label(new Rect(x, y, w, h), "СМОТРИТЕЛЬ", 18, Color.white, TextAnchor.UpperLeft);
                Bar(new Rect(x, y + 24 * s, w, h), player.hp / player.maxHP, new Color(0.85f, 0.2f, 0.25f),
                    Mathf.CeilToInt(player.hp) + " / " + Mathf.RoundToInt(player.maxHP));
            }
            if (lantern)
            {
                Label(new Rect(x, y + 58 * s, w, h), "ФОНАРЬ", 18, Gold, TextAnchor.UpperLeft);
                var lanternColor = lantern.UnderAttack && Mathf.Repeat(Time.unscaledTime * 4f, 1f) > 0.5f ? new Color(1f, 0.35f, 0.2f) : new Color(1f, 0.62f, 0.2f);
                Bar(new Rect(x, y + 82 * s, w, h), lantern.hp / lantern.maxHP, lanternColor,
                    Mathf.CeilToInt(lantern.hp) + " / " + Mathf.RoundToInt(lantern.maxHP));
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

            float rx = Screen.width - 330 * s;
            Rect(new Rect(rx - 12 * s, 14 * s, 330 * s, 80 * s), Panel);
            Label(new Rect(rx, 22 * s, 300 * s, 30 * s), "Убито: " + gm.kills, 20, Color.white, TextAnchor.UpperLeft);
            Label(new Rect(rx, 50 * s, 300 * s, 30 * s), "Лучшая волна: " + gm.bestWave, 20, Gold, TextAnchor.UpperLeft);

            if (player)
            {
                float xpY = Screen.height - 34 * s;
                var dr = new Rect(Screen.width - 130 * s, xpY - 8 * s, 120 * s, 30 * s);
                var dc = player.DashReady01 >= 1f ? new Color(0.6f, 0.85f, 1f) : new Color(0.5f, 0.5f, 0.6f);
                Label(dr, "РЫВОК", 20, dc, TextAnchor.UpperRight);
            }

            if (player && player.hp / player.maxHP < 0.3f && !player.Dead)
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
                if (!e || !e.def.elite || !e.Alive) continue;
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
            Rect(new Rect(bx, by, bw, 260 * s), Panel);
            string[] lines =
            {
                "<color=#ffd27a>WASD</color>  движение          <color=#ffd27a>Мышь</color>  прицел          <color=#ffd27a>ЛКМ</color>  стрельба",
                "<color=#ffd27a>Пробел / ПКМ</color>  рывок",
                "",
                "Свет фонаря <color=#ffd27a>сужается</color>, когда фонарь получает урон.",
                "Нежить в свете <color=#ffd27a>уязвима</color> и получает на 25% больше урона.",
                "<color=#9cc8ff>Призраков</color> можно ранить только в свете.",
            };
            for (int i = 0; i < lines.Length; i++)
                Label(new Rect(bx, by + 22 * s + i * 36 * s, bw, 36 * s), lines[i], 21, Color.white, TextAnchor.UpperCenter);

            float a = 0.6f + Mathf.Sin(Time.unscaledTime * 4f) * 0.4f;
            Label(new Rect(0, by + 290 * s, Screen.width, 40 * s), "Щёлкните или нажмите ПРОБЕЛ, чтобы начать", 30, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter);
            if (gm.bestWave > 0)
                Label(new Rect(0, by + 340 * s, Screen.width, 30 * s), "Рекорд: волна " + gm.bestWave, 20, Gold, TextAnchor.UpperCenter);
            Label(new Rect(0, Screen.height - 40 * s, Screen.width - 20 * s, 30 * s), "3D-модели и частицы: Kenney.nl (CC0)", 16,
                new Color(1f, 1f, 1f, 0.5f), TextAnchor.UpperRight);
        }

        void DrawGameOver(GameManager gm)
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0f, 0f, 0.6f));
            float y = Screen.height * 0.3f;
            Label(new Rect(0, y, Screen.width, 90 * s), gm.gameOverTitle, 76, new Color(1f, 0.35f, 0.3f), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 100 * s, Screen.width, 40 * s), gm.gameOverReason, 24, new Color(0.9f, 0.85f, 0.85f), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 160 * s, Screen.width, 40 * s), "Волна " + gm.wave + "     Убито " + gm.kills, 28, Color.white, TextAnchor.UpperCenter);
            Label(new Rect(0, y + 204 * s, Screen.width, 40 * s), "Рекорд: волна " + gm.bestWave, 24, Gold, TextAnchor.UpperCenter);
            float a = 0.6f + Mathf.Sin(Time.unscaledTime * 4f) * 0.4f;
            Label(new Rect(0, y + 270 * s, Screen.width, 40 * s), "Нажмите R, чтобы снова зажечь фонарь", 30, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter);
        }

        // ---------- helpers ----------

        void Rect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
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
            var shadow = new Color(0f, 0f, 0f, color.a * 0.85f);
            style.normal.textColor = shadow;
            GUI.Label(new Rect(r.x + 2 * s, r.y + 2 * s, r.width, r.height), StripColorTags(text), style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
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
