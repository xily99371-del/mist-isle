Shader "MistIsle/Tidal Ruins Masonry"
{
    Properties
    {
        _Stone("Handoff stone texture", 2D) = "white" {}
        _Shoreline("Tilemap shoreline", 2D) = "black" {}
        _MapExtent("Width and height of shoreline mask", Vector) = (112,80,0,0)
        _ClifftopGrass("M04 vegetation outside paved routes", Float) = 0
        _Meadow("Tidewind grass, soil and freshwater", Float) = 0
        _MeadowArt("Tidewind hand-painted ground", 2D) = "white" {}
        _TrailArt("Painted packed earth", 2D) = "white" {}
        _BankFaceArt("Exposed slate along the ruined banks", 2D) = "white" {}
        _TidewindFordMask("Tidewind wadeable cells in shoreline alpha", Float) = 0
        _LowGrassArt("Painted low grass", 2D) = "white" {}
        _CompassStone("Ruins hand-painted compass stone", 2D) = "white" {}
        _UseCompassStone("Use worn compass stone inlay", Float) = 0
        _CrystalGravel("Shattered slate along the crystal shore", 2D) = "white" {}
        _UseCrystalGravel("Use layered crystal shore", Float) = 0
        _TideStepA("Latest footfall in the shallows", Vector) = (0,0,0,0)
        _TideStepB("Previous footfall in the shallows", Vector) = (0,0,0,0)
        _Mode("Ground, faces, paving, mosaics, falls, canal, cliffs, seals", Float) = 0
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
            #include "LowGrassGround.hlsl"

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
            TEXTURE2D(_MeadowArt); SAMPLER(sampler_MeadowArt);
            TEXTURE2D(_TrailArt); SAMPLER(sampler_TrailArt);
            TEXTURE2D(_BankFaceArt); SAMPLER(sampler_BankFaceArt);
            TEXTURE2D(_CompassStone); SAMPLER(sampler_CompassStone);
            TEXTURE2D(_CrystalGravel); SAMPLER(sampler_CrystalGravel);
            CBUFFER_START(UnityPerMaterial)
                float4 _MapExtent;
                half _Mode;
                half _ClifftopGrass;
                half _Meadow;
                half _TidewindFordMask;
                half _UseCompassStone;
                half _UseCrystalGravel;
                float4 _TideStepA, _TideStepB;
            CBUFFER_END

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

            half FootRipple(float2 p, float4 step)
            {
                float age = max(0, _Time.y - step.z);
                float range = length((p - step.xy) * float2(1, 1.48));
                float outer = .11 + age * 1.07;
                half crest = 1 - smoothstep(.019, .084, abs(range - outer));
                return crest * (1 - smoothstep(.1, .54, age)) * step.w;
            }

            half4 Frag(Varyings input):SV_Target
            {
                if (_Mode > 8.5 && _Mode < 9.5)
                {
                    half width = smoothstep(0, .28, input.uv.y) * smoothstep(0, .28, 1 - input.uv.y);
                    half haze = (1 - smoothstep(.28, 1, input.uv.x)) * (.53 + .47 * (1 - input.uv.x));
                    return half4(1, .84, .48, width * haze * .27);
                }
                if (_Mode > 16.5 && _Mode < 17.5)
                {
                    float2 uv = floor(input.uv * float2(230, 90)) / float2(230, 90);
                    float time = _Time.y;
                    float roll = Weather(float2(uv.x * 11 - time * .53, uv.y * 4 + time * .28));
                    float grain = Weather(float2(uv.x * 31 + time * .38, uv.y * 15 - time * .55));
                    float ridge = uv.y - (.42 + (roll - .5) * .29);
                    half crest = 1 - smoothstep(.029, .14, abs(ridge));
                    half wisps = (1 - smoothstep(.14, .41, abs(ridge))) * smoothstep(.24, .86, grain);
                    half edge = smoothstep(0, .15, uv.x) * smoothstep(0, .15, 1 - uv.x);
                    half3 tint = lerp(input.color.rgb, half3(.90, .85, 1), crest * .82);
                    return half4(tint, saturate(crest * .78 + wisps * .61) * edge * input.color.a);
                }
                if (_Mode > 15.5 && _Mode < 16.5)
                {
                    half4 water = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, input.uv);
                    float descent = input.uv.y * 5.0 + _Time.y * 1.01;
                    float flow = Weather(float2(input.uv.x * 12.6, descent));
                    half luminance = dot(water.rgb, half3(.22, .62, .16));
                    half glint = smoothstep(.31, .75, flow) * smoothstep(.31, .79, luminance);
                    half3 material = (water.rgb * (.77 + .40 * glint) + half3(.06, .075, .094) * glint) * input.color.rgb;
                    SurfaceData2D surfaceWater;
                    InputData2D lightWater;
                    InitializeSurfaceData(material, water.a * input.color.a, half4(1, 1, 1, 1), half3(0, 0, 1), surfaceWater);
                    InitializeInputData(input.uv, input.lightUV, lightWater);
                    return CombinedShapeLightShared(surfaceWater, lightWater);
                }
                if (_Mode > 14.5 && _Mode < 15.5)
                {
                    float2 uv = floor(input.uv * float2(130, 74)) / float2(130, 74);
                    float turbulence = Weather(float2(uv.x * 16 + _Time.y * 3, uv.y * 10));
                    float trailingEdge = .18 + (1 - uv.x) * .26 + (turbulence - .5) * .047;
                    float distanceToCrest = abs(abs(uv.y - .5) - trailingEdge);
                    half tuft = smoothstep(.24, .72, turbulence);
                    half crest = (1 - smoothstep(.007, .055, distanceToCrest)) * tuft;
                    half drift = (1 - smoothstep(.006, .047, abs(distanceToCrest - .062))) * tuft * .34;
                    half fade = smoothstep(.03, .43, uv.x) * (1 - smoothstep(.91, 1, uv.x));
                    return half4(input.color.rgb, saturate(crest + drift) * fade * input.color.a);
                }
                if (_Mode > 13.5 && _Mode < 14.5)
                {
                    half4 cutout = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, input.uv);
                    half gray = dot(cutout.rgb, half3(.213, .715, .072));
                    half3 material = lerp(cutout.rgb, gray.xxx, .15) * half3(.95, .95, .98);
                    SurfaceData2D surfaceArt;
                    InputData2D lightArt;
                    InitializeSurfaceData(material, cutout.a, half4(1, 1, 1, 1), half3(0, 0, 1), surfaceArt);
                    InitializeInputData(input.uv, input.lightUV, lightArt);
                    return CombinedShapeLightShared(surfaceArt, lightArt);
                }
                float2 p = floor(input.local * 24) / 24;
                half3 albedo = Flagstone(p) * input.color.rgb;
                half alpha = 1;
                if (_Mode > 20.5)
                {
                    half bank = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / _MapExtent.xy).b;
                    float veil = 1 - smoothstep(.12, .97, input.uv.y);
                    float flow = Weather(float2(p.x * 2.74, p.y * 1.22 + _Time.y * .74));
                    float drift = Weather(float2(p.x * 1.54 - _Time.y * .16, p.y * .91 + _Time.y * .61));
                    half lightFoam = smoothstep(.39, .79, flow * .78 + drift * .22);
                    albedo = lerp(half3(.12, .35, .48), input.color.rgb, lightFoam * .46);
                    alpha = veil * (.28 + lightFoam * .36) * smoothstep(.44, .86, bank) * input.color.a;
                }
                else if (_Mode > 19.5)
                {
                    float fracture = (Weather(p * 3.19) - .5) * .24;
                    alpha = (1 - smoothstep(.09, .96, input.uv.y + fracture)) * input.color.a * .80;
                }
                else if (_Mode > 18.5)
                {
                    float height = input.uv.y;
                    float2 strata = frac(p * float2(.178, .378) + float2(.16, .28));
                    float vertical = .20 + abs(strata.y * 2 - 1) * .35;
                    half4 face = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, float2(.17 + strata.x * .67, vertical));
                    half4 splice = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, float2(.17 + frac(strata.x + .5) * .67, vertical));
                    face = lerp(face, splice, 1 - smoothstep(.025, .14, min(strata.x, 1 - strata.x)));
                    float chips = (Weather(p * 3.23) - .5) * .27;
                    albedo = face.rgb * input.color.rgb * lerp(half3(.49, .60, .75), half3(.94, .98, 1), smoothstep(.06, .82, height));
                    alpha = face.a * smoothstep(.01, .23, height + chips) *
                        (1 - smoothstep(.83, 1.04, height + chips)) * input.color.a;
                }
                else if (_Mode > 17.5)
                {
                    float2 rim = min(input.uv, 1 - input.uv);
                    float edge = min(rim.x, rim.y);
                    float raggedJoint = (Weather(p * 2.3) - .5) * .10;
                    alpha = smoothstep(.007, .20, edge + raggedJoint) * input.color.a;
                }
                else if (_Mode > 12.5)
                {
                    float2 q = input.uv * 2 - 1;
                    albedo = input.color.rgb;
                    alpha = (1 - smoothstep(.29, 1, length(q))) * input.color.a;
                }
                else if (_Mode > 10.5)
                {
                    float2 q = input.uv * 2 - 1;
                    float arch = length(float2(q.x, max(q.y, 0)));
                    half edge = 1 - smoothstep(.89, 1, arch);
                    float side = abs(q.x);
                    half stem = 1 - smoothstep(.018, .046, side);
                    float branch = abs(side - (.28 + q.y * .22 + sin(q.y * 5) * .052));
                    half veins = (1 - smoothstep(.015, .057, branch)) * smoothstep(-.88, -.65, q.y) * (1-smoothstep(.37,.59,q.y));
                    float pulse = .61 + .19 * sin(q.y * 8 - _Time.y * 2.7);
                    albedo = lerp(half3(.042,.26,.11),half3(.75,1,.58),saturate((stem + veins) * .72 + pulse * .34));
                    alpha = edge * (.79 + pulse * .13) * input.color.a;
                }
                else if (_Mode > 9.5)
                {
                    float2 wood = p * float2(.32, 5.3);
                    wood.x += Weather(wood * float2(.5, .24)) * .17;
                    half fiber = Weather(wood * float2(1.3, 4.5));
                    half knots = sin(wood.x * 19 + Weather(wood) * 4);
                    albedo = input.color.rgb * (.82 + fiber * .13 + knots * .05 + input.uv.y * .12);
                    alpha = input.color.a;
                }
                else if (_Mode < .5)
                {
                    half4 surfaceMask = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / _MapExtent.xy);
                    half edge = surfaceMask.r;
                    float t = Weather(p * .28) * .66 + Weather(p * .83) * .34;
                    half moss = smoothstep(.54, .9, t + edge * .27);
                    albedo = lerp(albedo * half3(.94, .98, 1.04), half3(.41, .53, .31) * (.86 + t * .27), moss * .76);
                    half lilac = smoothstep(74, 93, p.x) * .27;
                    albedo = lerp(albedo, albedo * half3(1.02, .86, 1.16), lilac);
                    half grass = 1 - smoothstep(.13, .73, surfaceMask.g + (t - .48) * .32);
                    half3 heather = lerp(half3(.29,.43,.22),half3(.5,.61,.32),t);
                    heather *= .88 + .18 * Weather(p * 3.4);
                    if (_ClifftopGrass > .5 && HasLowGrassArtwork())
                        heather = SampleLowGrassGround(input.local, heather);
                    albedo = lerp(albedo, heather, _ClifftopGrass * grass * .95);
                    if (_Meadow > .5)
                    {
                        float raggedEdge = Weather(p * 1.94) * .65 + Weather(p * 3.87) * .35;
                        half trail = smoothstep(.24, .81, surfaceMask.g + (t - .5) * .40 + (raggedEdge - .5) * .18);
                        half3 meadow = lerp(half3(.20,.39,.24), half3(.56,.66,.32), saturate(t * 1.35 - .12));
                        if (HasLowGrassArtwork())
                            meadow = SampleLowGrassGround(input.local, meadow);
                        else
                        {
                            float2 grassUV = frac(p * .69 + float2(t, Weather(p * .14)) * .31);
                            half3 paintedGrass = SAMPLE_TEXTURE2D(_MeadowArt, sampler_MeadowArt, grassUV).rgb;
                            meadow = lerp(meadow, paintedGrass, .34);
                        }
                        float2 earthUv = frac(p * .091 + float2(Weather(p * .24), t) * .035);
                        half3 paintedEarth = SAMPLE_TEXTURE2D(_TrailArt, sampler_TrailArt, earthUv).rgb;
                        half grain = dot(paintedEarth, half3(.22,.70,.08));
                        half3 earth = lerp(half3(.62,.52,.37), half3(.84,.73,.55), t) * (.77 + grain * .37);
                        half bank = 1 - smoothstep(.12, .9, edge);
                        half3 shore = lerp(meadow, half3(.64,.59,.37), bank * surfaceMask.b * .8);
                        albedo = lerp(shore, earth, trail);
                    }
                }
                else if (_Mode < 1.5)
                {
                    half wet = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / _MapExtent.xy).b;
                    alpha = smoothstep(.27, .71, wet);
                    float face = pow(input.uv.y, .72);
                    float course = frac(p.x * .095);
                    float stoneHeight = lerp(.18, .79, input.uv.y);
                    half4 rock = SAMPLE_TEXTURE2D(_BankFaceArt, sampler_BankFaceArt, float2(lerp(.05,.95,course), stoneHeight));
                    albedo = lerp(albedo, rock.rgb, rock.a * .68) * lerp(half3(.35,.53,.63), half3(.91,.96,1.02), face);
                    half moss = smoothstep(.64, .86, input.uv.y) * Weather(p * 1.9) * .6;
                    albedo = lerp(albedo, half3(.38, .53, .29), moss);
                }
                else if (_Mode < 2.5 && _UseCrystalGravel > .5)
                {
                    float2 q = input.uv * 2 - 1;
                    half scatter = Weather(p * 1.28);
                    half exposure = Weather(p * .31 + 3.7) * .63 + scatter * .37;
                    float2 grain = frac(p * float2(1.16, 1.32) + exposure * .53);
                    half3 stone = SAMPLE_TEXTURE2D(_CrystalGravel, sampler_CrystalGravel, grain).rgb;
                    half3 seam = lerp(half3(.39, .42, .52), stone * half3(.91, .94, 1.11), .62);
                    half remnants = smoothstep(.45, .72, exposure + abs(q.x) * .16);
                    albedo = lerp(seam * input.color.rgb, albedo * half3(.89, .90, 1), remnants);
                    alpha = 1 - smoothstep(.72, .99, length(q) + (scatter - .5) * .23);
                }
                else if (_Mode > 2.5 && _Mode < 3.5)
                {
                    float2 q = input.uv * 2 - 1;
                    float radius = length(q), angle = atan2(q.y, q.x);
                    if (_UseCompassStone > .5)
                    {
                        float2 carvedUV = float2(.503, .533) + q * float2(.356, .304);
                        half3 painted = SAMPLE_TEXTURE2D(_CompassStone, sampler_CompassStone, carvedUV).rgb;
                        half wornLine = smoothstep(.13, .26, painted.r - painted.b)
                            * smoothstep(.53, .76, painted.r) * (.55 + .45 * Weather(p * 2.1));
                        half rim = smoothstep(.86, .9, radius) * (1 - smoothstep(.92, .955, radius));
                        albedo = lerp(albedo * .94, albedo * 1.03 + half3(.13, .105, .055), wornLine);
                        albedo *= 1 - rim * .12;
                    }
                    else
                    {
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
                else if ((_Mode > 4.5 && _Mode < 5.5) || _Mode > 7.5)
                {
                    half4 bank = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, p / _MapExtent.xy);
                    if (_Mode > 7.5) bank = half4(.98, 0, 1, 1);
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
                    teal = lerp(teal, lerp(half3(.11,.49,.54), half3(.24,.69,.68), broad), _Meadow);
                    albedo = lerp(deep, teal, saturate(shallows * 1.5 + .08));
                    albedo += half3(.16, .31, .31) * ripple * (.22 + shallows * .58);
                    half foam = smoothstep(.21, .46, bank.b) * (1 - smoothstep(.47, .69, bank.b));
                    albedo = lerp(albedo, half3(.51, .78, .77), foam * (.23 + ripple * .31));
                    if (_Meadow > .5)
                    {
                        half edge = smoothstep(.47, .61, bank.b) * (1 - smoothstep(.63, .87, bank.b));
                        float drift = Weather(float2(p.x * 3, p.y * 1.8 + time * .42));
                        half whitewater = edge * smoothstep(.41, .76, drift) * (.34 + ripple * .43);
                        albedo = lerp(albedo, half3(.77, .94, .86), whitewater);
                    }
                    alpha = smoothstep(.25, .72, bank.b);
                    half wade;
                    half wadeOpacity;
                    if (_TidewindFordMask > .5)
                    {
                        // Clip the riverbed to a walkable cell and let the shade fade before the boundary.
                        float2 cellUV = (floor(input.local) + .5) / _MapExtent.xy;
                        half cell = SAMPLE_TEXTURE2D(_Shoreline, sampler_Shoreline, cellUV).a;
                        half seam = (Weather(p * 2.7) - .5) * .19;
                        half enclosed = smoothstep(.60, .99, bank.a + seam);
                        half underwater = smoothstep(.47, .86, bank.b) * (1 - smoothstep(.29, .57, bank.r));
                        wade = cell * enclosed * underwater;
                        // Sample the original coastal stone tiles beneath the moving water.
                        float2 bedUV = frac(p * float2(.72, .81));
                        half3 bed = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, bedUV).rgb;
                        half3 gravel = lerp(half3(.31, .61, .60), bed * half3(.74, 1.04, 1.12), .57);
                        half stonePatches = smoothstep(.22, .72, Weather(p * float2(1.56, 1.21)));
                        albedo = lerp(albedo, gravel, wade * lerp(.30, .72, stonePatches) * lerp(1, .76, ripple));
                        wadeOpacity = .90;
                    }
                    else
                    {
                        wade = smoothstep(.18, .8, bank.g);
                        albedo = lerp(albedo, lerp(half3(.17, .50, .49), half3(.27, .61, .53), broad), wade);
                        wadeOpacity = .59;
                    }
                    albedo += wade * saturate(FootRipple(p, _TideStepA) + FootRipple(p, _TideStepB)) * half3(.49, .69, .70);
                    alpha *= lerp(1, wadeOpacity, wade);
                }
                else if (_Mode > 5.5 && _Mode < 6.5)
                {
                    float phase = frac(p.x*.143+p.y*.027);
                    float y = lerp(.15,.91,input.uv.y);
                    half4 face = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,float2(lerp(.05,.95,phase),y));
                    half4 join = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,float2(frac(phase+.5),y));
                    face=lerp(face,join,1-smoothstep(.04,.17,min(phase,1-phase)));
                    albedo = lerp(half3(.29,.35,.42),face.rgb,face.a) * input.color.rgb;
                    alpha = max(face.a, (1-smoothstep(.55,.91,input.uv.y))*.92);
                }
                else if (_Mode > 6.5)
                {
                    float pulse = .68 + .19 * sin(_Time.y * 4 + input.uv.y * 7);
                    float segment = smoothstep(.11,.46,sin(input.uv.x * 32 + input.uv.y * 6) * .4 + .5);
                    albedo = input.color.rgb * (pulse + segment * .32);
                    alpha = input.color.a * smoothstep(0,.12,input.uv.y) * smoothstep(0,.2,1-input.uv.y);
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
