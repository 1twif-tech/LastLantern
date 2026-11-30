using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLantern
{
    public static class PostFX
    {
        static Vignette vignette;
        static float hurt;
        const float BaseVignette = 0.38f;

        public static void Setup(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var go = new GameObject("PostFX");
            go.transform.SetParent(cam.transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.3f);
            bloom.threshold.Override(0.8f);
            bloom.scatter.Override(0.72f);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(BaseVignette);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.02f, 0f, 0.05f));

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.Neutral);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.35f);
            color.contrast.Override(12f);
            color.saturation.Override(8f);

            volume.sharedProfile = profile;
            go.AddComponent<PostFXDriver>();
        }

        public static void HurtPulse()
        {
            hurt = 1f;
        }

        internal static void Tick()
        {
            if (vignette == null) return;
            hurt = Mathf.Max(0f, hurt - Time.unscaledDeltaTime * 2.5f);
            vignette.intensity.value = BaseVignette + hurt * 0.2f;
            vignette.color.value = Color.Lerp(new Color(0.02f, 0f, 0.05f), new Color(0.6f, 0f, 0f), hurt);
        }
    }

    public class PostFXDriver : MonoBehaviour
    {
        void Update() => PostFX.Tick();
    }
}
