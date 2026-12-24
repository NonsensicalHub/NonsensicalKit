// 路径流向：沿 LineRenderer UV.x 移动高亮段。面向 URP 12–17。
Shader "NonsensicalKit/VisualMotion/Path Flow"
{
    Properties
    {
        [MainColor] _BaseColor("底色", Color) = (0.2, 0.35, 0.55, 0.55)
        _FlowColor("流向高亮", Color) = (0.35, 0.85, 1, 1)
        _Progress("进度", Range(0, 1)) = 0
        _FlowLength("高亮长度", Range(0.02, 0.5)) = 0.18
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FlowColor;
                float _Progress;
                float _FlowLength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float u = input.uv.x;
                float len = max(0.02, _FlowLength);
                float head = _Progress;
                // 环形距离，支持循环流动。
                float d = abs(frac(u - head + 0.5) - 0.5);
                float glow = saturate(1.0 - d / len);
                glow = glow * glow;
                half4 col = lerp(_BaseColor, _FlowColor, glow);
                col.a = max(_BaseColor.a, _FlowColor.a * glow);
                return col;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
