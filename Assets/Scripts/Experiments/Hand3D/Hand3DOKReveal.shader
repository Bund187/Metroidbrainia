Shader "Hidden/Metroidbrainia/Hand3DOKReveal"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _OKCenter;
        float4 _OKBasis;
        ENDHLSL
        Pass
        {
            Name "CopyWorldDepth"
            ZTest Always ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment CopyDepth
            float CopyDepth(Varyings input) : SV_Depth
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, 0).r;
            }
            ENDHLSL
        }
        Pass
        {
            Name "CompositeAperture"
            ZTest Always ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Composite
            half4 Composite(Varyings input) : SV_Target
            {
                float2 d = input.texcoord - _OKCenter.xy;
                float determinant = _OKBasis.x * _OKBasis.w - _OKBasis.y * _OKBasis.z;
                float2 ellipse = float2(d.x * _OKBasis.w - d.y * _OKBasis.z,
                    _OKBasis.x * d.y - _OKBasis.y * d.x) / determinant;
                clip(1.0 - dot(ellipse, ellipse));
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
            }
            ENDHLSL
        }
    }
}