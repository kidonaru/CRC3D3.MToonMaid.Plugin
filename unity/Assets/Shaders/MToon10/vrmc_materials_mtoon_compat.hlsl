#ifndef VRMC_MATERIALS_MTOON_COMPAT_INCLUDED
#define VRMC_MATERIALS_MTOON_COMPAT_INCLUDED



#if UNITY_VERSION < 201700
#define UNITY_LIGHTING_COORDS(idx1, idx2) LIGHTING_COORDS(idx1, idx2)
#define UNITY_TRANSFER_LIGHTING(a, coord) TRANSFER_VERTEX_TO_FRAGMENT(a)

inline half3 MToon_Compat_UnpackNormalWithScale(half4 packednormal, half bumpScale)
{
#if !defined(UNITY_NO_DXT5nm)
    packednormal.x *= packednormal.w;
#endif
    half3 normal;
    normal.xy = (packednormal.xy * 2 - 1) * bumpScale;
    normal.z = sqrt(1 - saturate(dot(normal.xy, normal.xy)));
    return normal;
}
#define UnpackNormalWithScale(packednormal, bumpScale) MToon_Compat_UnpackNormalWithScale(packednormal, bumpScale)

#ifndef UNITY_SAMPLE_TEX2D_LOD
#if defined(SHADER_API_D3D11) || defined(SHADER_API_XBOXONE) || defined(UNITY_COMPILER_HLSLCC) || defined(SHADER_API_PSSL)
#define UNITY_SAMPLE_TEX2D_LOD(tex, coord, lod) tex.SampleLevel(sampler##tex, coord, lod)
#else
#define UNITY_SAMPLE_TEX2D_LOD(tex, coord, lod) tex2Dlod(tex, float4(coord, 0, lod))
#endif
#endif
#endif

#endif

