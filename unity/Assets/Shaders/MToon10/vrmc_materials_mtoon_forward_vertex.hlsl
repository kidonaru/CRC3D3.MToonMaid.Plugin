#ifndef VRMC_MATERIALS_MTOON_FORWARD_VERTEX_INCLUDED
#define VRMC_MATERIALS_MTOON_FORWARD_VERTEX_INCLUDED

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_define.hlsl"
#include "./vrmc_materials_mtoon_utility.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./vrmc_materials_mtoon_attribute.hlsl"
#include "./vrmc_materials_mtoon_geometry_vertex.hlsl"
#include "./crc_game_outline.hlsl"

Varyings MToonVertex(const Attributes v) 
{
    Varyings output = (Varyings)0;

    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.uv = v.texcoord0;

    if (MToon_IsOutlinePass())
    {
        
        VertexPositionInfo position = MToon_GetOutlineVertex(v.vertex.xyz, v.normalOS, output.uv);
        #if defined(MTOON_PASS_OUTLINE)
        const half screenWeight = max(_CelTone * _HairFlatness, _OutlineAccent);
        UNITY_BRANCH
        if (CrcGame_UseGameOutlineWidth() && !MToon_IsOutlineModeDisabled())
        {
            position = MToon_GetVertex(v.vertex.xyz, v.texcoord0);
            position.positionCS = CrcGame_OutlinePositionCS(position.positionWS.xyz, v.normalOS, v.tangentOS, v.smoothNormalTS, v.texcoord0);
        }
        else if (screenWeight > 0 && MToon_IsOutlineModeWorldCoordinates())
        {
            const VertexPositionInfo surface = MToon_GetVertex(v.vertex.xyz, v.texcoord0);
            const float3 normalWS = MToon_TransformObjectToWorldNormal(v.normalOS);
            const float2 normalVS = mul((float3x3)GetWorldToViewMatrix(), normalWS).xy;
            const float2 direction = normalVS * rsqrt(max(dot(normalVS, normalVS), 0.12));
            const float ink = max(_HairFlatness * _CelTone, max(_CelFaceDetails, _CelCloth));
            const float pressure = lerp(dot(direction, float2(0.61, -0.79)), -direction.y, ink);
            output.outlineLight = saturate(-pressure);
            const float taper = 0.85 * smoothstep(-0.14, 0.90, pressure) - 0.57;
            const float weight = 1 + _OutlineAccent * lerp(0.45 * pressure, taper, ink);
            float hairScale = lerp(1, _CelHairLineScale, _HairFlatness * _CelTone);
            if (_CelBackHair * _CelHairFade * _HairFlatness * _CelTone > 0)
            {
                // 外向きの輪郭を残し、重なった後ろ髪の内側だけ線を抜く。
                const float3 offset = surface.positionWS.xyz - _FaceHalfCenter.xyz;
                const float2 radial = mul((float3x3)GetWorldToViewMatrix(), offset).xy;
                const float outer = smoothstep(0.45, 0.95, dot(radial, direction) / max(_FaceHalfCenter.w, 0.001));
                hairScale *= 1 - _HairFlatness * _CelTone * (1 - outer) * CrcCel_BackHairFade(surface.positionWS.xyz);
            }
            const float width = MToon_GetOutlineVertex_OutlineWidth(output.uv)
                * MToon_GetOutlineVertex_CappedDepth(surface.positionCS.w) * weight * hairScale;
            const float2 shift = mul((float3x3)GetViewToHClipMatrix(), float3(direction, 0)).xy * width;
            // 首に隠れるあごの裏面を手前に寄せる。顔の前方にある唇は除く。
            const float3 toCenter = _FaceHalfCenter.xyz - surface.positionWS.xyz;
            const float underChin = dot(toCenter, _FaceHalfUp.xyz + _FaceHalfForward.xyz);
            const float chin = smoothstep(0.03, 0.07, underChin) * saturate(-dot(normalWS, _FaceHalfUp.xyz));
            const float bias = _FaceHalfShadow > 0.5 ? clamp(width * 5, 0, 0.006) * chin * _OutlineAccent : 0;
            float4 stroke = surface.positionCS + mul(GetViewToHClipMatrix(), float4(0, 0, bias, 0));
            const float scale = 1 + (stroke.w - surface.positionCS.w) / max(surface.positionCS.w, 1e-5);
            stroke.xy = (surface.positionCS.xy + shift) * scale;
            position.positionCS = lerp(position.positionCS, stroke, screenWeight);
        }
        #endif
        output.pos = position.positionCS;
        output.positionWS = position.positionWS.xyz;

        output.normalWS = MToon_TransformObjectToWorldNormal(-v.normalOS);
    }
    else
    {
        const VertexPositionInfo position = MToon_GetVertex(v.vertex.xyz, v.texcoord0);
        output.pos = position.positionCS;
        output.positionWS = position.positionWS.xyz;

        output.normalWS = MToon_TransformObjectToWorldNormal(v.normalOS);
    }

    output.viewDirWS = MToon_GetWorldSpaceNormalizedViewDir(output.positionWS);
    output.nyurinUv = float4(v.texcoord1 * _NyurinTex_ST.xy + _NyurinTex_ST.zw, v.texcoord2);

#if defined(_NORMALMAP)
    const half tangentSign = v.tangentOS.w * unity_WorldTransformParams.w;
    output.tangentWS = half4(MToon_TransformObjectToWorldDir(v.tangentOS), tangentSign);
#endif

    MTOON_TRANSFER_FOG_AND_LIGHTING(output, output.pos, v.texcoord1.xy, v.vertex.xyz);

    return output;
}

#endif
