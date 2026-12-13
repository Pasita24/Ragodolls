Shader "Lumenari/Visual Development/Propagating Lightning"
{
    Properties
    {
        [HDR] _CoreColor ("White Core",Color)=(1.05,1.2,1.28,1)
        [HDR] _Cyan ("Mid Cyan",Color)=(.10,.78,1.03,1)
        [HDR] _Halo ("Outer Blue",Color)=(.033,.19,.52,1)
        _CoreWidth ("Core Width",Range(.02,.45))=.16
        _Opacity ("Opacity",Range(0,1))=.95
        _Pulse ("Pulse",Range(0,1))=1
        [HideInInspector] _Travel ("Travel state",Vector)=(0,.12,.045,0)
        [HideInInspector] _Decay ("Decay state",Vector)=(0,.09,.22,1)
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
            float4 _Travel,_Decay;
            CBUFFER_END
            struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct P {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            P Vert(V i) {P o;o.pos=TransformObjectToHClip(i.pos.xyz);o.uv=i.uv;return o;}
            half4 Frag(P i):SV_Target
            {
                float x=i.uv.x;
                float band=floor(i.uv.y*.5);
                float crosswise=i.uv.y-band*2;
                float reveal=_Travel.x;
                float branchFade=1;
                if(band>0)
                {
                    float packed=band-1;
                    float origin=floor(packed/256)/127;
                    float span=floor(fmod(packed,256)/16)/15;
                    float parent=fmod(packed,16)/15;
                    float available=(_Travel.x-origin)*_Travel.y+_Travel.w;
                    float branchTime=_Travel.z*max(.48,span*3.2);
                    reveal=(available-_Travel.z*parent*3.2)/branchTime;
                    branchFade=1-saturate(_Decay.x/max(.001,_Decay.y*.67));
                }
                float tip=1-smoothstep(reveal-.058,reveal,x);
                half d=abs(crosswise*2-1)/max(.25,_Decay.w);
                half core=1-smoothstep(_CoreWidth*.63,_CoreWidth,d);
                half mid=1-smoothstep(.27,.62,d);
                half halo=pow(saturate(1-d),2.1);
                half cap=smoothstep(0,.04,x)*smoothstep(0,.12,1-x);
                half edge=1-smoothstep(.94,1,d);
                half breakMask=smoothstep(_Dissolve,_Dissolve+.17,.83+.16*sin(x*26+x*x*19)-d*.20);
                return half4(_CoreColor.rgb*core+_Cyan.rgb*mid*.69+_Halo.rgb*halo,
                             cap*edge*breakMask*tip*branchFade*_Opacity*
                             (_Pulse+(band<1?_Decay.z*exp(-pow((x-(1-_Decay.x/max(.001,_Decay.y)))*10,2)):0)));
            }
            ENDHLSL
        }
    }
}
