using System;
using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    public static class EyeMaterialRules
    {
        public const string GameShaderName = MToonProps.GameShaderName;
        public const int LeftEyeIndex = 0;
        public const int RightEyeIndex = 1;
        public const int HighlightIndex = 2;
        public const int RightHighlightIndex = 7;

        public static bool IsEye(int materialIndex, string shaderName)
            => (materialIndex == LeftEyeIndex || materialIndex == RightEyeIndex)
                && shaderName == GameShaderName;

        public static bool IsHighlight(int materialIndex, string shaderName, bool hasRightHighlightSlot)
            => (materialIndex == HighlightIndex || (hasRightHighlightSlot && materialIndex == RightHighlightIndex))
                && shaderName == GameShaderName;

        public static bool IsScleraMaterialName(string materialName)
            => materialName != null && materialName.IndexOf("eyewhite", StringComparison.OrdinalIgnoreCase) >= 0;

        public static bool IsEyelash(string materialName, string shaderName)
            => shaderName == GameShaderName && materialName != null
                && materialName.IndexOf("_eyelashes", StringComparison.OrdinalIgnoreCase) >= 0;

        public static List<int> FindScleraIndices(IList<string> materialNames)
        {
            var indices = new List<int>();
            for (var i = RightEyeIndex + 1; i < materialNames.Count; i++)
            {
                if (IsScleraMaterialName(materialNames[i]))
                {
                    indices.Add(i);
                }
            }
            return indices;
        }

        public static string ResolveBackupShaderName(string current, string backupName, bool isOwn)
            => isOwn ? backupName : current;

        public static bool IsOwnShaderName(string shaderName)
            => shaderName == MToonProps.EyeShaderName
                || shaderName == MToonProps.EyeHiShaderName
                || shaderName == MToonProps.HiddenShaderName;
    }
}
