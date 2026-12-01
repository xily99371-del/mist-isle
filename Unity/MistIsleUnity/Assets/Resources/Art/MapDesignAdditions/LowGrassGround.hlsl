#ifndef MIST_ISLE_LOW_GRASS_GROUND_INCLUDED
#define MIST_ISLE_LOW_GRASS_GROUND_INCLUDED

TEXTURE2D(_LowGrassArt); SAMPLER(sampler_LowGrassArt);
float4 _LowGrassArt_TexelSize;

bool HasLowGrassArtwork()
{
    return _LowGrassArt_TexelSize.z > 2.0;
}

half3 SampleLowGrassGround(float2 localPosition, half3 palette)
{
    // Each 1024-pixel image spans 12.6 world units. Mirrored edges meet without
    // filtering and keep the artwork crisp independently of terrain mask noise.
    float2 uv = 1.0 - abs(frac(localPosition / 25.2) * 2.0 - 1.0);
    float2 edge = _LowGrassArt_TexelSize.xy * .5;
    uv = clamp(uv, edge, 1.0 - edge);
    half3 artwork = SAMPLE_TEXTURE2D(_LowGrassArt, sampler_LowGrassArt, uv).rgb;
    half luminance = dot(artwork, half3(.21, .72, .07));
    half contrast = clamp(1.0 + (luminance - .33) * 1.18, .73, 1.31);
    return saturate(palette * contrast + (artwork - luminance) * .18);
}

#endif
