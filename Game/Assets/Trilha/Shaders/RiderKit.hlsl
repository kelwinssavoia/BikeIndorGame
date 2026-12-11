#ifndef TRILHA_RIDER_KIT
#define TRILHA_RIDER_KIT
TEXTURE2D(_KitRegions); SAMPLER(sampler_KitRegions);
float4 _JerseyColor, _ShortsColor, _ShoeColor, _HelmetColor;

// Each channel is painted on the original UV atlas. Strength is zero for the factory finish.
float3 ApplyRiderKit(float3 original,float2 uv)
{
    float4 mask=SAMPLE_TEXTURE2D(_KitRegions,sampler_KitRegions,uv);
    float4 area=mask*float4(_JerseyColor.w,_ShortsColor.w,_ShoeColor.w,_HelmetColor.w);
    float total=saturate(dot(area,float4(1,1,1,1)));
    float3 dye=area.x*_JerseyColor.rgb+area.y*_ShortsColor.rgb+area.z*_ShoeColor.rgb+area.w*_HelmetColor.rgb;
    float luminance=dot(original,float3(.2126,.7152,.0722));
    // Retain wear and fabric folds across dark bibs and light helmets.
    float shade=.32+.88*sqrt(saturate(luminance));
    return original*(1-total)+dye*shade;
}
#endif
