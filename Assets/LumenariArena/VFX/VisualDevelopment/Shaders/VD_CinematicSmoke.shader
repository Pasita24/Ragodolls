Shader "Lumenari/Visual Development/Cinematic Smoke"
{
    Properties
    {
        _Atlas ("Density R Lit Cavities G Eddies B",2D)="black" {}
        _Shadow ("Dark Density",Color)=(.028,.045,.074,1)
        _Lit ("Light Scattering",Color)=(.22,.34,.44,1)
        [HDR] _Energy ("Interior Cyan",Color)=(.13,.55,.77,1)
        _Interior ("Interior Light",Range(0,3))=1.3
        _Density ("Density",Range(.1,3))=1.52
        _Edge ("Edge Softness",Range(.01,.8))=.21
        _Dissolve ("Dissolve",Range(0,1))=.06
        _Opacity ("Opacity",Range(0,1))=.92
        _SoftDistance ("Opaque Depth Feather",Range(0,3))=.86
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_particles
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
            CBUFFER_START(UnityPerMaterial)
            half4 _Shadow,_Lit,_Energy;
            half _Interior,_Density,_Edge,_Dissolve,_Opacity,_SoftDistance;
            CBUFFER_END
            struct V {float4 pos:POSITION;float4 uv:TEXCOORD0;float blend:TEXCOORD1;half4 color:COLOR;};
            struct P {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float blend:TEXCOORD1;float eye:TEXCOORD2;half4 color:COLOR;};
            P Vert(V i)
            {
                P o;
                float3 world=TransformObjectToWorld(i.pos.xyz);
                o.pos=TransformWorldToHClip(world);o.uv=i.uv;
                o.eye=-TransformWorldToView(world).z;
                o.blend=i.blend;o.color=i.color;
                return o;
            }
            half4 Frag(P i):SV_Target
            {
                half3 m=lerp(SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.uv.xy).rgb,
                    SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.uv.zw).rgb,saturate(i.blend));
                half shimmer=.54+.46*sin(_Time.y*.93+m.b*8.1)*sin(_Time.y*1.7+m.g*4.6);
                half density=max(0,m.r-_Dissolve*(1-m.b*.69));
                half opacity=(1-exp(-density*_Density))*smoothstep(0,_Edge,density)*i.color.a*_Opacity;
                if(_SoftDistance>.001)
                {
                    float depth=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
                    float eye=LinearEyeDepth(depth,_ZBufferParams);
                    if(unity_OrthoParams.w>.5)
                    {
                        #if UNITY_REVERSED_Z
                        eye=lerp(_ProjectionParams.z,_ProjectionParams.y,depth);
                        #else
                        eye=lerp(_ProjectionParams.y,_ProjectionParams.z,depth);
                        #endif
                    }
                    if(eye>0)
                        opacity*=saturate((eye-i.eye)/_SoftDistance);
                }
                half3 shade=lerp(_Shadow.rgb,_Lit.rgb,smoothstep(.37,.89,m.b*.60+m.g*.48-density*.15));
                shade+=_Energy.rgb*pow(m.g,1.36)*shimmer*_Interior;
                return half4(shade*i.color.rgb,opacity);
            }
            ENDHLSL
        }
    }
}
