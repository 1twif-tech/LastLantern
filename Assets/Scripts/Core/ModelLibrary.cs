using System.Collections.Generic;
using UnityEngine;

namespace LastLantern
{
    public enum Fit { Height, Width }

    public static class ModelLibrary
    {
        public const float CharacterYawOffset = 0f;

        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static Material sharedMaterial;

        public static Material SharedMaterial
        {
            get
            {
                if (!sharedMaterial)
                    sharedMaterial = CreateLit(Resources.Load<Texture2D>("Graveyard/Textures/colormap"), Color.white, 0.15f);
                return sharedMaterial;
            }
        }

        public static Material CreateLit(Texture texture, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var m = new Material(shader);
            if (texture)
            {
                m.SetTexture("_BaseMap", texture);
                m.SetTexture("_MainTex", texture);
            }
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            return m;
        }

        public static GameObject Load(string model)
        {
            if (cache.TryGetValue(model, out var go) && go) return go;
            go = Resources.Load<GameObject>("Graveyard/" + model);
            cache[model] = go;
            return go;
        }

        public static GameObject Spawn(string model, Vector3 position, float yaw, float size, Transform parent = null, Fit fit = Fit.Height)
        {
            return Spawn(model, position, yaw, size, out _, parent, fit);
        }

        public static GameObject Spawn(string model, Vector3 position, float yaw, float size, out Vector3 finalSize, Transform parent = null, Fit fit = Fit.Height)
        {
            var root = new GameObject(model);
            var prefab = Load(model);
            GameObject inst;
            if (prefab)
            {
                inst = Object.Instantiate(prefab, root.transform, false);
            }
            else
            {
                Debug.LogWarning("[Last Lantern] Missing model: " + model);
                inst = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(inst.GetComponent<Collider>());
                inst.transform.SetParent(root.transform, false);
            }
            inst.name = "Model";
            inst.transform.localPosition = Vector3.zero;

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = SharedMaterial;
                r.sharedMaterials = mats;
            }

            var b = CalcBounds(inst);
            float measured = fit == Fit.Height ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            float s = (size > 0f && measured > 0.0001f) ? size / measured : 1f;
            inst.transform.localScale *= s;
            inst.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s, -b.center.z * s);
            finalSize = b.size * s;

            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return root;
        }

        public static BoxCollider AddBoxCollider(GameObject root, Vector3 size, float shrink = 0.85f)
        {
            var bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(size.x * shrink, size.y, size.z * shrink);
            bc.center = new Vector3(0f, size.y * 0.5f, 0f);
            return bc;
        }

        static Bounds CalcBounds(GameObject go)
        {
            bool has = false;
            var b = new Bounds(Vector3.zero, Vector3.one);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }

    public class ModelTint
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        readonly Renderer[] renderers;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        Color baseColor = Color.white;
        Color emission = Color.black;
        bool visible = true;

        public ModelTint(GameObject go)
        {
            renderers = go.GetComponentsInChildren<Renderer>(true);
        }

        public void SetBaseColor(Color c) { baseColor = c; Apply(); }

        public void SetFlash(Color c, float amount)
        {
            var e = c * amount;
            if (e == emission) return;
            emission = e;
            Apply();
        }

        public void SetVisible(bool v)
        {
            if (v == visible) return;
            visible = v;
            foreach (var r in renderers) if (r) r.enabled = v;
        }

        void Apply()
        {
            block.SetColor(BaseColorId, baseColor);
            block.SetColor(EmissionId, emission);
            foreach (var r in renderers) if (r) r.SetPropertyBlock(block);
        }
    }

    public class CharacterAnimator
    {
        readonly Animation anim;
        readonly Dictionary<string, string> clips = new Dictionary<string, string>();
        string current;
        float lockedUntil;

        public bool HasAnimation => anim != null && clips.Count > 0;

        public CharacterAnimator(GameObject model)
        {
            anim = model.GetComponentInChildren<Animation>();
            if (!anim) return;
            anim.playAutomatically = false;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationState st in anim)
            {
                string key = st.name;
                int i = key.LastIndexOf('|');
                if (i >= 0) key = key.Substring(i + 1);
                key = key.ToLowerInvariant();
                clips[key] = st.name;
                bool loop = key == "idle" || key == "walk" || key == "sprint" || key.StartsWith("holding");
                st.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
        }

        public void Loop(string key, float speed = 1f)
        {
            if (!HasAnimation || Time.time < lockedUntil) return;
            if (!clips.TryGetValue(key, out var clip)) return;
            anim[clip].speed = speed;
            if (current == key) return;
            anim.CrossFade(clip, 0.15f);
            current = key;
        }

        public void OneShot(string key, float speed = 1f, bool lockForever = false)
        {
            if (!HasAnimation) return;
            if (!clips.TryGetValue(key, out var clip)) return;
            var st = anim[clip];
            st.speed = speed;
            anim.Rewind(clip);
            anim.CrossFade(clip, 0.08f);
            current = key;
            lockedUntil = lockForever ? float.MaxValue : Time.time + st.length / Mathf.Max(0.01f, speed) * 0.9f;
        }
    }
}
