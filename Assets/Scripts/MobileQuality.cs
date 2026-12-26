using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FishingSim
{
    /// <summary>Lighter render settings for phones. Desktop builds are unaffected.</summary>
    static class MobileQuality
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            if (!Application.isMobilePlatform) return;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset rp)
            {
                rp.renderScale = .8f;
                rp.msaaSampleCount = 2;
                rp.shadowDistance = 24;
                rp.shadowCascadeCount = 1;
            }
        }
    }
}
