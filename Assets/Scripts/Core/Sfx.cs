using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace LastLantern
{
    public static class Sfx
    {
        const int Voices = 24;
        const float HearRange = 32f;

        static readonly Dictionary<string, AudioClip[]> groups = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        static AudioSource[] sources;
        static int next;

        static void Init()
        {
            if (sources != null && sources[0]) return;

            groups.Clear();
            var byName = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio"))
            {
                string key = Regex.Replace(clip.name, @"_?\d+$", "");
                if (!byName.TryGetValue(key, out var list)) byName[key] = list = new List<AudioClip>();
                list.Add(clip);
            }
            foreach (var kv in byName) groups[kv.Key] = kv.Value.ToArray();

            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                sources[i] = s;
            }
        }

        public static void Play(string group, float volume = 1f, float pitch = 1f, float minInterval = 0.03f)
        {
            Init();
            if (!groups.TryGetValue(group, out var clips) || clips.Length == 0) return;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(group, out float last) && now - last < minInterval) return;
            lastPlayed[group] = now;

            var src = sources[next];
            next = (next + 1) % Voices;
            src.pitch = pitch * Random.Range(0.92f, 1.08f);
            src.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
        }

        public static void PlayAt(string group, Vector3 pos, float volume = 1f, float pitch = 1f, float minInterval = 0.03f)
        {
            var player = PlayerController.Instance;
            var ear = player ? player.transform.position : Vector3.zero;
            float falloff = 1f - Mathf.Clamp01(Vector3.Distance(ear, pos) / HearRange);
            if (falloff <= 0.05f) return;
            Play(group, volume * (0.35f + 0.65f * falloff), pitch, minInterval);
        }
    }
}
