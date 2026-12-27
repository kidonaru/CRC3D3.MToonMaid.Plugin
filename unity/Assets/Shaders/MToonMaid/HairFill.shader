Shader "Hidden/CRC3D3/MToonHairFill"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    Texture2D _MainTex;
    SamplerState sampler_linear_clamp;
    float4 _Texel;

    float Peak(float3 color)
    {
        return max(color.r, max(color.g, color.b));
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Name "Interior"

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            static const float EdgeFallbackWeight = 0.001;

            float4 frag(v2f_img i) : SV_Target
            {
                const float3 color = _MainTex.SampleLevel(sampler_linear_clamp, i.uv, 0).rgb;
                float3 low = color;
                float3 high = color;
                [unroll]
                for (int y = -1; y <= 1; ++y)
                {
                    [unroll]
                    for (int x = -1; x <= 1; ++x)
                    {
                        const float3 other = _MainTex.SampleLevel(sampler_linear_clamp, i.uv + float2(x, y) * _Texel.xy, 0).rgb;
                        low = min(low, other);
                        high = max(high, other);
                    }
                }
                const float interior = Peak(high - low) <= 0.02 * Peak(high) + 1.5 / 255 ? 1 : EdgeFallbackWeight;
                return float4(color, 1) * interior * (Peak(color) > 2.0 / 255);
            }
            ENDCG
        }

        Pass
        {
            Name "Fill"

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag(v2f_img i) : SV_Target
            {
                float4 sum = 0;
                [unroll]
                for (int level = 0; level <= 6; ++level)
                    sum += _MainTex.SampleLevel(sampler_linear_clamp, i.uv, level) * (1 - saturate(sum.a));
                return float4(sum.rgb / max(sum.a, 1e-6), 1);
            }
            ENDCG
        }
    }
}
