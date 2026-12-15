Shader "Lumenari/VFX/Stylized Ground Debris"
{
    Properties
    {
        _SurfaceTint ("Terrain tint",Color)=(.33,.37,.43,1)
        _Frost ("Frost amount",Range(0,1))=0
        _Roughness ("Roughness",Range(0,1))=.78
        _Dissolve ("Dissolve",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _SurfaceTint;
            half _Frost,_Roughness,_Dissolve;
            CBUFFER_END
            struct Attributes {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings {float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 local:TEXCOORD2;float3 world:TEXCOORD3;half alpha:TEXCOORD4;};
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.p=TransformObjectToHClip(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);
                o.uv=i.uv;o.local=i.p.xyz;o.world=TransformObjectToWorld(i.p.xyz);o.alpha=i.color.a;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float grain=frac(sin(dot(floor(i.local*53),float3(12.8,78.2,39.1)))*43758.5);
                clip(grain-max(_Dissolve,1-i.alpha)*1.01);
                half cap=step(.6,i.uv.x);
                half3 n=normalize(i.n);
                Light sun=GetMainLight();
                half shade=.29+.70*smoothstep(.13,.56,dot(n,sun.direction));
                half3 light=shade*lerp(half3(.65,.70,.80),sun.color,.65);
                #if defined(_ADDITIONAL_LIGHTS)
                for(uint j=0;j<GetAdditionalLightsCount();j++)
                {
                    Light probe=GetAdditionalLight(j,i.world);
                    light+=probe.color*probe.distanceAttenuation*saturate(dot(n,probe.direction))*.37;
                }
                #endif
                half frost=_Frost*smoothstep(.42,.82,grain*.46+cap*.43+i.uv.y*.36);
                half vein=pow(saturate(1-abs(sin(dot(i.local,float3(29,43,21))))),12)*frost*(1-cap*.46);
                half glint=pow(saturate(dot(n,normalize(sun.direction+GetWorldSpaceNormalizeViewDir(i.world)))),15)*(.22*(1-_Roughness));
                half3 stone=_SurfaceTint.rgb*lerp(.47,1.06,cap)*(.88+i.uv.y*.20);
                return half4(lerp(stone,half3(.52,.66,.73),frost)*light+glint+vein*half3(.05,.25,.38),1);
            }
            ENDHLSL
        }
    }
}
