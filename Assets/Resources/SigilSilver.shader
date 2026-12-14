Shader "Last Gamble/Phase 17.3/Silver Surface"
{
    Properties
    {
        _Ink ("Surface tone", Color) = (0.55, 0.56, 0.58, 1)
        _Finish ("Polish", Range(0,1)) = 0.64
        _Veil ("Obscuration", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Silver"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Ink;
            half _Finish;
            half _Veil;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 pointWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 pointOS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings result;
                result.pointWS = TransformObjectToWorld(input.positionOS);
                result.positionCS = TransformWorldToHClip(result.pointWS);
                result.normalWS = TransformObjectToWorldNormal(input.normalOS);
                result.pointOS = input.positionOS;
                return result;
            }

            float Hash(float3 x)
            {
                x = frac(x * .1031);
                x += dot(x, x.yzx + 33.33);
                return frac((x.x+x.y)*x.z);
            }

            float SoftNoise(float3 p)
            {
                float3 i=floor(p);
                float3 f=frac(p);
                f=f*f*(3.0-2.0*f);
                float a=lerp(Hash(i),Hash(i+float3(1,0,0)),f.x);
                float b=lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x);
                float c=lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x);
                float d=lerp(Hash(i+float3(0,1,1)),Hash(i+1.0),f.x);
                return lerp(lerp(a,b,f.y),lerp(c,d,f.y),f.z);
            }

            half3 Shade(Light light,half3 n,half3 v,half3 surface)
            {
                half visibility = light.distanceAttenuation * light.shadowAttenuation;
                half facing = saturate(dot(n,light.direction));
                half3 h = normalize(light.direction + v);
                half shine = pow(saturate(dot(n,h)),lerp(13.0,52.0,_Finish)) * _Finish;
                return (surface * facing * .65 + shine * .62) * light.color * visibility;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.pointOS;
                float pattern = SoftNoise(p * 33.0) * .54 + SoftNoise(p * 98.0) * .22 + .12;
                half edge = 1;
                if (_Veil > .001)
                {
                    float threshold = pattern - _Veil;
                    clip(threshold);
                    edge = smoothstep(0,.12,threshold);
                }

                half3 n = normalize(input.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(input.pointWS);
                float grit = Hash(floor(p * float3(640,1150,1200))) * .09;
                float wear = SoftNoise(p * float3(100,430,47)) * .1;
                half3 pigment = _Ink.rgb * (.90 + grit + wear);
                half3 color = pigment * (max(SampleSH(n),lerp(half3(.15,.16,.18),half3(.42,.45,.50),_Finish)));
                color += Shade(GetMainLight(TransformWorldToShadowCoord(input.pointWS)),n,v,pigment);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    uint count = GetAdditionalLightsCount();
                    for (uint i = 0; i < count; ++i)
                        color += Shade(GetAdditionalLight(i,input.pointWS),n,v,pigment);
                #endif
                color += pigment * pow(1.0-saturate(dot(n,v)),2.4) * .26 * _Finish;
                return half4(color * lerp(.11,1.,edge),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}

