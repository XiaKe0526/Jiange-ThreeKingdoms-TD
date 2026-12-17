using UnityEngine;

namespace JiangeTD
{
    public class GameBootstrapper : MonoBehaviour
    {
        private void Awake()
        {
            ApplyUltraHdRenderQuality();

            if (GetComponent<PlayerProgressionManager>() == null)
                gameObject.AddComponent<PlayerProgressionManager>();

            if (GetComponent<AudioManager>() == null)
                gameObject.AddComponent<AudioManager>();

            if (GetComponent<BattleVfxAndCameraController>() == null)
                gameObject.AddComponent<BattleVfxAndCameraController>();

            if (GetComponent<BattleManager>() == null)
                gameObject.AddComponent<BattleManager>();

            if (GetComponent<JiangeUIManager>() == null)
                gameObject.AddComponent<JiangeUIManager>();
        }

        public static void ApplyUltraHdRenderQuality()
        {
            QualitySettings.antiAliasing = 8; // 8x MSAA hardware anti-aliasing
            QualitySettings.globalTextureMipmapLimit = 0; // Full-resolution textures
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; // Sharp oblique ground textures
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 95f;
            QualitySettings.lodBias = 2.0f;
        }
    }
}
