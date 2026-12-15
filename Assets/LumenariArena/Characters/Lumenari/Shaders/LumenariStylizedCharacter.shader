Shader "Lumenari/Stylized Character"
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
        [Header(Crystal and expression)]
        _Crystal ("Crystal Feature", Range(0,1)) = 0
        _Fractures ("Existing Ice Fractures", 2D) = "black" {}
        [HDR] _MagicColor ("Magic Color", Color) = (.25,.72,1,1)
        _MagicEnergy ("Magic Energy", Range(0,2)) = 0
        _MagicResponse ("Concentration Response", Range(0,2)) = .7
        [Header(Dissolve)]
        _DissolveNoise ("Erosion Noise (blue)", 2D) = "gray" {}
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _ErosionScale ("Erosion Scale", Range(.5,8)) = 2.8
        _ErosionWidth ("Erosion Border", Range(.005,.18)) = .046
        [HDR] _ErosionColor ("Erosion Color", Color) = (.16,.78,1.8,1)
        _Cutoff ("Alpha Clip Threshold", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Fractures); SAMPLER(sampler_Fractures);
            TEXTURE2D(_DissolveNoise); SAMPLER(sampler_DissolveNoise);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _EyeAtlasRect;
                half _EyeBlink;
                half4 _BaseColor, _ShadowColor, _HighlightColor, _RimColor, _EmissionColor, _EyeFaceColor;
                half _ShadowEdge, _ShadowSoftness, _LightEdge, _LightSoftness, _Rim, _RimPower;
                half _Specular, _Smoothness, _Emission, _UnlitFace, _EyeMap, _EyeUV, _Cutoff;
                half4 _MagicColor, _ErosionColor;
                half _Crystal, _MagicEnergy, _MagicResponse, _Dissolve, _ErosionScale, _ErosionWidth;
            CBUFFER_END

            half Erosion(float3 local, float2 uv)
            {
                if (_Dissolve <= 0) return 0;
                float2 coordinates = (local.xz + local.yy * float2(.37,.63)) * _ErosionScale + uv * .26;
                half detail = SAMPLE_TEXTURE2D_LOD(_DissolveNoise,sampler_DissolveNoise,coordinates,.75).b;
                half pockets = .5 + .27*sin(coordinates.y*4.6 + sin(coordinates.x*3.1)) + .17*cos(coordinates.x*5.2);
                half value = saturate(lerp(pockets,detail,.38));
                half field = value - lerp(-_ErosionWidth,1.01h,_Dissolve);
                clip(field);
                return (1-smoothstep(0,_ErosionWidth,field)) * smoothstep(0,.12,_Dissolve);
            }

        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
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
                float3 local : TEXCOORD5;
                half3 vertexLights : TEXCOORD6;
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
                output.local = input.position.xyz;
                output.vertexLights = VertexLighting(position.positionWS, output.normal);
                return output;
            }
            half3 AddLight(Light light, half3 n, half3 view, half3 pigment)
            {
                half ndl = saturate(dot(n,light.direction));
                half gloss = pow(saturate(dot(n,SafeNormalize(view+light.direction))),lerp(10,112,_Smoothness));
                return light.color * (light.distanceAttenuation * light.shadowAttenuation)
                    * (pigment * ndl * .62h + gloss * _Specular * ndl * .26h);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half edge = Erosion(input.local,input.uv);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                if (_EyeMap > .5)
                {
                    float2 eye = input.uv;
                    eye.y = (eye.y - .5) / max(1 - _EyeBlink, .025) + .5;
                    float2 inside = step(0, eye) * step(eye, 1);
                    tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(eye) * _EyeAtlasRect.xy + _EyeAtlasRect.zw);
                    half atlasAlpha = _EyeAtlasRect.x < .99 ? saturate((tex.a - .35) / .59) : tex.a;
                    half mask = atlasAlpha * inside.x * inside.y;
                    half core = smoothstep(.30,.83,max(tex.r,max(tex.g,tex.b)));
                    half3 glass = tex.rgb * lerp(half3(.66,.83,.94),half3(.92,1,1),core);
                    glass += _MagicColor.rgb * (_Emission + _MagicEnergy * _MagicResponse) * lerp(.1,.65,core);
                    return half4(MixFog(lerp(_EyeFaceColor.rgb,glass,mask)+edge*_ErosionColor.rgb,input.fog),1);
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
                half3 pigment = tex.rgb * _BaseColor.rgb;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    color += pigment * input.vertexLights * .62h;
                #elif defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.position);
                    #if USE_FORWARD_PLUS
                    UNITY_LOOP for (uint directional = 0; directional < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); directional++)
                        color += AddLight(GetAdditionalLight(directional,input.world,half4(1,1,1,1)), n, view, pigment);
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        color += AddLight(GetAdditionalLight(lightIndex,input.world,half4(1,1,1,1)), n, view, pigment);
                    LIGHT_LOOP_END
                #endif
                half fractures = 0;
                if (_Crystal > .01h)
                {
                    half2 parallax = mul((half3x3)GetWorldToObjectMatrix(),view).xz * .08h;
                    half2 a = SAMPLE_TEXTURE2D(_Fractures,sampler_Fractures,input.uv + parallax).rg;
                    half2 b = SAMPLE_TEXTURE2D(_Fractures,sampler_Fractures,input.uv *.78 - parallax + .19).rg;
                    fractures = saturate(dot(a,half2(.67,.42))+dot(b,half2(.22,.13)));
                    color = lerp(color,color*.71 + _MagicColor.rgb*.16,fractures*_Crystal);
                }
                color = lerp(color,pigment,_UnlitFace) + _EmissionColor.rgb * _Emission;
                color += _MagicColor.rgb * _Crystal * (_MagicEnergy*_MagicResponse) * (.13+fractures*.67);
                color += edge * _ErosionColor.rgb;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define LUMENARI_SHADOW
            #include "LumenariCharacterDepth.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #include "LumenariCharacterDepth.hlsl"
            ENDHLSL
        }
    }
}
