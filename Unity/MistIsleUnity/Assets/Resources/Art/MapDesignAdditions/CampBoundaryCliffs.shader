Shader "MistIsle/Continuous Camp Boundary Cliffs"
{
    Properties
    {
        _FaceTex("Approved cliff face",2D)="white" {} _CornerTex("Approved cliff corner",2D)="white" {}
        _StoneTex("Approved slate surface",2D)="white" {} _BandLimits("West end, north start, east start, north end",Vector)=(3,45,63,48)
        _CrestTex("Approved coastal grass",2D)="white" {}
        _MapSize("Map dimensions",Vector)=(64,48,0,0)
        _SouthwestShoulder("Corner shore elevations, rise and blend",Vector)=(8,8.56,2.35,5.18)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags {"LightMode"="Universal2D"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
            struct Attributes {float3 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half2 lightingUV:TEXCOORD1;float2 local:TEXCOORD2;};
            TEXTURE2D(_FaceTex);SAMPLER(sampler_FaceTex);
            TEXTURE2D(_CornerTex);SAMPLER(sampler_CornerTex);
            TEXTURE2D(_StoneTex);SAMPLER(sampler_StoneTex);
            TEXTURE2D(_CrestTex);SAMPLER(sampler_CrestTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BandLimits;
                float4 _MapSize;
                float4 _SouthwestShoulder;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS);output.uv=input.uv;output.local=input.positionOS.xy;
                output.lightingUV=half2(ComputeScreenPos(output.positionCS/output.positionCS.w).xy);return output;
            }
            float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float Noise(float2 p)
            {
                float2 cell=floor(p),blend=frac(p);blend=blend*blend*(3-2*blend);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),blend.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),blend.x),blend.y);
            }
            half3 RockFace(float tangent,float elevation,float2 localPosition)
            {
                float phase=frac(tangent*.12 + (Noise(localPosition*.24)-.5)*.095);
                float y=lerp(.15,.88,elevation);
                half4 art=SAMPLE_TEXTURE2D(_FaceTex,sampler_FaceTex,float2(lerp(.045,.955,phase),y));
                half4 join=SAMPLE_TEXTURE2D(_FaceTex,sampler_FaceTex,float2(lerp(.045,.955,frac(phase+.5)),y));
                float ends=1-smoothstep(.04,.18,min(phase,1-phase));
                half3 reserve=SAMPLE_TEXTURE2D(_StoneTex,sampler_StoneTex,float2(.32,.45)).rgb;
                art=lerp(art,join,ends);
                return lerp(reserve*.89,art.rgb,saturate(art.a))*(.88+Noise(localPosition*.32)*.18);
            }
            float MirrorRun(float value) { return 1-abs(frac(value*.5)*2-1); }

            half3 NorthHeadland(float2 position,float depth)
            {
                // The lookout and storage back onto taller shoulders. Between them, leave a lower
                // saddle behind the hut so the roof and upper path retain their own silhouettes.
                float westShoulder=smoothstep(3,10,position.x)*(1-smoothstep(18,27,position.x));
                float eastShoulder=smoothstep(33,47,position.x)*(1-smoothstep(54,64,position.x));
                float seamNoise=Noise(float2(position.x*.57,9));
                float crest=.76+.15*westShoulder+.17*eastShoulder+(seamNoise-.5)*.09;
                float rise=depth/crest;

                // Mirror across the inner rock columns so horizontal UVs remain continuous and
                // never stretch one opaque column across either transparent end of the artwork.
                float run=position.x*.089+.14*Noise(float2(position.x*.17,11));
                float2 mainUv=float2(lerp(.085,.915,MirrorRun(run)),lerp(.14,.96,saturate(rise)));
                half4 face=SAMPLE_TEXTURE2D(_FaceTex,sampler_FaceTex,mainUv);

                // A second sample in the opaque part of the same painted face backs the real
                // crevices. It tracks the horizontal artwork instead of filling them with a stripe.
                float2 slabUv=float2(lerp(.13,.89,MirrorRun(run*.82+.63)),lerp(.18,.61,saturate(rise)));
                half3 rearStone=SAMPLE_TEXTURE2D(_FaceTex,sampler_FaceTex,slabUv).rgb*half3(.83,.88,.95);

                float2 sodUv=frac(position*float2(.71,.93)+float2(seamNoise*.23,.29));
                half3 sod=SAMPLE_TEXTURE2D(_CrestTex,sampler_CrestTex,sodUv).rgb;
                float shelfEdge=rise+(seamNoise-.5)*.055;
                half3 rearShelf=lerp(rearStone,sod*half3(.81,.91,.94),smoothstep(.78,.95,shelfEdge));
                half3 frontFace=face.rgb*half3(.94,.98,1.02);
                return lerp(rearShelf,frontFace,face.a*(1-smoothstep(.93,1.03,shelfEdge)));
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 localPosition=floor(input.local*16)/16;
                float north=saturate((localPosition.y-_BandLimits.y)/max(.01,_BandLimits.w-_BandLimits.y));
                float west=saturate((_BandLimits.x-localPosition.x)/max(.01,_BandLimits.x));
                float east=saturate((localPosition.x-_BandLimits.z)/max(.01,_MapSize.x-_BandLimits.z));
                float side=max(west,east);
                float northBand=step(_BandLimits.y,localPosition.y);
                float corner=northBand*max(step(localPosition.x,_BandLimits.x),step(_BandLimits.z,localPosition.x));
                half3 northFace=NorthHeadland(localPosition,north);
                half3 sideFace=RockFace(localPosition.y,side,localPosition);
                float sideWeight=lerp(1,corner*smoothstep(-.14,.16,side-north),northBand);
                half3 albedo=lerp(northFace,sideFace,sideWeight);
                half3 cornerArt=SAMPLE_TEXTURE2D(_CornerTex,sampler_CornerTex,lerp(float2(.12,.12),float2(.88,.65),frac(localPosition*.37))).rgb;
                half cornerGrain=dot(cornerArt,half3(.3,.5,.2));
                albedo=lerp(albedo,albedo*(.90+cornerGrain*.25),corner*.65);

                // The shore face is drawn underneath this patch. Blend inside the shared raised
                // profile so neither the first dry tile nor the edge of the old side texture cuts across it.
                float westWidth=max(.01,_BandLimits.x);
                float innerDistance=westWidth-input.local.x;
                float waterline=lerp(_SouthwestShoulder.x,_SouthwestShoulder.y,saturate(input.local.x/westWidth));
                float lip=waterline+.055+_SouthwestShoulder.z*(1-smoothstep(0,westWidth,input.local.x));
                float aboveLip=input.local.y-lip;
                float westSide=(1-northBand)*step(0,innerDistance);
                float turn=westSide*(1-smoothstep(.28,2.8,aboveLip));
                half3 cornerFace=RockFace(localPosition.x, saturate((aboveLip+1.35)/2.6),localPosition);
                albedo=lerp(albedo,cornerFace,turn);
                float shoreJoin=smoothstep(-.74,-.04,aboveLip);
                float nearFoot=1-smoothstep(1.08,_SouthwestShoulder.w,input.local.y-waterline);
                float weatheredEdge=smoothstep(-.021,.13+.09*Noise(input.local*4.7),innerDistance);
                float opacity=lerp(1,shoreJoin*lerp(1,weatheredEdge,nearFoot),westSide);

                SurfaceData2D surface;InputData2D lighting;
                InitializeSurfaceData(albedo,opacity,half4(1,1,1,1),half3(0,0,1),surface);
                InitializeInputData(input.uv,input.lightingUV,lighting);
                return CombinedShapeLightShared(surface,lighting);
            }
            ENDHLSL
        }
    }
}
