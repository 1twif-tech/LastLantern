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
            DrawHud(gm);
            DrawBanner();
            if (gm.gameOver) DrawGameOver(gm);
        }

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

            float rx = Screen.width - 330 * s;
            Rect(new Rect(rx - 12 * s, 14 * s, 330 * s, 50 * s), Panel);
            Label(new Rect(rx, 22 * s, 300 * s, 30 * s), "Убито: " + gm.kills, 20, Color.white, TextAnchor.UpperLeft);

            if (player)
            {
                float xpY = Screen.height - 34 * s;
                var dr = new Rect(Screen.width - 130 * s, xpY - 8 * s, 120 * s, 30 * s);
                var dc = player.DashReady01 >= 1f ? new Color(0.6f, 0.85f, 1f) : new Color(0.5f, 0.5f, 0.6f);
                Label(dr, "РЫВОК", 20, dc, TextAnchor.UpperRight);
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

        void DrawGameOver(GameManager gm)
        {
            Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0f, 0f, 0.6f));
            float y = Screen.height * 0.3f;
            Label(new Rect(0, y, Screen.width, 90 * s), gm.gameOverTitle, 76, new Color(1f, 0.35f, 0.3f), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 100 * s, Screen.width, 40 * s), gm.gameOverReason, 24, new Color(0.9f, 0.85f, 0.85f), TextAnchor.UpperCenter);
            Label(new Rect(0, y + 160 * s, Screen.width, 40 * s), "Убито " + gm.kills, 28, Color.white, TextAnchor.UpperCenter);
        }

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
            GUI.Label(new Rect(r.x + 2 * s, r.y + 2 * s, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }
    }
}
