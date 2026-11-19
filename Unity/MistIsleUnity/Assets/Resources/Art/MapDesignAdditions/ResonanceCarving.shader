Shader "MistIsle/Lighthouse Resonance Carving"
{
    Properties
    {
        _Stone("Original authored carving", 2D) = "white" {}
        _Recolor("Map original relief luminance to mineral color", Range(0,1)) = 0
        _Circular("Soften the circular mesh contour", Float) = 0
        _PavingBlend("Set relief into weathered limestone", Range(0,1)) = 0
        _Emission("Local awakened carving light", Range(0,1)) = 0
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

            struct Attributes { float3 vertex:POSITION; float2 uv:TEXCOORD0; float2 contour:TEXCOORD1; half4 color:COLOR; };
            struct Varyings
            {
                float4 vertex:SV_POSITION;
                float2 uv:TEXCOORD0;
                float2 contour:TEXCOORD1;
                half2 lightUV:TEXCOORD2;
                half4 color:COLOR;
            };
            TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
            CBUFFER_START(UnityPerMaterial)
                half _Recolor;
                half _Circular;
                half _PavingBlend;
                half _Emission;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.vertex = TransformObjectToHClip(input.vertex);
                output.uv = input.uv;
                output.contour = input.contour;
                output.color = input.color;
                output.lightUV = half2(ComputeScreenPos(output.vertex / output.vertex.w).xy);
                return output;
            }

            half4 Frag(Varyings input):SV_Target
            {
                half4 original = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, input.uv);
                half luminance = dot(original.rgb, half3(.213, .715, .072));
                half relief = saturate((luminance - .08) / .75);
                // Re-map luminance rather than multiply cyan/violet by original gold.
                half3 mineral = input.color.rgb * (.19 + relief * 1.13);
                half3 albedo = lerp(original.rgb * input.color.rgb, mineral, _Recolor);
                half gold = saturate((original.r - original.b) * 3 + (original.g - original.b) * 1.5);
                half3 limestone = half3(.67, .68, .71) * (.95 + luminance * .10);
                half3 settled = lerp(limestone, original.rgb * half3(.84, .87, .92), .25 + gold * .29);
                albedo = lerp(albedo, settled, _PavingBlend);
                half radial = length((input.contour - .5) * 2);
                half edge = lerp(1, 1 - smoothstep(.958, 1, radial), _Circular);
                half alpha = original.a * input.color.a * edge;
                SurfaceData2D surface;
                InputData2D light;
                InitializeSurfaceData(albedo, alpha, half4(1,1,1,1), half3(0,0,1), surface);
                InitializeInputData(input.uv, input.lightUV, light);
                half4 result = CombinedShapeLightShared(surface, light);
                result.rgb += mineral * relief * _Emission;
                return result;
            }
            ENDHLSL
        }
    }
}
