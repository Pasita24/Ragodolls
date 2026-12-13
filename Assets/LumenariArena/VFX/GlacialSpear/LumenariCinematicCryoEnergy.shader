Shader "Lumenari/VFX/Cinematic Cryo Energy"
{
    Properties
    {
        [HDR] _Tint ("Energy color", Color) = (.18,.79,1,1)
        _Opacity ("Opacity", Range(0,1)) = .65
        _Pulse ("Motion intensity", Range(0,1)) = .5
        _Shred ("Ragged edge", Range(0,1)) = .55
        _Taper ("Pointed ends", Range(0,1)) = .3
        _Speed ("Flow speed", Float) = 9
        _RimPower ("Rim falloff", Range(.2,6)) = 1
        _RimWeight ("Rim weight", Range(0,1)) = .8
        [Enum(Off,0,Back,2)] _Cull ("Cull",Float)=2
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Opacity,_Pulse,_Speed,_RimPower,_RimWeight,_Shred,_Taper;
            CBUFFER_END
            struct V { float4 pos:POSITION; half3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct P { float4 pos:SV_POSITION; half3 n:TEXCOORD0; float3 world:TEXCOORD1; float2 uv:TEXCOORD2; };
            P Vert(V i)
            {
                P o;
                                float flow=i.uv.y*57-_Time.y*_Speed+i.uv.x*19;
                float shred=abs(sin(flow+1.7*sin(flow*1.43+i.uv.x*7)));
                float ripple=(shred-.43)*_Pulse*.28;
                ripple-=smoothstep(.70,1,abs(i.pos.z+.5)*2)*_Taper*.34;
                i.pos.xy*=1+ripple;
                o.world=TransformObjectToWorld(i.pos.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(i.n);
                o.uv=i.uv;
                return o;
            }
            half4 Frag(P i):SV_Target
            {
                half n=abs(dot(normalize(i.n),GetWorldSpaceNormalizeViewDir(i.world)));
                half rim=pow(saturate(1-n),_RimPower);
                half flow=.68+.18*sin(i.uv.y*75-_Time.y*_Speed+i.uv.x*37)
                        +.14*sin(i.uv.y*134-_Time.y*_Speed*1.6+i.uv.x*61);
                                half shear=smoothstep(.10,.75,flow);
                half contour=lerp(1,lerp(.18,1,shear),_Shred);
                return half4(_Tint.rgb,_Tint.a*_Opacity*lerp(1,flow,_Pulse)*contour*lerp(1,.16+rim*.84,_RimWeight));
            }
            ENDHLSL
        }
    }
}
