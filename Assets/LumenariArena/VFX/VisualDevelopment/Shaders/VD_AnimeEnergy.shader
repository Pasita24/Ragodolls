Shader "Lumenari/Visual Development/Anime Energy"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color",Color)=(1.03,1.22,1.32,1)
        [HDR] _SecondaryColor ("Secondary Color",Color)=(.10,.68,.93,1)
        [HDR] _EdgeColor ("Edge Color",Color)=(.023,.19,.51,1)
        _CoreIntensity ("Core Intensity",Range(0,2))=.94
        _EdgeIntensity ("Edge Intensity",Range(0,2))=.69
        _Mask ("Brush R Body G Core B Edge",2D)="white" {}
        _Flow ("Longitudinal Flow",2D)="gray" {}
        _FlowSpeed ("Flow Speed",Float)=1.35
        _NoiseStrength ("Noise Strength",Range(0,.16))=.029
        _NoiseScale ("Noise Scale",Float)=2.7
        _MaskThreshold ("Mask Threshold",Range(0,1))=.23
        _Softness ("Edge Softness",Range(.01,.6))=.19
        _Tiling ("Flow Tiling",Vector)=(2.5,1.3,0,0)
        _Opacity ("Opacity",Range(0,1))=.91
        _Dissolve ("Dissolve",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Mask);SAMPLER(sampler_Mask);
            TEXTURE2D(_Flow);SAMPLER(sampler_Flow);
            CBUFFER_START(UnityPerMaterial)
            half4 _CoreColor,_SecondaryColor,_EdgeColor;
            float4 _Tiling;
            half _CoreIntensity,_EdgeIntensity,_FlowSpeed,_NoiseStrength,_NoiseScale,_MaskThreshold,_Softness,_Opacity,_Dissolve;
            CBUFFER_END
            struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct P {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            P Vert(V i)
            {
                P o;
                o.pos=TransformObjectToHClip(i.pos.xyz);
                o.uv=i.uv;
                return o;
            }
            half4 Frag(P i):SV_Target
            {
                float t=_Time.y*_FlowSpeed;
                float2 uv=i.uv;
                half3 stream=SAMPLE_TEXTURE2D(_Flow,sampler_Flow,uv*_Tiling.xy-float2(t,0)).rgb;
                half noise=SAMPLE_TEXTURE2D(_Flow,sampler_Flow,uv*_NoiseScale+float2(-t*.65,t*.08)).b;
                float2 inkUV=uv+float2((noise-.5)*_NoiseStrength*.49,(stream.r-.5)*_NoiseStrength);
                half3 ink=SAMPLE_TEXTURE2D(_Mask,sampler_Mask,saturate(inkUV)).rgb;
                half density=ink.r*(.74+.26*stream.r);
                half cut=smoothstep(_MaskThreshold+_Dissolve*(.62+.2*noise),
                    _MaskThreshold+_Softness+_Dissolve*(.62+.2*noise),density);
                half sharp=pow(saturate(ink.g),.92)*(.49+.51*stream.g);
                half core=saturate(sharp*1.52)*(.66+.34*uv.x);
                half edge=saturate(ink.b+.22*(1-ink.g))*(.58+.42*noise);
                half3 color=_SecondaryColor.rgb*(.51+.59*stream.r)
                    +_CoreColor.rgb*core*_CoreIntensity+_EdgeColor.rgb*edge*_EdgeIntensity;
                return half4(color,cut*_Opacity);
            }
            ENDHLSL
        }
    }
}
