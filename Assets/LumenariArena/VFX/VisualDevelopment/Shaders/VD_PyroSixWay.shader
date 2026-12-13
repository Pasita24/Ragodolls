Shader "Lumenari/Visual Development/Pyro Six Way"
{
    Properties
    {
        [NoScaleOffset] _Positive ("+X +Y +Z / optical coverage",2D)="black" {}
        [NoScaleOffset] _Negative ("-X -Y -Z / mean depth",2D)="black" {}
        _Soot ("Smoke color",Color)=(.28,.27,.25,1)
        _Ambient ("Ambient fill",Range(0,1))=.18
        _KeyGain ("White key gain",Range(0,4))=1.35
        _Density ("Optical density",Range(.1,3))=1.3
        _Opacity ("Opacity",Range(0,1))=1
        _SoftDistance ("Contact feather",Range(0,2))=.16
        [HDR] _Cyan ("Local cyan color",Color)=(.12,.57,.86,1)
        _Interior ("Local cyan gain",Range(0,2))=.4
        _DepthSpan ("Approximate sprite depth",Range(0,4))=1.25
        [HideInInspector] _CyanSource ("World light position and range",Vector)=(0,0,0,0)
        [HideInInspector] _CyanStrength ("Local light intensity",Float)=0
        [HideInInspector] _NativeReference ("URP Six Way reference",Float)=0
        [HideInInspector] _WhiteOverride ("Test direction in view space",Vector)=(0,0,1,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SixWayLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Positive);
            TEXTURE2D(_Negative);
            SAMPLER(sampler_Positive);
            CBUFFER_START(UnityPerMaterial)
            half4 _Soot, _Cyan;
            float4 _CyanSource, _WhiteOverride;
            half _Ambient, _KeyGain, _Density, _Opacity, _SoftDistance, _Interior, _DepthSpan, _CyanStrength, _NativeReference;
            CBUFFER_END

            struct Attributes {float4 position:POSITION; float4 uv:TEXCOORD0; float frame:TEXCOORD1; half4 color:COLOR;};
            struct Varyings
            {
                float4 position:SV_POSITION;
                float4 uv:TEXCOORD0;
                float frame:TEXCOORD1;
                float3 world:TEXCOORD2;
                half4 color:COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world=TransformObjectToWorld(input.position.xyz);
                output.position=TransformWorldToHClip(output.world);
                output.uv=input.uv;
                output.frame=input.frame;
                output.color=input.color;
                return output;
            }

            half Transfer(half3 positive, half3 negative, float3 localDirection)
            {
                half3 squared=localDirection*localDirection;
                return dot(squared,lerp(negative,positive,step(0,localDirection)));
            }

            half4 Frag(Varyings input):SV_Target
            {
                half4 p0=SAMPLE_TEXTURE2D(_Positive,sampler_Positive,input.uv.xy);
                half4 n0=SAMPLE_TEXTURE2D(_Negative,sampler_Positive,input.uv.xy);
                half4 p1=SAMPLE_TEXTURE2D(_Positive,sampler_Positive,input.uv.zw);
                half4 n1=SAMPLE_TEXTURE2D(_Negative,sampler_Positive,input.uv.zw);
                half frame=saturate(input.frame);
                half coverage=lerp(p0.a,p1.a,frame);
                half4 p=lerp(p0*p0.a,p1*p1.a,frame)/max(.001h,coverage);
                half4 n=lerp(n0*p0.a,n1*p1.a,frame)/max(.001h,coverage);
                half alpha=(1-pow(max(.0001h,1-coverage),_Density))*input.color.a*_Opacity;
                if (_SoftDistance>.001h)
                {
                    float scene=SampleSceneDepth(GetNormalizedScreenSpaceUV(input.position));
                    float eye=LinearEyeDepth(scene,_ZBufferParams);
                    if (unity_OrthoParams.w>.5)
                    {
                        #if UNITY_REVERSED_Z
                        eye=lerp(_ProjectionParams.z,_ProjectionParams.y,scene);
                        #else
                        eye=lerp(_ProjectionParams.y,_ProjectionParams.z,scene);
                        #endif
                    }
                    alpha*=saturate((eye+TransformWorldToView(input.world).z)/_SoftDistance);
                }
                Light key=GetMainLight();
                float3 keyDirection=mul((float3x3)UNITY_MATRIX_V,key.direction);
                keyDirection=lerp(keyDirection,_WhiteOverride.xyz,saturate(_WhiteOverride.w));
                half3 keyColor=lerp(key.color,half3(1,1,1),saturate(_WhiteOverride.w));
                half keyResponse=Transfer(p.rgb,n.rgb,keyDirection);
                half3 radiance=_Soot.rgb*(_Ambient+keyResponse*_KeyGain*keyColor);
                if (_NativeReference>.5h)
                {
                    SixWaySurfaceData nativeSurface=(SixWaySurfaceData)0;
                    nativeSurface.rightTopBack=p.rgb;
                    nativeSurface.leftBottomFront=n.rgb;
                    nativeSurface.baseColor=_Soot.rgb;
                    nativeSurface.alpha=alpha;
                    nativeSurface.absorptionRange=1;
                    half3x3 nativeBasis=half3x3(UNITY_MATRIX_V[0].xyz,-UNITY_MATRIX_V[1].xyz,-UNITY_MATRIX_V[2].xyz);
                    radiance=_Soot.rgb*_Ambient+SixWayLightBlend(nativeSurface,key,nativeBasis)*(_KeyGain/PI);
                }
                if (_CyanStrength>.001h)
                {
                    // Shift the shaded position by the mean path depth before targeting the point light.
                    float3 towardCamera=UNITY_MATRIX_V[2].xyz;
                    float3 shadedPosition=input.world+towardCamera*(.43-n.a)*_DepthSpan;
                    float3 delta=_CyanSource.xyz-shadedPosition;
                    float attenuation=saturate(1-length(delta)/max(.01,_CyanSource.w));
                    float3 local=mul((float3x3)UNITY_MATRIX_V,SafeNormalize(delta));
                    half scatter=Transfer(p.rgb,n.rgb,local);
                    radiance+=_Cyan.rgb*(scatter*scatter)*attenuation*attenuation*_CyanStrength*_Interior;
                }
                return half4(radiance*input.color.rgb,alpha);
            }
            ENDHLSL
        }
    }
}

