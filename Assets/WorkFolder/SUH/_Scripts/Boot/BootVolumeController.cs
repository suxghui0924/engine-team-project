using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class BootVolumeController : MonoBehaviour
    {
        public static readonly Vector2Int[] Resolutions =
        {
            new(1280, 720),
            new(1600, 900),
            new(1920, 1080),
            new(2560, 1440)
        };

        public static readonly FullScreenMode[] ScreenModes =
        {
            FullScreenMode.FullScreenWindow,
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.Windowed
        };

        [SerializeField] private Volume volume;
        [SerializeField] private bool uiEffects;
        [SerializeField] private bool vignetteEffect;
        [SerializeField] private Texture2D standardLut;
        [SerializeField] private Texture2D deuteranopiaLut;
        [SerializeField] private Texture2D protanopiaLut;
        [SerializeField] private Texture2D tritanopiaLut;

        public void Apply(SettingsData settings)
        {
            VolumeProfile profile = volume.sharedProfile;

            if (profile.TryGet(out Bloom bloom))
                bloom.active = uiEffects && settings.bloomEnabled;

            if (profile.TryGet(out PaniniProjection panini))
                panini.active = uiEffects && settings.bulgeEnabled;

            if (profile.TryGet(out LensDistortion lens))
                lens.active = uiEffects && settings.bulgeEnabled;

            if (profile.TryGet(out Vignette vignette))
                vignette.active = vignetteEffect;

            if (profile.TryGet(out ColorLookup lookup))
            {
                lookup.texture.value = ResolveLut(settings.colorMode);
                lookup.ValidateLUT();
            }

            AudioListener.volume = Mathf.Clamp01(settings.masterVolume);
            FullScreenMode mode = ScreenModes[settings.screenMode];
            Vector2Int size = Resolutions[settings.resolutionIndex];
            if (Screen.fullScreenMode != mode || Screen.width != size.x || Screen.height != size.y)
                Screen.SetResolution(size.x, size.y, mode);
        }

        private Texture2D ResolveLut(ColorVisionMode mode) => mode switch
        {
            ColorVisionMode.Deuteranopia => deuteranopiaLut,
            ColorVisionMode.Protanopia => protanopiaLut,
            ColorVisionMode.Tritanopia => tritanopiaLut,
            _ => standardLut
        };
    }
}
