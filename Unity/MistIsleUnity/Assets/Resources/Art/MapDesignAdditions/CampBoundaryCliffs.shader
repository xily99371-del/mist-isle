Shader "MistIsle/Continuous Camp Boundary Cliffs"
{
    Properties
    {
        _FaceTex("Approved cliff face",2D)="white" {} _CornerTex("Approved cliff corner",2D)="white" {}
        _StoneTex("Approved slate surface",2D)="white" {} _BandLimits("West end, north start, east start, north end",Vector)=(3,45,63,48)
        _MapSize("Map dimensions",Vector)=(64,48,0,0)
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
            CBUFFER_START(UnityPerMaterial) float4 _BandLimits;float4 _MapSize; CBUFFER_END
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
            half4 Frag(Varyings input):SV_Target
            {
                float2 localPosition=floor(input.local*16)/16;
                float north=saturate((localPosition.y-_BandLimits.y)/max(.01,_BandLimits.w-_BandLimits.y));
                float west=saturate((_BandLimits.x-localPosition.x)/max(.01,_BandLimits.x));
                float east=saturate((localPosition.x-_BandLimits.z)/max(.01,_MapSize.x-_BandLimits.z));
                float side=max(west,east);
                float corner=step(_BandLimits.y,localPosition.y)*max(step(localPosition.x,_BandLimits.x),step(_BandLimits.z,localPosition.x));
                half3 northFace=RockFace(localPosition.x,north,localPosition);
                half3 sideFace=RockFace(localPosition.y,side,localPosition);
                half3 albedo=lerp(northFace,sideFace,step(north,side));
                half3 cornerArt=SAMPLE_TEXTURE2D(_CornerTex,sampler_CornerTex,lerp(float2(.12,.12),float2(.88,.65),frac(localPosition*.37))).rgb;
                half cornerGrain=dot(cornerArt,half3(.3,.5,.2));
                albedo=lerp(albedo,albedo*(.90+cornerGrain*.25),corner*.65);
                SurfaceData2D surface;InputData2D lighting;
                // Coverage is deliberately opaque. The source sprites' transparent edges cannot reopen rock seams.
                InitializeSurfaceData(albedo,1,half4(1,1,1,1),half3(0,0,1),surface);
                InitializeInputData(input.uv,input.lightingUV,lighting);
                return CombinedShapeLightShared(surface,lighting);
            }
            ENDHLSL
        }
    }
}
