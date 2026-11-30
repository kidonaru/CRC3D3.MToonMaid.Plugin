using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>前髪の影に使う主光源。toLight は光へ向かう単位ベクトルで、無効なときは null。</summary>
    public struct HairShadowLight
    {
        public float[] toLight;
        public bool castsShadows;
        public float shadowStrength;
    }

    public static class HairShadowLightSource
    {
        private static readonly int IndoorDirectionId = Shader.PropertyToID("_IndoorLightDirection");
        private static readonly int CustomShadowActiveId = Shader.PropertyToID("_CustomShadowActive");
        private static readonly int CustomShadowParamsId = Shader.PropertyToID("_CustomLightShadowParams");
        private static readonly int IndoorIntensityId = Shader.PropertyToID("_IndoorLightingIntensity");
        private static readonly int OutdoorIntensityId = Shader.PropertyToID("_OutdoorLightingIntensity");

        /// <summary>顔のマテリアルとゲームのグローバル値から主光源を読む。</summary>
        public static HairShadowLight Read(Material faceMaterial)
        {
            var sun = RenderSettings.sun;
            var indoorDirection = Shader.GetGlobalVector(IndoorDirectionId);
            var indoor = faceMaterial.GetFloat(IndoorIntensityId);
            var outdoor = faceMaterial.GetFloat(OutdoorIntensityId);
            var sunDirection = sun != null ? -sun.transform.forward : Vector3.zero;
            var strength = ReadShadowStrength(faceMaterial);
            return new HairShadowLight
            {
                toLight = CrcMainLight.ToLight(sun != null ? new[] { sunDirection.x, sunDirection.y, sunDirection.z } : null,
                    new[] { indoorDirection.x, indoorDirection.y, indoorDirection.z }, indoorDirection.w, outdoor, indoor),
                castsShadows = strength > 0f,
                shadowStrength = strength,
            };
        }

        /// <summary>主光源の影の強さ（0〜1）だけを読む。光の向きは求めない。</summary>
        public static float ReadShadowStrength(Material faceMaterial)
        {
            var sun = RenderSettings.sun;
            return CrcMainLight.ShadowStrength(sun != null && sun.shadows != LightShadows.None,
                sun != null ? sun.shadowStrength : 0f, Shader.GetGlobalFloat(CustomShadowActiveId) > 0.5f,
                Shader.GetGlobalVector(CustomShadowParamsId).x, faceMaterial.GetFloat(IndoorIntensityId));
        }
    }
}
