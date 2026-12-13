Shader "Lumenari/Stylized Frost"
{
    Properties
    {
        _BaseMap ("Color / Eye Map", 2D) = "white" {}
        _BaseColor ("Midtone", Color) = (.30,.40,.63,1)
        _ShadowColor ("Shadow", Color) = (.09,.14,.26,1)
        _HighlightColor ("Light", Color) = (.50,.65,.85,1)
        _ShadowEdge ("Shadow Threshold", Range(0,1)) = .45
        _ShadowSoftness ("Shadow Softness", Range(.001,.3)) = .08
        _LightEdge ("Light Threshold", Range(0,1)) = .8
        _LightSoftness ("Light Softness", Range(.001,.3)) = .06
        _RimColor ("Rim Color", Color) = (.72,.8,1,1)
        _Rim ("Rim Strength", Range(0,1)) = .08
        _RimPower ("Rim Power", Range(1,8)) = 3.5
        _Specular ("Specular Strength", Range(0,1)) = .08
        _Smoothness ("Smoothness", Range(0,1)) = .3
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _Emission ("Emission Strength", Range(0,2)) = 0
        _UnlitFace ("Unlit Face", Range(0,1)) = 0
        _EyeAtlasRect ("Eye Atlas Rect", Vector) = (1,1,0,0)
        _EyeBlink ("Eye Closure", Range(0,1)) = 0
        _EyeMap ("Eye Projection", Range(0,1)) = 0
        _EyeUV ("Eye UV Channel", Range(0,1)) = 0
        _EyeFaceColor ("Face Background", Color) = (.016,.023,.039,1)
        _Cutoff ("Alpha Clip Threshold", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _EyeAtlasRect;
                half _EyeBlink;
                half4 _BaseColor, _ShadowColor, _HighlightColor, _RimColor, _EmissionColor, _EyeFaceColor;
                half _ShadowEdge, _ShadowSoftness, _LightEdge, _LightSoftness, _Rim, _RimPower;
                half _Specular, _Smoothness, _Emission, _UnlitFace, _EyeMap, _EyeUV, _Cutoff;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 shadow : TEXCOORD4;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.position.xyz);
                output.position = position.positionCS;
                output.world = position.positionWS;
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = TRANSFORM_TEX(lerp(input.uv, input.uv2, _EyeUV), _BaseMap);
                output.fog = ComputeFogFactor(position.positionCS.z);
                output.shadow = GetShadowCoord(position);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                if (_EyeMap > .5)
                {
                    float2 eye = input.uv;
                    eye.y = (eye.y - .5) / max(1 - _EyeBlink, .025) + .5;
                    float2 inside = step(0, eye) * step(eye, 1);
                    tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(eye) * _EyeAtlasRect.xy + _EyeAtlasRect.zw);
                    half atlasAlpha = _EyeAtlasRect.x < .99 ? saturate((tex.a - .35) / .59) : tex.a;
                    half mask = atlasAlpha * inside.x * inside.y;
                    return half4(MixFog(lerp(_EyeFaceColor.rgb, tex.rgb, mask), input.fog), 1);
                }
                clip(tex.a - _Cutoff);
                half3 n = normalize(input.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                Light light = GetMainLight(input.shadow);
                half shade = saturate(dot(n, light.direction)) * light.shadowAttenuation;
                half mid = smoothstep(_ShadowEdge - _ShadowSoftness, _ShadowEdge + _ShadowSoftness, shade);
                half high = smoothstep(_LightEdge - _LightSoftness, _LightEdge + _LightSoftness, shade);
                half3 color = lerp(lerp(_ShadowColor.rgb, _BaseColor.rgb, mid), _HighlightColor.rgb, high);
                color *= lerp(1, light.color, mid * .34) * tex.rgb;
                half spec = pow(saturate(dot(n, SafeNormalize(light.direction + view))), lerp(8,112,_Smoothness));
                color += spec * _Specular * .18 * light.color * mid;
                color += pow(1 - saturate(dot(n,view)), _RimPower) * _Rim * .25 * _RimColor.rgb;
                color = lerp(color, _BaseColor.rgb * tex.rgb, _UnlitFace) + _EmissionColor.rgb * _Emission;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
