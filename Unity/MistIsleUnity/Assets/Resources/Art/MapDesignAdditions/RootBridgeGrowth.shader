Shader "MistIsle/2D/Root Bridge Growth"
{
    Properties
    {
        [PerRendererData] _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _BridgeGrowth("Growth from both banks", Range(0, 1)) = 1
        _BridgeFrame("Sprite UV bounds", Vector) = (0, 0, 1, 1)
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
            #pragma vertex BridgeVertex
            #pragma fragment BridgeFragment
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
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BridgeFrame;
                float _BridgeGrowth;
            CBUFFER_END

            Varyings BridgeVertex(Attributes input)
            {
                Varyings output = CommonLitVertex(input);
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            half4 BridgeFragment(Varyings input) : SV_Target
            {
                float2 spritePosition = (input.uv - _BridgeFrame.xy) * _BridgeFrame.zw;
                float rootEdge = sin(spritePosition.y * 28.0 + spritePosition.x * 8.0) * .031
                               + sin(spritePosition.y * 63.0 - spritePosition.x * 11.0) * .013;
                float distanceFromBank = min(spritePosition.x, 1.0 - spritePosition.x) + rootEdge * (1.0 - _BridgeGrowth);
                float front = lerp(.115, .555, _BridgeGrowth);
                float revealed = 1.0 - smoothstep(front - .023, front, distanceFromBank);
                float light = (1.0 - smoothstep(.006, .055, abs(front - distanceFromBank)))
                            * (1.0 - smoothstep(.78, 1.0, _BridgeGrowth));
                half4 tint = input.color;
                tint.a *= revealed;
                tint.rgb *= 1.0h + half3(.26h, .42h, .12h) * light;
                return CommonLitFragment(input, tint);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
