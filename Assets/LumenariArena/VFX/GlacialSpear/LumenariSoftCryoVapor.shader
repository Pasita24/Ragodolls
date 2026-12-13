Shader "Lumenari/VFX/Soft Cryo Vapor"
{
    Properties
    {
        [HDR] _Tint ("Tint HDR", Color) = (1,1,1,1)
        _MainTex ("Shape Map", 2D) = "white" {}
        _NoiseTex ("Dissolve Noise", 2D) = "white" {}
        _Intensity ("Intensity", Range(0,4)) = 1
        _SoftDistance ("Depth feather", Range(0,2)) = .70
        _Opacity ("Opacity", Range(0,1)) = 1
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _NoiseScale ("Noise Scale", Float) = 2
        _NoiseSpeed ("Noise Speed", Float) = .2
        _SoftEdges ("Soft Edges", Range(.02,1)) = .55
        [Enum(One,1,OneMinusSrcAlpha,10)] _DstBlend ("Blend Destination", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha [_DstBlend]
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
                        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                half _Intensity, _Opacity, _Dissolve, _NoiseScale, _NoiseSpeed, _SoftEdges, _SoftDistance;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float eye : TEXCOORD1; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv,_MainTex);
                output.color = input.color;
                output.eye = -TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz)).z;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half shape = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv).a;
                half noise = SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,input.uv*_NoiseScale+_Time.y*_NoiseSpeed).r;
                half mask = smoothstep(0,_SoftEdges,shape) * lerp(1,smoothstep(_Dissolve,_Dissolve+.2,noise),saturate(_Dissolve*4));
                if (_SoftDistance > .001)
                {
                    float2 depthUV=GetNormalizedScreenSpaceUV(input.positionCS);
                    float sceneEye=LinearEyeDepth(SampleSceneDepth(depthUV),_ZBufferParams);
                    if(sceneEye > 0)
                        mask*=saturate((sceneEye-input.eye)/_SoftDistance);
                }
                return half4(_Tint.rgb*input.color.rgb*_Intensity,_Tint.a*input.color.a*_Opacity*mask);
            }
            ENDHLSL
        }
    }
}
