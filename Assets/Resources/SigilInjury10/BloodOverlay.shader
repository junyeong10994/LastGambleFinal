Shader "LastGamble/Phase10/Blood Overlay"
{
    Properties
    {
        _Mask ("Damage layers", 2D) = "black" {}
        _Coverage ("Layer opacity", Vector) = (1,0,0,0)
        _Tint ("Tint", Color) = (.28,.042,.029,1)
        _Healing ("Healing pulse", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-12" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Mask);
            SAMPLER(sampler_Mask);
            CBUFFER_START(UnityPerMaterial)
            half4 _Coverage;
            half4 _Tint;
            half _Healing;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half tone : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings result;
                result.positionCS = TransformObjectToHClip(v.positionOS);
                result.uv = v.uv;
                half3 n = TransformObjectToWorldNormal(v.normalOS);
                result.tone = .55 + .45 * saturate(dot(n, half3(.17,.84,-.51)));
                return result;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 layers = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uv) * _Coverage;
                half alpha = saturate(max(max(layers.r,layers.g),max(layers.b,layers.a))) * _Tint.a;
                clip(alpha - .018);
                half3 tint = lerp(_Tint.rgb, half3(.47,.17,.048), .38 * _Healing);
                return half4(tint * i.tone,alpha);
            }
            ENDHLSL
        }
    }
}
