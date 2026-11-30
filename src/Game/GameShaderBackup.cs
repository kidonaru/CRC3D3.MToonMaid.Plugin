using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    internal static class GameShaderBackup
    {
        public static void Replace(TBodySkin skin, int materialIndex, Shader from, Shader to)
        {
            var manager = skin?.MaterialMgr;
            if (manager == null)
            {
                return;
            }
            var field = manager.GetType().GetField("m_backupShaders", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var backups = field?.GetValue(manager) as Dictionary<int, Shader>;
            if (backups != null && backups.TryGetValue(materialIndex, out var current) && current == from)
            {
                backups[materialIndex] = to;
            }
        }
    }
}
