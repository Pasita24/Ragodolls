Shader "Lumenari/Visual Development/Stylized Cryo Ice"
{
    Properties
    {
        [Header(Volume and facets)]
        _BaseColor ("Base Color",Color)=(.26,.52,.62,1)
        _DeepColor ("Deep Ice Color",Color)=(.027,.082,.15,1)
        _Depth ("Depth Influence",Range(0,1))=.72
        _Smoothness ("Maximum Smoothness",Range(0,1))=.87
        [Header(Fractures and frost)]
        _Fractures ("Fractures R and G",2D)="black" {}
        _Surface ("Frost R Roughness G Dissolve B",2D)="gray" {}
        [Normal] _Normal ("Surface Normal",2D)="bump" {}
        _NormalStrength ("Normal Strength",Range(0,2))=.57
        _FractureColor ("Fracture Color",Color)=(.53,.77,.81,1)
        _FractureIntensity ("Fracture Intensity",Range(0,2))=.86
        _FractureScale ("Fracture Scale",Range(.4,4))=1
        _FrostColor ("Frost Color",Color)=(.69,.78,.79,1)
        _Frost ("Frost Amount",Range(0,1))=.49
        [Header(Edge light and erosion)]
        _FresnelPower ("Fresnel Power",Range(1,8))=4
        _FresnelIntensity ("Fresnel Intensity",Range(0,1))=.38
        _Emission ("Emission Intensity",Range(0,2))=.24
        _BandStrength ("Soft toon bands",Range(0,1))=.66
        _BandWidth ("Band softness",Range(.015,.22))=.085
        _Dissolve ("Dissolve Amount",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Fractures);SAMPLER(sampler_Fractures);
            TEXTURE2D(_Surface);SAMPLER(sampler_Surface);
            TEXTURE2D(_Normal);SAMPLER(sampler_Normal);
            CBUFFER_START(UnityPerMaterial)
              half4 _BaseColor,_DeepColor,_FrostColor,_FractureColor;
              half _Depth,_Smoothness,_NormalStrength,_FractureIntensity,_FractureScale,_Frost;
              half _FresnelPower,_FresnelIntensity,_Emission,_Dissolve,_BandStrength,_BandWidth;
            CBUFFER_END
            struct V {float4 pos:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;};
            struct P {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 local:TEXCOORD1;
                half3 normal:TEXCOORD2;half3 tangent:TEXCOORD3;half3 bitangent:TEXCOORD4;float2 uv:TEXCOORD5;};
            P Vert(V i)
            {
                P o;
                o.local=i.pos.xyz;
                o.world=TransformObjectToWorld(o.local);
                o.pos=TransformWorldToHClip(o.world);
                VertexNormalInputs basis=GetVertexNormalInputs(i.normal,i.tangent);
                o.normal=basis.normalWS;o.tangent=basis.tangentWS;o.bitangent=basis.bitangentWS;o.uv=i.uv;
                return o;
            }
            half3 ReflectLight(Light l,half3 n,half3 v,half smooth)
            {
                half facing=saturate(dot(n,l.direction));
                half gloss=pow(saturate(dot(n,normalize(v+l.direction))),lerp(9,142,smooth));
                return l.color*l.distanceAttenuation*l.shadowAttenuation*(facing*.36+gloss*smooth*.82);
            }
            half4 Frag(P i):SV_Target
            {
                half3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half3 face=normalize(i.normal);
                half3 viewLocal=half3(dot(v,i.tangent),dot(v,i.bitangent),dot(v,face));
                half3 cubic=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv).rgb;
                half phase=_Dissolve*1.08-.035;
                clip(cubic.b-phase);
                half edge=(1-smoothstep(.01,.065,cubic.b-phase))*step(.025,_Dissolve);

                float2 fractureUV=i.uv*_FractureScale;
                float2 offset=viewLocal.xy/(.65+abs(viewLocal.z))*.085*_Depth;
                half2 nearLayer=SAMPLE_TEXTURE2D(_Fractures,sampler_Fractures,fractureUV+offset).rg;
                half2 innerLayer=SAMPLE_TEXTURE2D(_Fractures,sampler_Fractures,fractureUV*.83-offset*1.8+float2(.24,.08)).rg;
                half fracture=saturate((nearLayer.x*.99+nearLayer.y*.71+innerLayer.x*.49+innerLayer.y*.25)*_FractureIntensity);

                half frost=saturate(cubic.r*_Frost*1.45+(1-smoothstep(.03,.86,i.local.y))*.30*_Frost);
                half smooth=lerp(_Smoothness,.25,cubic.g*.58+frost*.38);
                half3 fine=UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal,sampler_Normal,i.uv*1.5),_NormalStrength);
                half3 n=normalize(fine.x*i.tangent+fine.y*i.bitangent+fine.z*i.normal);
                half rim=pow(saturate(1-abs(dot(face,v))),_FresnelPower)*(1-.48*frost);
                half depth=saturate(.19+.41*abs(dot(face,v))+.21*(1-smoothstep(.18,1.67,i.local.y)))*_Depth;
                half3 baseColor=lerp(_BaseColor.rgb,_DeepColor.rgb,depth);
                baseColor=lerp(baseColor,_FrostColor.rgb,frost*.71);
                baseColor=lerp(baseColor,_FractureColor.rgb,fracture*(1-.53*frost)*.65);

                Light main=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 direct=ReflectLight(main,n,v,smooth);
                half key=saturate(dot(face,main.direction));
                half bands=.22+.31*smoothstep(.28-_BandWidth,.28+_BandWidth,key)+.45*smoothstep(.72-_BandWidth,.72+_BandWidth,key);
                direct=lerp(direct,main.color*bands*main.shadowAttenuation,_BandStrength);
                #if defined(_ADDITIONAL_LIGHTS)
                for(uint index=0;index<GetAdditionalLightsCount();index++)
                    direct+=ReflectLight(GetAdditionalLight(index,i.world),n,v,smooth);
                #endif
                half3 environment=GlossyEnvironmentReflection(reflect(-v,n),i.world,1-smooth,1,GetNormalizedScreenSpaceUV(i.pos));
                half band=pow(saturate(dot(reflect(-v,n),normalize(half3(-.47,.62,.54)))),lerp(6,27,smooth));
                half3 reflections=(environment*.19+band*half3(.6,.79,.86)*.53)*(smooth+rim*.45);
                half3 emissive=_FractureColor.rgb*(fracture*_Emission*.38+rim*_FresnelIntensity)+edge*half3(.22,.67,.85)*.78;
                return half4(baseColor*(.64+direct)+reflections+emissive,1);
            }
            ENDHLSL
        }
    }
}
