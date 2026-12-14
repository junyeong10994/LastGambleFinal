Shader "Last Gamble/Phase 17.3/Shadow Veil"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 x) { return frac(sin(dot(x,float2(92.13,17.71))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 a = floor(p);
                float2 s = frac(p); s = s*s*(3.-2.*s);
                return lerp(lerp(Hash(a),Hash(a+float2(1,0)),s.x),
                            lerp(Hash(a+float2(0,1)),Hash(a+float2(1,1)),s.x),s.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float2 scroll = float2(_Time.y*.89,-_Time.y*.72);
                float curl = Noise(p*3.4+scroll);
                float grain = Noise(p*8.1-scroll*.66);
                float depth = length(float2(p.x,p.y*1.19)) + (curl-.48)*.40 + (grain-.50)*.12;
                float alpha = (1.-smoothstep(.08,.97,depth))*(.51+.58*curl);
                half3 charcoal = input.color.rgb * (.13 + smoothstep(.24,.86,depth)*.81);
                return half4(charcoal,saturate(alpha)*input.color.a);
            }
            ENDHLSL
        }
    }
}

