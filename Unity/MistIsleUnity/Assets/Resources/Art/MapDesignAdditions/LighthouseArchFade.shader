Shader "MistIsle/2D/Lighthouse Arch Fade"
{
    Properties
    {
        [PerRendererData] _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _ArchFadeRange("Fade height range", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex ArchVertex
            #pragma fragment ArchFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float height : TEXCOORD2;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ArchFadeRange;
            CBUFFER_END

            Varyings ArchVertex(Attributes input)
            {
                Varyings output = CommonLitVertex(input);
                output.color = input.color * unity_SpriteColor;
                output.height = input.positionOS.y;
                return output;
            }

            half4 ArchFragment(Varyings input) : SV_Target
            {
                half4 tint = input.color;
                tint.a = lerp(1.0h, tint.a, smoothstep(_ArchFadeRange.x, _ArchFadeRange.y, input.height));
                return CommonLitFragment(input, tint);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
