Shader "Lumenari/VFX/Stylized Ground Fracture"
{
    Properties
    {
        [HDR] _Edge ("Cold Edge",Color)=(.08,.65,1.4,1)
        _Cavity ("Cavity",Color)=(.007,.025,.050,1)
        _Frost ("Frost rim",Range(0,1))=.36
        _Reveal ("Propagation",Range(0,1))=0
        _Fade ("Dissipation",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-45" "RenderType"="Transparent"}
        Pass
        {
            ZWrite Off
            Cull Off
            Offset -1,-1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Edge,_Cavity;
            half _Reveal,_Fade,_Frost;
            CBUFFER_END
            struct V { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct P { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            P Vert(V i) { P o; o.p=TransformObjectToHClip(i.p.xyz); o.uv=i.uv; return o; }
            half4 Frag(P i):SV_Target
            {
                half profile=abs(i.uv.y*2-1);
                half fracture=sin(i.uv.x*107+sin(i.uv.x*63)*2)*.115;
                half reveal=1-smoothstep(_Reveal-.09,_Reveal,i.uv.x+fracture*.18);
                half cavity=smoothstep(.46,.72,profile+fracture);
                half lip=smoothstep(.37,.65,profile+fracture)*(1-smoothstep(.78,1,profile));
                half heat=.45+.55*pow(.5+.5*sin(i.uv.x*64+_Time.y*4),2);
                half3 color=lerp(_Cavity.rgb,_Edge.rgb*.32,cavity)+_Edge.rgb*lip*heat*(1-_Fade);
                half frost=smoothstep(.56,.72,profile+fracture)*(1-smoothstep(.80,.96,profile))*_Frost;
                color=lerp(color,half3(.55,.68,.76),frost*(.55+.45*heat));
                return half4(color,(1-smoothstep(.82,1,profile))*reveal*(1-_Fade));
            }
            ENDHLSL
        }
    }
}
