Shader "MistIsle/Tidal Ruins Masonry"
{
    Properties
    {
        _Stone("Handoff stone texture", 2D) = "white" {}
        _Shoreline("Tilemap shoreline", 2D) = "black" {}
        _Mode("Ground, faces, paving, mosaics, falls, canal", Float) = 0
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            struct Attributes { float3 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings
            {
                float4 vertex:SV_POSITION;
                float2 uv:TEXCOORD0;
                float2 local:TEXCOORD1;
                half2 lightUV:TEXCOORD2;
                half4 color:COLOR;
            };
            TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
            TEXTURE2D(_Shoreline); SAMPLER(sampler_Shoreline);
            CBUFFER_START(UnityPerMaterial) half _Mode; CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.vertex = TransformObjectToHClip(input.vertex);
                output.uv = input.uv;
                output.local = input.vertex.xy;
                output.color = input.color;
                output.lightUV = half2(ComputeScreenPos(output.vertex / output.vertex.w).xy);
                return output;
            }

            float Grain(float2 p)
            {
                return frac(sin(dot(p, float2(112.39, 318.17))) * 43171.37);
            }

            float Weather(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Grain(cell), Grain(cell + float2(1, 0)), f.x),
                    lerp(Grain(cell + float2(0, 1)), Grain(cell + 1), f.x), f.y);
            }

            half3 Flagstone(float2 p)
            {
                float2 warped = p + float2(Weather(p * .9), Weather(p * .81 + 5)) * .14;
                float course = floor(warped.y * 1.14);
                float2 block = float2(warped.x * .65 + frac(course * .51), warped.y * 1.14);
                float2 grain = frac(p * .83 + float2(Grain(floor(block)), course * .17));
                half texel = dot(SAMPLE_TEXTURE2D(_Stone, sampler_Stone, grain).rgb, half3(.28, .56, .16));
                float2 edge = min(frac(block), 1 - frac(block));
                half joint = 1 - smoothstep(.012, .055, min(edge.x, edge.y));
                half varied = (Grain(floor(block)) - .5) * .14 + (texel - .5) * .19;
                return half3(.71, .72, .76) + varied - joint * .078;
            }

            half4 Frag(Varyings input):SV_Target
            {
                float2 p = floor(input.local * 24) / 24;
                half3 albedo = Flagstone(p) * input.color.rgb;
                half alpha = 1;
                if (_Mode < .5)
                {
                    half edge = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / float2(112, 80)).r;
                    float t = Weather(p * .28) * .66 + Weather(p * .83) * .34;
                    half moss = smoothstep(.54, .9, t + edge * .27);
                    albedo = lerp(albedo * half3(.94, .98, 1.04), half3(.41, .53, .31) * (.86 + t * .27), moss * .76);
                    half lilac = smoothstep(74, 93, p.x) * .27;
                    albedo = lerp(albedo, albedo * half3(1.02, .86, 1.16), lilac);
                }
                else if (_Mode < 1.5)
                {
                    half wet = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / float2(112, 80)).b;
                    alpha = smoothstep(.27, .71, wet);
                    float face = pow(input.uv.y, .72);
                    albedo = albedo * lerp(half3(.28, .42, .55), half3(.86, .9, .99), face);
                    half moss = smoothstep(.64, .86, input.uv.y) * Weather(p * 1.9) * .6;
                    albedo = lerp(albedo, half3(.38, .53, .29), moss);
                }
                else if (_Mode > 2.5 && _Mode < 3.5)
                {
                    float2 q = input.uv * 2 - 1;
                    float radius = length(q), angle = atan2(q.y, q.x);
                    half bands = (1 - smoothstep(.013, .026, abs(radius - .86)))
                        + (1 - smoothstep(.012, .025, abs(radius - .62)));
                    half bevel = smoothstep(.91, 1, radius);
                    half petal = 1 - smoothstep(.026, .045, abs(radius - (.24 + .16 * cos(4 * angle + radius * 6))));
                    half stoneWindow = smoothstep(.66, .82, radius) * (1 - smoothstep(.87, .95, radius));
                    half split = 1 - smoothstep(.025, .05, abs(frac(angle * 3.2) - .5));
                    half3 inlay = input.color.rgb * half3(.42, .61, .79);
                    albedo = lerp(albedo * .91, albedo * 1.12, stoneWindow);
                    albedo = lerp(albedo, inlay, saturate(bands * .7 + petal * .6 + split * stoneWindow * .47));
                    albedo *= 1 - bevel * .21;
                }
                else if (_Mode > 3.5 && _Mode < 4.5)
                {
                    float2 uv = floor(input.uv * float2(96, 82)) / float2(96, 82);
                    float rivulets = sin(uv.x * 141 + Weather(float2(uv.x * 19, .6)) * 9) * .5 + .5;
                    float down = frac(uv.y * 3.9 + _Time.y * 1.7 + Weather(float2(uv.x * 13, 2)) * .52);
                    float foam = smoothstep(.66, .96, down) * (.26 + .74 * rivulets);
                    float edge = smoothstep(0, .12, uv.x) * smoothstep(0, .12, 1 - uv.x) * smoothstep(0, .17, uv.y);
                    albedo = lerp(half3(.08, .42, .62), half3(.73, .95, 1), saturate(foam * .84 + rivulets * .18));
                    alpha = edge * (.67 + foam * .27) * input.color.a;
                }
                else if (_Mode > 4.5)
                {
                    half4 bank = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / float2(112, 80));
                    half shallows = 1 - bank.r;
                    float time = _Time.y;
                    float2 flow = float2(p.x, p.y + time * .29);
                    float folds = Weather(flow * float2(.85, 1.6)) * 3.2;
                    float crest = sin(flow.y * 4.4 + sin(flow.x * 2.25 + folds) * .92 + folds);
                    float diamonds = sin(flow.x * 3.1 + flow.y * 1.5 - time * .72 + folds);
                    float ripple = smoothstep(.76, .995, crest * .59 + diamonds * .41);
                    float broad = Weather(flow * .23);
                    half3 deep = lerp(half3(.033, .15, .25), half3(.039, .225, .34), broad);
                    half3 teal = lerp(half3(.052, .33, .43), half3(.12, .53, .56), broad);
                    albedo = lerp(deep, teal, saturate(shallows * 1.5 + .08));
                    albedo += half3(.16, .31, .31) * ripple * (.22 + shallows * .58);
                    half foam = smoothstep(.21, .46, bank.b) * (1 - smoothstep(.47, .69, bank.b));
                    albedo = lerp(albedo, half3(.51, .78, .77), foam * (.23 + ripple * .31));
                    alpha = smoothstep(.25, .72, bank.b);
                }

                SurfaceData2D surface;
                InputData2D light;
                InitializeSurfaceData(albedo, alpha, half4(1, 1, 1, 1), half3(0, 0, 1), surface);
                InitializeInputData(input.uv, input.lightUV, light);
                return CombinedShapeLightShared(surface, light);
            }
            ENDHLSL
        }
    }
}
