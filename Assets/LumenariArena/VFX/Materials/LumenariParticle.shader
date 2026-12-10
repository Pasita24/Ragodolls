Shader "Lumenari/Frost Particle"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Billboard ("Soft Billboard", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Billboard;
            CBUFFER_END
            struct Attributes { float3 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.color = input.color * _Tint;
                output.uv = input.uv;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 centered = input.uv * 2 - 1;
                half fade = lerp(1, pow(saturate(1 - dot(centered, centered)), 2), _Billboard);
                return half4(input.color.rgb, input.color.a * fade);
            }
            ENDHLSL
        }
    }
}
