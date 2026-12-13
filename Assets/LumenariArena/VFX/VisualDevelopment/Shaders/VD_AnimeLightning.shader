Shader "Lumenari/Visual Development/Anime Lightning"
{
    Properties
    {
        [HDR] _CoreColor ("White Core",Color)=(1.05,1.2,1.28,1)
        [HDR] _Cyan ("Mid Cyan",Color)=(.10,.78,1.03,1)
        [HDR] _Halo ("Outer Blue",Color)=(.033,.19,.52,1)
        _CoreWidth ("Core Width",Range(.02,.45))=.16
        _Opacity ("Opacity",Range(0,1))=.95
        _Pulse ("Pulse",Range(0,1))=1
        _Dissolve ("Dissolve",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _CoreColor,_Cyan,_Halo;
            half _CoreWidth,_Opacity,_Pulse,_Dissolve;
            CBUFFER_END
            struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct P {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            P Vert(V i) {P o;o.pos=TransformObjectToHClip(i.pos.xyz);o.uv=i.uv;return o;}
            half4 Frag(P i):SV_Target
            {
                half x=i.uv.x;
                half d=abs(i.uv.y*2-1);
                half core=1-smoothstep(_CoreWidth*.63,_CoreWidth,d);
                half mid=1-smoothstep(.27,.62,d);
                half halo=pow(saturate(1-d),2.1);
                half cap=smoothstep(0,.04,x)*smoothstep(0,.12,1-x);
                half edge=1-smoothstep(.94,1,d);
                half breakMask=smoothstep(_Dissolve,_Dissolve+.17,.83+.16*sin(x*26+x*x*19)-d*.20);
                return half4(_CoreColor.rgb*core+_Cyan.rgb*mid*.69+_Halo.rgb*halo,
                             cap*edge*breakMask*_Pulse*_Opacity);
            }
            ENDHLSL
        }
    }
}
