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
        UNITY_BRANCH
        if (CrcGame_UseGameOutlineWidth() && !MToon_IsOutlineModeDisabled())
        {
            position = MToon_GetVertex(v.vertex.xyz, v.texcoord0);
            position.positionCS = CrcGame_OutlinePositionCS(position.positionWS.xyz, v.normalOS, v.tangentOS, v.smoothNormalTS, v.texcoord0);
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
