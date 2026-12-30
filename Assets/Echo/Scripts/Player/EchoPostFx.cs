using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echo
{
    // Runtime-owned URP volume. Grades the Annex without scene or project-asset edits.
    public sealed class EchoPostFx : MonoBehaviour
    {
        private VolumeProfile profile;
        private Volume volume;
        private Bloom bloom;
        private FilmGrain grain;
        private UniversalAdditionalCameraData cameraData;

        public void Initialize(Camera view)
        {
            cameraData = view.gameObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Echo grade";

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(.74f);
            bloom.intensity.Override(1.08f);
            bloom.scatter.Override(.65f);
            bloom.tint.Override(new Color(1f, .95f, .84f));
            bloom.highQualityFiltering.Override(false);

            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(.13f);
            grade.contrast.Override(15f);
            grade.colorFilter.Override(new Color(1f, .99f, .945f));
            grade.saturation.Override(-3f);

            var balance = profile.Add<WhiteBalance>(true);
            balance.temperature.Override(-4f);
            balance.tint.Override(4f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.34f);
            vignette.smoothness.Override(.44f);
            vignette.rounded.Override(false);
            vignette.color.Override(new Color(.015f, .03f, .026f));

            grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(.24f);
            grain.response.Override(.72f);

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.weight = 1f;
            volume.sharedProfile = profile;
        }

        public void SetBudgetMode(bool limited)
        {
            bloom.active = !limited;
            grain.active = !limited;
        }

        public void SetEnabled(bool enabled)
        {
            if (volume != null) volume.enabled = enabled;
            if (cameraData != null) cameraData.renderPostProcessing = enabled;
        }

        private void OnDestroy()
        {
            if (volume != null) volume.sharedProfile = null;
            if (profile != null) Destroy(profile);
        }
    }
}
