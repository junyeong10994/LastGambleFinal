Shader "Last Gamble/Ash Surface"
{
    Properties
    {
        [HideInInspector] _SpectralEdge("Spectral edge",Float) = 0
        _BaseMap("Base map",2D) = "white" {}
        _BaseColor("Base color",Color) = (1,1,1,1)
        _BumpMap("Normal map",2D) = "bump" {}
        _BumpScale("Normal scale",Float) = 1
        _MetallicGlossMap("Metallic map",2D) = "white" {}
        _Metallic("Metallic",Range(0,1)) = 0
        _Smoothness("Smoothness",Range(0,1)) = .5
        _SpecColor("Specular color",Color) = (.2,.2,.2,1)
        _SpecGlossMap("Specular map",2D) = "white" {}
        _OcclusionMap("Occlusion map",2D) = "white" {}
        _OcclusionStrength("Occlusion",Range(0,1)) = 1
        _EmissionMap("Emission map",2D) = "white" {}
        _EmissionColor("Emission color",Color) = (0,0,0,0)
        _Cutoff("Alpha cutoff",Range(0,1)) = .5
        _Surface("Surface",Float) = 0
        _Cull("Cull",Float) = 2
        _ZWrite("ZWrite",Float) = 1
        _SrcBlend("Source blend",Float) = 1
        _DstBlend("Destination blend",Float) = 0
    }
    HLSLINCLUDE
    float4 _AshOrigin;
    float4 _AshAxis;
    float _AshCut;
    float _SpectralEdge;

    // SigilAshEffect.Field evaluates this same wave for each mesh sample.
    float AshBoundary(float3 positionWS)
    {
        float3 p = positionWS - _AshOrigin.xyz;
        float grain = .065 * sin(dot(p,float3(94,37,117)))
            + .031 * sin(dot(p,float3(231,-124,-188)))
            + .013 * sin(dot(p,float3(-517,233,361)));
        return .5 + .74 * dot(p,_AshAxis.xyz) + grain - _AshCut;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment AshFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _SPECULAR_SETUP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 AshFragment(Varyings input) : SV_Target
            {
                float threshold = AshBoundary(input.positionWS);
                clip(threshold);
                half4 color;
                LitPassFragment(input,color);
                color.rgb *= lerp(.65,1,smoothstep(0,.043,threshold));
                color.rgb += half3(.12,.14,.16)*_SpectralEdge*(1-smoothstep(0,.037,threshold));
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowInput
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            ShadowVaryings ShadowVertex(ShadowInput input)
            {
                ShadowVaryings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 direction = normalize(_LightPosition - output.positionWS);
                #else
                    float3 direction = _LightDirection;
                #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS,normalWS,direction)));
                output.uv = TRANSFORM_TEX(input.uv,_BaseMap);
                return output;
            }

            half4 ShadowFragment(ShadowVaryings input) : SV_Target
            {
                clip(AshBoundary(input.positionWS));
                #if _ALPHATEST_ON
                    Alpha(SampleAlbedoAlpha(input.uv,TEXTURE2D_ARGS(_BaseMap,sampler_BaseMap)).a,_BaseColor,_Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}