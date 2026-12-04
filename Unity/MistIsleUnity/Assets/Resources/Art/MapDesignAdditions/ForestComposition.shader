Shader "MistIsle/Forest Composition"
{
    Properties
    {
        _GrassTex("Approved forest grass",2D)="white" {}
        _LowGrassArt("Painted low grass",2D)="white" {}
        _PathTex("Approved earth path",2D)="white" {}
        _CliffTex("Approved mossy cliff",2D)="white" {}
        _RockTex("Approved natural slate",2D)="white" {}
        _StoneTex("Approved worn stone floor",2D)="white" {}
        _FallTex("Painted cascade",2D)="white" {}
        _WaterTex("Approved forest stream tile",2D)="white" {}
        _SurfaceData("Actual route and walkable floor",2D)="white" {}
        _MapSize("Map dimensions",Vector)=(96,72,0,0)
        _SurfaceMode("Ground,cliff,fall,pool,foam,stone,mist",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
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
            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half2 lightingUV:TEXCOORD1; float2 local:TEXCOORD2; half4 color:COLOR; };
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_PathTex); SAMPLER(sampler_PathTex);
            TEXTURE2D(_CliffTex); SAMPLER(sampler_CliffTex);
            TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
            TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);
            TEXTURE2D(_FallTex); SAMPLER(sampler_FallTex);
            TEXTURE2D(_WaterTex); SAMPLER(sampler_WaterTex);
            TEXTURE2D(_SurfaceData); SAMPLER(sampler_SurfaceData);
            CBUFFER_START(UnityPerMaterial) float4 _MapSize; half _SurfaceMode; CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.uv=input.uv; output.local=input.positionOS.xy; output.color=input.color;
                output.lightingUV=half2(ComputeScreenPos(output.positionCS/output.positionCS.w).xy);
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 p=floor(input.local*16)/16;
                half3 albedo=1; half alpha=1;
                if (_SurfaceMode<.5)
                {
                    half4 data=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy);
                    float macro=Noise(p*.23)*.65+Noise(p*.73)*.35;
                    float grain=Noise(p*3.8)-.5;
                    float2 warp=float2(sin(p.y*.33),cos(p.x*.29))*.13;
                    half3 grass=lerp(half3(.17,.34,.28),half3(.44,.55,.28),macro)*(.90+grain*.16);
                    half meadow=smoothstep(.16,.75,data.a+(macro-.5)*.20);
                    half3 litLeaves=lerp(half3(.30,.48,.29),half3(.57,.63,.31),macro)*(.95+grain*.11);
                    if (HasLowGrassArtwork())
                        grass=SampleLowGrassGround(input.local,lerp(grass,litLeaves,meadow*.83));
                    else
                    {
                        grass=lerp(grass,SAMPLE_TEXTURE2D(_GrassTex,sampler_GrassTex,frac(p*1.41+warp)).rgb,.21);
                        grass=lerp(grass,litLeaves,meadow*.83);
                    }
                    half3 earth=SAMPLE_TEXTURE2D(_PathTex,sampler_PathTex,frac(p*.107+warp*.24)).rgb;
                    earth=half3(.65,.55,.39)*(.70+dot(earth,half3(.23,.69,.08))*.39+macro*.17);
                    float court=1-smoothstep(4.5,6.4,length((p-float2(47,42))*float2(1,.89))+(macro-.5)*1.15);
                    float route=smoothstep(.27,.81,data.r+(macro-.5)*.15+grain*.17);
                    albedo=lerp(grass,earth,max(route,court*.86));
                    // Fine roots follow the worn clearing, with sparse detail rather than a repeated busy tile.
                    float roots=pow(saturate(sin(p.x*2.2+sin(p.y*.71)*1.6)),28)*court*.055;
                    albedo-=roots*half3(.7,.55,.34);
                    alpha=1;
                }
                else if (_SurfaceMode<1.5)
                {
                    // Keep the approved cliff's authored rock facets, plants and broken outline.
                    half4 source=SAMPLE_TEXTURE2D(_CliffTex,sampler_CliffTex,input.uv);
                    half luminance=dot(source.rgb,half3(.30,.50,.20));
                    half green=saturate((source.g-max(source.r,source.b))*7);
                    albedo=lerp(half3(.24,.30,.34),half3(.69,.70,.68),luminance);
                    albedo=lerp(albedo,source.rgb*half3(.82,.92,.84),green*.84);
                    albedo*=.94+Noise(floor(p*2))*.10;
                    half floorMask=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy).g;
                    alpha=source.a*(1-smoothstep(.3,.78,floorMask));
                }
                else if (_SurfaceMode<2.5)
                {
                    float2 uv=floor(input.uv*float2(58,144))/float2(58,144);
                    float edge=smoothstep(0,.09,uv.x)*(1-smoothstep(.91,1,uv.x));
                    float sheet=sin(uv.x*91+Noise(float2(uv.x*11,0))*8)*.5+.5;
                    float down=frac(uv.y*6.5+_Time.y*1.7+Noise(float2(uv.x*9,0)));
                    float streak=smoothstep(.65,.91,down)*(.28+sheet*.72);
                    albedo=lerp(half3(.10,.48,.62),half3(.79,.96,.96),streak*.86+sheet*.15);
                    alpha=edge*(.75+streak*.22)*smoothstep(0,.06,uv.y);
                    alpha*=smoothstep(.25,.75,SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy).b);
                }
                else if (_SurfaceMode<3.5)
                {
                    float2 q=input.uv*2-1; float radius=length(q);
                    float rings=sin(radius*28-_Time.y*4.8+sin(atan2(q.y,q.x)*5)*.35)*.5+.5;
                    albedo=lerp(half3(.11,.47,.55),half3(.61,.86,.84),rings*.28);
                    alpha=(1-smoothstep(.75,1,radius))*.9;
                    alpha*=smoothstep(.25,.75,SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy).b);
                }
                else if (_SurfaceMode<4.5)
                {
                    float radius=length(input.uv*2-1);
                    float ring=abs(radius-(.59+sin(_Time.y*2.2)*.06));
                    alpha=(1-smoothstep(.035,.15,ring))*(.36+.14*sin(_Time.y*3+input.uv.x*14));
                    albedo=half3(.77,.95,.92);
                    alpha*=smoothstep(.25,.75,SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy).b);
                }
                else if (_SurfaceMode<5.5)
                {
                    float2 warp=float2(Noise(p*.53),Noise(p*.57+17))*.32;
                    half3 source=SAMPLE_TEXTURE2D(_StoneTex,sampler_StoneTex,frac(p*.83+warp)).rgb;
                    albedo=lerp(half3(.54,.60,.53),source,.46)*(.94+Noise(p*4)*.07);
                    float2 q=(p-float2(24,58))*float2(1,1.36); float radius=length(q);
                    float seam=1-smoothstep(.015,.045,abs(frac(radius*.85)-.5));
                    // Restrained circular masonry at the lookout; the stairs are single worn slabs, not a checkerboard.
                    albedo-=seam*(1-smoothstep(3.25,3.7,radius))*.045;
                    float moss=smoothstep(2.8,3.7,radius)*(1-smoothstep(3.65,3.85,radius))*Noise(p*1.7);
                    albedo=lerp(albedo,half3(.36,.48,.31),moss*.3);
                }
                else if (_SurfaceMode<6.5)
                {
                    float radial=saturate(1-length(input.uv*2-1));
                    albedo=half3(.77,.92,.94); alpha=radial*radial;
                }
                else if (_SurfaceMode<7.5)
                {
                    half3 source=SAMPLE_TEXTURE2D(_RockTex,sampler_RockTex,float2(.2,.2)+input.uv*.55).rgb;
                    half luminance=dot(source,half3(.3,.5,.2));
                    albedo=half3(.32,.38,.39)*(.8+luminance*.35);
                }
                else if (_SurfaceMode<8.5)
                {
                    float2 drift = float2(p.x, p.y + _Time.y * .47);
                    half coverage = SAMPLE_TEXTURE2D(_SurfaceData, sampler_SurfaceData, (p + float2(Noise(p*1.73)-.5, Noise(p*1.33+15)-.5)*.27)/_MapSize.xy).b;
                    half shore = smoothstep(.21,.59,coverage) * (1-smoothstep(.61,.98,coverage));
                    float glints = sin(drift.y*5.1 + sin(drift.x*2.1 + Noise(drift*.95)*4)*1.13);
                    half ripple = smoothstep(.67,.995,glints) * (.27 + Noise(drift*1.8)*.73);
                    albedo = lerp(half3(.048,.20,.28), half3(.20,.55,.51), shore*.86);
                    albedo += half3(.26,.38,.32) * ripple * (.27 + shore*.66);
                    alpha = smoothstep(.18,.72,coverage);
                }
                else if (_SurfaceMode<9.5)
                {
                    float phase = frac(p.x*.152+p.y*.093);
                    float y = lerp(.16,.88,input.uv.y);
                    half4 face = SAMPLE_TEXTURE2D(_CliffTex,sampler_CliffTex,float2(lerp(.045,.955,phase),y));
                    half4 seam = SAMPLE_TEXTURE2D(_CliffTex,sampler_CliffTex,float2(frac(phase+.5),y));
                    face = lerp(face,seam,1-smoothstep(.03,.16,min(phase,1-phase)));
                    albedo = lerp(half3(.26,.33,.37),face.rgb,face.a)*half3(.79,.91,.88);
                    alpha = max(face.a, (1-smoothstep(.54,.90,input.uv.y))*.91);
                }
                else if (_SurfaceMode<11.5)
                {
                    float2 uv=input.uv;
                    half4 water=SAMPLE_TEXTURE2D(_FallTex,sampler_FallTex,uv);
                    float speed=_SurfaceMode>10.5 ? .84 : .63;
                    float descent=uv.y*4.9+_Time.y*speed;
                    float ripple=Noise(float2(uv.x*9.3,descent))*.72
                        +Noise(float2(uv.x*21.5,descent*2.1))*.28;
                    half luminance=dot(water.rgb,half3(.24,.61,.15));
                    half glint=smoothstep(.36,.77,ripple) * smoothstep(.37,.81,luminance);
                    albedo=water.rgb*half3(.81,.94,.97)*(.77+glint*.36);
                    albedo+=glint*half3(.074,.096,.094);
                    alpha=water.a*.96;
                }
                else if (_SurfaceMode<12.5)
                {
                    // Face depth supplies shade and blending, while the stone pillars stay upright in world space.
                    float faceHeight=input.uv.y;
                    float2 grain=frac(p*float2(.217,.324)+float2(.33,.19));
                    float2 facing=float2(.20+grain.x*.61,.19+abs(grain.y*2-1)*.36);
                    half4 slate=SAMPLE_TEXTURE2D(_CliffTex,sampler_CliffTex,facing);
                    half4 slateAlongSeam=SAMPLE_TEXTURE2D(_CliffTex,sampler_CliffTex,float2(.20+frac(grain.x+.5)*.61,facing.y));
                    slate=lerp(slate,slateAlongSeam,1-smoothstep(.025,.12,min(grain.x,1-grain.x)));
                    float brokenEdge=(Noise(p*2.9)-.5)*.35;
                    float toe=smoothstep(.02,.25,faceHeight+brokenEdge*.53);
                    float crest=1-smoothstep(.76,1.05,faceHeight+brokenEdge);
                    albedo=lerp(slate.rgb*half3(.42,.56,.65),slate.rgb*half3(.90,.95,.98),smoothstep(.06,.84,faceHeight));
                    alpha=slate.a*toe*crest;
                }
                else if (_SurfaceMode<13.5)
                {
                    float wet=SAMPLE_TEXTURE2D(_SurfaceData,sampler_SurfaceData,p/_MapSize.xy).b;
                    float shore=abs(input.uv.x*2-1);
                    float shallows=smoothstep(.22,.89,shore);
                    float2 flow=p*float2(1.86,.56)+float2(0,_Time.y*.76);
                    float current=Noise(flow)*.67+Noise(flow*1.89+15)*.33;
                    half3 painted=SAMPLE_TEXTURE2D(_WaterTex,sampler_WaterTex,
                        frac(p*float2(.29,.39)+float2(0,_Time.y*.15))).rgb;
                    float glint=smoothstep(.57,.87,current)*(.29+shallows*.71);
                    albedo=lerp(half3(.048,.195,.29),half3(.12,.41,.47),shallows);
                    albedo+=glint*(half3(.13,.24,.22)+painted*.10);
                    albedo*=.91+current*.22;
                    alpha=smoothstep(.24,.70,wet)*(1-smoothstep(.92,1,shore))*.98;
                }
                else
                {
                    float moss=input.uv.y;
                    float leafBreak=(Noise(p*4.6)-.5)*.38;
                    half3 olive=lerp(half3(.34,.47,.27),half3(.43,.57,.29),Noise(p*1.75));
                    albedo=SampleLowGrassGround(input.local,olive);
                    alpha=smoothstep(-.21,.20,moss+leafBreak)*(1-smoothstep(.28,.93,moss+leafBreak));
                }
                alpha*=input.color.a; albedo*=input.color.rgb;
                SurfaceData2D surface; InputData2D lighting;
                InitializeSurfaceData(albedo,alpha,half4(1,1,1,1),half3(0,0,1),surface);
                InitializeInputData(input.uv,input.lightingUV,lighting);
                return CombinedShapeLightShared(surface,lighting);
            }
            ENDHLSL
        }
    }
}
