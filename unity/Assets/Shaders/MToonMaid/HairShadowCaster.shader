// 前髪の影マップへ前髪の深度を書く。値はプラグインが CommandBuffer のグローバルで渡す。
// Properties に名前を書くとマテリアルの値が優先されるので、Properties は持たない
Shader "Hidden/CRC3D3/MToonHairShadowCaster"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "HairShadowCaster"
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MToonHairShadowCasterTex);
            SAMPLER(sampler_MToonHairShadowCasterTex);
            float4 _MToonHairShadowCasterTex_ST;
            /// 負なら切り抜かない（Cutout でないマテリアル）
            float _MToonHairShadowCasterCutoff;
            /// 前髪のマテリアルの _Color のアルファ。テクスチャのアルファに掛けてから切り抜く
            float _MToonHairShadowCasterAlpha;
            /// ワールド → (u, v, 深度)。影のずらしを適用する前の投影行列
            float4x4 _MToonHairShadowCasterMatrix;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float depth : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                const float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv * _MToonHairShadowCasterTex_ST.xy + _MToonHairShadowCasterTex_ST.zw;
                output.depth = mul(_MToonHairShadowCasterMatrix, float4(positionWS, 1)).z;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                if (_MToonHairShadowCasterCutoff >= 0)
                {
                    clip(SAMPLE_TEXTURE2D(_MToonHairShadowCasterTex, sampler_MToonHairShadowCasterTex, input.uv).a * _MToonHairShadowCasterAlpha - _MToonHairShadowCasterCutoff);
                }
                return input.depth;
            }
            ENDHLSL
        }
    }
}
