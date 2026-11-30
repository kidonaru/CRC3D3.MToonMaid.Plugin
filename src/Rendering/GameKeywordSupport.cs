using System;
using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    public enum GameKeywordStatus { Implemented, Deferred, Unknown, Ignored }

    public static class GameKeywordSupport
    {
        public static IReadOnlyCollection<string> Implemented { get; } = Array.AsReadOnly(new[]
        {
            "_USE_HARAYURE", "USE_NYURIN", "_ALPHATEST_ON", "_USE_OUTLINE_COLOR_ONLY", "_USE_TOON_RAMP_TEX",
        });

        public static IReadOnlyCollection<string> Deferred { get; } = Array.AsReadOnly(new string[0]);

        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.Ordinal)
        {
            "_USE_LIGHT_MAP_TEX", "_RECEIVE_SHADOWS_OFF", "_USE_NORMAL_MAP", "_USE_EMISSION",
            "_USE_REFLECTION_MAP", "_USE_HAIR_HIGHLIGHT", "USE_CUTOFF", "_USE_DITHER_FADE",
            "USE_UV_ROT", "_USE_DAY_NIGHT_BLEND", "_BACKDROP_DEPTH_PIN",
            "_SURFACE_TYPE_TRANSPARENT", "_EMISSION", "_NORMALMAP",
        };

        public static GameKeywordStatus Classify(string keyword)
        {
            foreach (var implemented in Implemented)
                if (keyword == implemented) return GameKeywordStatus.Implemented;
            foreach (var deferred in Deferred)
                if (keyword == deferred) return GameKeywordStatus.Deferred;
            return keyword != null && Ignored.Contains(keyword) ? GameKeywordStatus.Ignored : GameKeywordStatus.Unknown;
        }

        public static string[] FindUnsupported(string[] keywords)
        {
            var result = new List<string>();
            if (keywords == null) return result.ToArray();
            foreach (var keyword in keywords)
            {
                if (string.IsNullOrEmpty(keyword) || Classify(keyword) != GameKeywordStatus.Unknown
                    || MToonRenderState.IsOwnKeyword(keyword) || IsUrpLightingKeyword(keyword))
                    continue;
                if (!result.Contains(keyword)) result.Add(keyword);
            }
            return result.ToArray();
        }

        private static bool IsUrpLightingKeyword(string keyword)
        {
            return keyword.StartsWith("_MAIN_LIGHT_SHADOWS", StringComparison.Ordinal)
                || keyword.StartsWith("_ADDITIONAL_LIGHT", StringComparison.Ordinal)
                || keyword.StartsWith("_SHADOWS_SOFT", StringComparison.Ordinal)
                || keyword == "_LIGHT_LAYERS"
                || keyword == "_FORWARD_PLUS"
                || keyword == "_CLUSTER_LIGHT_LOOP"
                || keyword == "_LIGHT_COOKIES"
                || keyword == "LIGHTMAP_ON"
                || keyword == "DYNAMICLIGHTMAP_ON"
                || keyword == "DIRLIGHTMAP_COMBINED"
                || keyword == "LIGHTMAP_SHADOW_MIXING"
                || keyword == "SHADOWS_SHADOWMASK"
                || keyword == "_SCREEN_SPACE_OCCLUSION"
                || keyword.StartsWith("FOG_", StringComparison.Ordinal);
        }
    }
}
