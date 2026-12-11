#ifndef TRILHA_RIDER_KIT
#define TRILHA_RIDER_KIT
TEXTURE2D(_KitRegions); SAMPLER(sampler_KitRegions);
TEXTURE2D(_Uniforms); SAMPLER(sampler_Uniforms);
#ifdef TRAIL_RIDER_MATERIAL
// Each rider in the peloton has a different uniform in the same SRP batch.
CBUFFER_START(UnityPerMaterial)
#endif
float4 _KitStyles;
float4 _JerseyColor, _ShortsColor, _ShoeColor, _HelmetColor;
#ifdef TRAIL_RIDER_MATERIAL
CBUFFER_END
#endif

// Each channel is painted on the original UV atlas. Strength is zero for the factory finish.
float3 ApplyRiderKit(float3 original,float2 uv,float2 panel)
{
    float4 mask=SAMPLE_TEXTURE2D(_KitRegions,sampler_KitRegions,uv);
    // Each garment keeps its own cut. UV1 stores a palette column and piece ID.
    // The selected row supplies the Blender panel colour and whether it takes dye.
    float4 piece = 1 - step(.5, abs(panel.y * 4 - float4(1,2,3,4)));
    float style = dot(_KitStyles, piece);
    if (style > .5)
    {
        float4 cloth = SAMPLE_TEXTURE2D_LOD(_Uniforms,sampler_Uniforms,float2(panel.x,(style-.5)/8),0);
        original = cloth.rgb;
        mask = piece * cloth.a;
    }
    float4 area=mask*float4(_JerseyColor.w,_ShortsColor.w,_ShoeColor.w,_HelmetColor.w);
    float total=saturate(dot(area,float4(1,1,1,1)));
    float3 dye=area.x*_JerseyColor.rgb+area.y*_ShortsColor.rgb+area.z*_ShoeColor.rgb+area.w*_HelmetColor.rgb;
    float luminance=dot(original,float3(.2126,.7152,.0722));
    // Retain wear and fabric folds across dark bibs and light helmets.
    float shade=.32+.88*sqrt(saturate(luminance));
    return original*(1-total)+dye*shade;
}
#endif
