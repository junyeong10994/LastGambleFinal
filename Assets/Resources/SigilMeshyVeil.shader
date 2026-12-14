Shader "Last Gamble/Sigil Meshy Veil"
{
    Properties
    {
        _BaseMap("Base map",2D) = "white" {}
        _BaseColor("Base color",Color) = (1,1,1,1)
        _BumpMap("Normal map",2D) = "bump" {}
        _BumpScale("Normal scale",Float) = 1
        _MetallicGlossMap("Metallic map",2D) = "white" {}
        _Metallic("Metallic",Range(0,1)) = 0
        _Smoothness("Smoothness",Range(0,1)) = .5
        _Veil("Obscuration",Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment VeiledFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            float _Veil;

            float Cell(float3 p)
            {
                p = frac(.1031 * p);
                p += dot(p,p.yzx + 33.33);
                return frac((p.x+p.y)*p.z);
            }

            float SoftNoise(float3 p)
            {
                float3 i = floor(p), t = frac(p);
                t = t*t*(3-2*t);
                float a = lerp(Cell(i),Cell(i+float3(1,0,0)),t.x);
                float b = lerp(Cell(i+float3(0,1,0)),Cell(i+float3(1,1,0)),t.x);
                float c = lerp(Cell(i+float3(0,0,1)),Cell(i+float3(1,0,1)),t.x);
                float d = lerp(Cell(i+float3(0,1,1)),Cell(i+float3(1,1,1)),t.x);
                return lerp(lerp(a,b,t.y),lerp(c,d,t.y),t.z);
            }

            half4 VeiledFragment(Varyings input) : SV_Target
            {
                float3 p = TransformWorldToObject(input.positionWS);
                float field = .58*SoftNoise(p*34) + .27*SoftNoise(p*83) + .095;
                float threshold = field - _Veil;
                clip(threshold);
                half4 color;
                LitPassFragment(input,color);
                color.rgb *= lerp(.17,1,smoothstep(0,.105,threshold));
                return color;
            }
            ENDHLSL
        }
    }
}
