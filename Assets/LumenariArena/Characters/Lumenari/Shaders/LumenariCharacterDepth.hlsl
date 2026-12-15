float3 _LightDirection, _LightPosition;

struct DepthAttributes
{
    float4 position : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
};

struct DepthVaryings
{
    float4 position : SV_POSITION;
    float3 local : TEXCOORD0;
    float2 uv : TEXCOORD1;
};

DepthVaryings DepthVertex(DepthAttributes input)
{
    DepthVaryings output;
    output.local = input.position.xyz;
    output.uv = TRANSFORM_TEX(input.uv,_BaseMap);
#ifdef LUMENARI_SHADOW
    float3 world = TransformObjectToWorld(output.local);
    float3 light = _LightDirection;
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        light = normalize(_LightPosition - world);
    #endif
    output.position = TransformWorldToHClip(ApplyShadowBias(world,TransformObjectToWorldNormal(input.normal),light));
    output.position = ApplyShadowClamping(output.position);
#else
    output.position = TransformObjectToHClip(output.local);
#endif
    return output;
}

half4 DepthFragment(DepthVaryings input) : SV_Target
{
    Erosion(input.local,input.uv);
    if (_EyeMap < .5h)
        clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).a - _Cutoff);
    return input.position.z;
}
