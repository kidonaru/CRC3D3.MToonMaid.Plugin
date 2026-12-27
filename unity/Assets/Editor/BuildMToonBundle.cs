using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>MToon のシェーダーだけを Windows 用バンドルへ書き出す。</summary>
public static class BuildMToonBundle
{
    [MenuItem("CRC3D3/Build MToon Bundle")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Settings");
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/MToonRenderer.asset");
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, "Assets/Settings/MToonRenderer.asset");
        }
        renderer.renderingMode = RenderingMode.Forward;
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/MToonPipeline.asset");
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, "Assets/Settings/MToonPipeline.asset");
        }
        var settings = new SerializedObject(pipeline);
        settings.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
        settings.FindProperty("m_MainLightShadowsSupported").boolValue = true;
        settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
        settings.FindProperty("m_SoftShadowsSupported").boolValue = true;
        settings.FindProperty("m_ShadowCascadeCount").intValue = 4;
        settings.FindProperty("m_SupportsLightLayers").boolValue = true;
        settings.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = pipeline;
        for (int index = 0; index < QualitySettings.names.Length; index++)
        {
            QualitySettings.SetQualityLevel(index, false);
            QualitySettings.renderPipeline = pipeline;
        }
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(pipeline);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("AssetBundles");
        var build = new AssetBundleBuild
        {
            assetBundleName = "mtoon_bundle",
            assetNames = new[]
            {
                "Assets/Shaders/MToon10/crc_mtoon.shader",
                "Assets/Shaders/MToonMaid/HairShadowCaster.shader",
                "Assets/Shaders/MToonMaid/HairFill.shader",
                "Assets/Shaders/MToonMaid/MToonMaidEye.shader",
                "Assets/Shaders/MToonMaid/MToonMaidEyeHi.shader",
                "Assets/Shaders/MToonMaid/MToonMaidHidden.shader",
            }
        };
        // 増分ビルドは採らない。古いシェーダーがキャッシュから混ざる。
        var manifest = BuildPipeline.BuildAssetBundles("AssetBundles", new[] { build },
            BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneWindows64);
        if (manifest == null)
            throw new System.InvalidOperationException("MToon バンドルのビルドに失敗しました。");
        Debug.Log("MToon バンドルをビルドしました。");
    }
}
