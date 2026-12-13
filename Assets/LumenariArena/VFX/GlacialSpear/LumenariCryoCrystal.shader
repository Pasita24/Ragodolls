Shader "Lumenari/VFX/Cryo Crystal"
{
    Properties
    {
        _Deep ("Depth", Color) = (.023,.13,.34,1)
        _Ice ("Ice", Color) = (.16,.65,.87,1)
        [HDR] _Edge ("Edge emission", Color) = (.29,1,1.4,1)
        _Rim ("Fresnel", Range(0,1)) = .4
        _Veins ("Internal veins", Range(0,1)) = .24
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _NoiseScale ("Fracture noise", Float) = 8
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Pass
        {
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Deep,_Ice,_Edge;
            half _Rim,_Veins,_Dissolve,_NoiseScale;
            CBUFFER_END
            struct V { float4 pos:POSITION; half3 n:NORMAL; };
            struct P { float4 pos:SV_POSITION; half3 n:TEXCOORD0; float3 world:TEXCOORD1; float3 local:TEXCOORD2; };
            P Vert(V i)
            {
                P o;
                o.local=i.pos.xyz;
                o.world=TransformObjectToWorld(o.local);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 Frag(P i):SV_Target
            {
                half3 n=normalize(i.n);
                half face=saturate(dot(n,normalize(half3(-.55,.75,.33)))*.55+.48);
                half rim=pow(saturate(1-abs(dot(n,GetWorldSpaceNormalizeViewDir(i.world)))),2);
                float3 p=i.local*_NoiseScale;
                half grain=saturate(.5+.22*sin(p.x*2.3+p.z*3.1+p.y)*cos(p.y*2.7-p.x*1.9)+.23*sin(p.y*6.2+p.z*2.4));
                half dissolve=_Dissolve*1.13;
                clip(grain-dissolve);
                half edge=saturate(1-(grain-dissolve)*18)*smoothstep(.02,.12,dissolve);
                half vein=pow(1-abs(sin((p.x+p.z*.6-p.y*.64)*5+grain*2)),11)*_Veins;
                half3 color=lerp(_Deep.rgb,_Ice.rgb,saturate(face*.68+i.local.y*.34));
                return half4(color+_Edge.rgb*(rim*_Rim+vein+edge*.85),1);
            }
            ENDHLSL
        }
    }
}
