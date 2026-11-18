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
            float3 NaturalFacet(float2 coordinates)
            {
                float2 lattice=floor(coordinates),fraction=frac(coordinates),nearestDelta=0,nearestCell=0;
                float first=100,second=100;
                [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++)
                {
                    float2 neighbor=float2(x,y),identity=lattice+neighbor;
                    float2 seed=.13+.74*float2(Hash(identity),Hash(identity+17.7));
                    float2 delta=neighbor+seed-fraction;float distance=dot(delta,delta);
                    if(distance<first){second=first;first=distance;nearestDelta=delta;nearestCell=identity;}
                    else second=min(second,distance);
                }
                float fracture=smoothstep(.018,.10,sqrt(second)-sqrt(first));
                float plane=dot(nearestDelta,float2(-.12,.18));
                return float3(Hash(nearestCell),fracture,plane);
            }
            half3 RockFace(float tangent,float elevation,float2 localPosition)
            {
                float warped=tangent*.43+Noise(float2(tangent*.27,elevation*3.1))*.15;
                float2 uv=float2(frac(warped),saturate(elevation));
                half4 faceSample=SAMPLE_TEXTURE2D(_FaceTex,sampler_FaceTex,lerp(float2(.12,.12),float2(.90,.66),uv));
                half3 original=lerp(half3(.42,.43,.47),faceSample.rgb,faceSample.a);
                half4 plateSample=SAMPLE_TEXTURE2D(_StoneTex,sampler_StoneTex,lerp(float2(.17,.48),float2(.65,.87),uv));
                half3 plate=lerp(half3(.52,.54,.58),plateSample.rgb,plateSample.a);
                float3 facets=NaturalFacet(float2(tangent*.57+elevation*.31,elevation*1.8));
                half3 stone=lerp(half3(.49,.52,.58),plate*.58+original*.19+half3(.10,.12,.15),.60);
                stone*=.88+facets.x*.20+facets.z;
                stone*=lerp(.79,1,facets.y);
                stone*=lerp(.79,1.08,smoothstep(0,1,elevation));
                float mossLimit=.76+Noise(localPosition*.9)*.14;
                float moss=smoothstep(mossLimit-.045,mossLimit+.015,elevation);
                float2 capUV=float2(frac(tangent*.5),lerp(.73,.96,saturate((elevation-.80)*5)));
                half4 capSample=SAMPLE_TEXTURE2D(_FaceTex,sampler_FaceTex,capUV);
                half3 cap=lerp(half3(.36,.48,.21),capSample.rgb,capSample.a);
                stone=lerp(stone,lerp(cap,half3(.35,.49,.23),.30),moss);
                float roots=(1-smoothstep(.03,.19,elevation))*step(.64,Noise(localPosition*1.4));
                return lerp(stone,half3(.26,.34,.22),roots*.52);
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
