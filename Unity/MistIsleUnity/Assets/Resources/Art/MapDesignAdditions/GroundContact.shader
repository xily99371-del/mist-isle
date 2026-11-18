Shader "MistIsle/Collider Ground Contact"
{
    Properties { _ReceiverMask("Dry ground receivers",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 mapPosition:TEXCOORD0; };
            TEXTURE2D(_ReceiverMask); SAMPLER(sampler_ReceiverMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _MapSize;
                float4 _Hull[32];
                float4 _CastOffset;
                half4 _ShadowColor;
                float _HullCount;
                float _Softness;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings o; o.positionCS=TransformObjectToHClip(input.positionOS);
                o.mapPosition=input.positionOS.xy; return o;
            }
            float HullDistance(float2 p)
            {
                float nearest=100000; bool inside=false;
                int count=(int)_HullCount;
                for(int i=0,j=count-1;i<count;j=i++)
                {
                    float2 a=_Hull[i].xy,b=_Hull[j].xy,edge=b-a;
                    float t=saturate(dot(p-a,edge)/max(dot(edge,edge),.000001));
                    float2 d=p-a-edge*t; nearest=min(nearest,dot(d,d));
                    if((a.y>p.y)!=(b.y>p.y))
                        if(p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
                }
                return sqrt(nearest)*(inside?-1:1);
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 uv=input.mapPosition/_MapSize.xy;
                clip(min(min(uv.x,uv.y),min(1-uv.x,1-uv.y)));
                // Point-filtered physical water data: never darken the water surface with a ground decal.
                clip(SAMPLE_TEXTURE2D(_ReceiverMask,sampler_ReceiverMask,uv).r-.5);
                float contact=1-smoothstep(-.015,_Softness,HullDistance(input.mapPosition));
                float cast=0;
                for(int step=1;step<=3;step++)
                {
                    float t=step/3.0;
                    float distance=HullDistance(input.mapPosition-_CastOffset.xy*t);
                    cast=max(cast,(1-smoothstep(-.015,_Softness*(1+t*.6),distance))*(1-t*.45));
                }
                float alpha=max(contact*.88,cast*.65)*_ShadowColor.a;
                return half4(_ShadowColor.rgb,alpha);
            }
            ENDHLSL
        }
    }
}
