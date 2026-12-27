using System;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    public readonly struct MToonShaders
    {
        public readonly Shader mtoon;
        public readonly Shader hairShadowCaster;
        public readonly Shader hairFill;
        public readonly Shader eye;
        public readonly Shader hidden;
        public readonly Shader eyeHi;

        public MToonShaders(Shader mtoon, Shader hairShadowCaster, Shader hairFill, Shader eye, Shader hidden, Shader eyeHi)
        {
            this.mtoon = mtoon;
            this.hairShadowCaster = hairShadowCaster;
            this.hairFill = hairFill;
            this.eye = eye;
            this.hidden = hidden;
            this.eyeHi = eyeHi;
        }
    }

    public static class MToonShaderProvider
    {
        private const string ResourceName = "mtoon_bundle";

        public static MToonShaders Load(ManualLogSource log)
        {
            Shader hairShadowCaster = null;
            Shader hairFill = null;
            Shader eye = null;
            Shader hidden = null;
            Shader eyeHi = null;
            try
            {
                byte[] bytes;
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
                {
                    if (stream == null)
                    {
                        log.LogError("埋め込みリソース " + ResourceName + " が見つかりません");
                        return default;
                    }
                    using (var memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        bytes = memory.ToArray();
                    }
                }

                var bundle = AssetBundle.LoadFromMemory(bytes);
                if (bundle == null)
                {
                    log.LogError(ResourceName + " を AssetBundle として読めませんでした");
                    return default;
                }

                Shader found = null;
                try
                {
                    foreach (var shader in bundle.LoadAllAssets<Shader>())
                    {
                        if (shader.name == MToonProps.ShaderName)
                        {
                            found = shader;
                        }
                        else if (shader.name == MToonProps.HairShadowCasterShaderName)
                            hairShadowCaster = shader;
                        else if (shader.name == MToonProps.HairFillShaderName)
                            hairFill = shader;
                        else if (shader.name == MToonProps.EyeShaderName)
                            eye = shader;
                        else if (shader.name == MToonProps.HiddenShaderName)
                            hidden = shader;
                        else if (shader.name == MToonProps.EyeHiShaderName)
                            eyeHi = shader;
                    }
                }
                finally
                {
                    bundle.Unload(false);
                }

                if (eye == null || hidden == null || eyeHi == null
                    || !eye.isSupported || !hidden.isSupported || !eyeHi.isSupported)
                {
                    log.LogWarning("瞳のシェーダー 3 本が揃わないか現在のグラフィックス API で使えないため、瞳の光沢を無効にします");
                    eye = hidden = eyeHi = null;
                }

                if (hairShadowCaster == null)
                    log.LogWarning(ResourceName + " に前髪の影のシェーダーが含まれていません");
                else if (!hairShadowCaster.isSupported)
                {
                    log.LogWarning("前髪の影のシェーダーは現在のグラフィックス API で使えません");
                    hairShadowCaster = null;
                }

                if (hairFill == null || !hairFill.isSupported)
                {
                    log.LogWarning("髪の塗りの色を作るシェーダーが使えないため、毛束の縁の色むらが残ります");
                    hairFill = null;
                }

                if (found == null)
                {
                    log.LogError(ResourceName + " に " + MToonProps.ShaderName + " が含まれていません");
                    return default;
                }
                if (!found.isSupported)
                {
                    log.LogError(MToonProps.ShaderName + " は現在のグラフィックス API で使えません");
                    return default;
                }
                return new MToonShaders(found, hairShadowCaster, hairFill, eye, hidden, eyeHi);
            }
            catch (Exception exception)
            {
                log.LogError("MToon シェーダーを読み込めませんでした: " + exception);
                return default;
            }
        }
    }
}
