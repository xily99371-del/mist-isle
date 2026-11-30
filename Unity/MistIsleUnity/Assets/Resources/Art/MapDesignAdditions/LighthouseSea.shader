Shader "MistIsle/Lighthouse Sea"
{
    Properties
    {
        _TerrainMask("Lighthouse water cells", 2D) = "black" {}
        _CliffFeet("Cliff feet by row", 2D) = "black" {}
        _FoamArt("Painted breaking surf", 2D) = "black" {}
        _BeachBreakers("Render breakers", Float) = 0
        _BreakerWaterExtent("Clip breakers to a mapped water surface", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            struct Output
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 tint : COLOR;
            };

            TEXTURE2D(_TerrainMask); SAMPLER(sampler_TerrainMask);
            TEXTURE2D(_CliffFeet); SAMPLER(sampler_CliffFeet);
            TEXTURE2D(_FoamArt); SAMPLER(sampler_FoamArt);
            CBUFFER_START(UnityPerMaterial)
                half _BeachBreakers;
                float4 _BreakerWaterExtent;
            CBUFFER_END

            Output Vert(Input input)
            {
                Output output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.local = input.positionOS.xy;
                output.tint = input.tint;
                return output;
            }

            float Grain(float2 p)
            {
                return frac(sin(dot(p, float2(117.2, 286.9))) * 43716.5);
            }

            float Eddy(float2 p)
            {
                float2 cell = floor(p);
                float2 f = smoothstep(0, 1, frac(p));
                return lerp(lerp(Grain(cell), Grain(cell + float2(1, 0)), f.x),
                    lerp(Grain(cell + float2(0, 1)), Grain(cell + 1), f.x), f.y);
            }

            half4 Breakers(Output input, float time)
            {
                float u = input.uv.x;
                float swell = sin(u * 5.4 + time * 1.36);
                float v = input.uv.y - swell * .112;
                float drift = time * .022 + sin(u * 2.9 + time * .36) * .047;
                half4 foam = SAMPLE_TEXTURE2D(_FoamArt, sampler_FoamArt, float2(frac(u + drift), saturate(v)));
                half join = smoothstep(0, .055, v) * smoothstep(0, .055, 1 - v);
                half height = .66 + swell * .19 + .17 * sin(u * 9.1 + time * 1.49);
                if (_BreakerWaterExtent.x > 0)
                {
                    half wet = SAMPLE_TEXTURE2D(_TerrainMask, sampler_TerrainMask, input.local / _BreakerWaterExtent.xy).b;
                    join *= smoothstep(.47, .75, wet);
                }
                return half4(foam.rgb * input.tint.rgb, foam.a * input.tint.a * join * saturate(height));
            }

            half4 Frag(Output input) : SV_Target
            {
                float time = _Time.y;
                if (_BeachBreakers > .5) return Breakers(input, time);

                float2 p = floor(input.local * 24) / 24;
                float2 mapUV = p / float2(80, 64);
                float onMap = step(0, mapUV.x) * step(mapUV.x, 1) * step(0, mapUV.y) * step(mapUV.y, 1);
                half wet = SAMPLE_TEXTURE2D(_TerrainMask, sampler_TerrainMask, mapUV).b;
                half alpha = lerp(1, smoothstep(.42, .67, wet), onMap);

                float4 feet = SAMPLE_TEXTURE2D(_CliffFeet, sampler_CliffFeet, float2(.5, input.uv.y));
                float2 fromRock = abs(p.x - (feet.rg * 104 - 12));
                half2 shelf = (1 - smoothstep(float2(.14, .14), float2(7.5, 7.5), fromRock)) * feet.ba;
                half nearRock = max(shelf.x, shelf.y);

                float slow = Eddy(p * float2(.11, .155) + float2(time * .032, -time * .023));
                float swell = Eddy(p * float2(.47, .81) + float2(time * .083, time * .09));
                float domain = (p.y + p.x * .24) * 3.48 + swell * 3.85 + time * .75;
                float gust = Eddy(p * float2(1.36, .98) - time * float2(.16, .10));
                half glint = smoothstep(.66, .91, sin(domain)) * smoothstep(.40, .83, swell * .72 + gust * .28);
                half sky = smoothstep(14, 83, p.y);
                half3 deep = lerp(half3(.038, .21, .34), half3(.09, .36, .52), slow * .69 + sky * .30);
                half3 turquoise = lerp(half3(.05, .42, .57), half3(.11, .65, .74), slow * .62 + .18);
                half3 sea = lerp(deep, turquoise, nearRock * (.63 + .31 * swell));
                sea += half3(.10, .27, .30) * glint * (.31 + nearRock * .59);
                return half4(sea, alpha);
            }
            ENDHLSL
        }
    }
}
