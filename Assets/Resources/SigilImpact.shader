Shader "LastGamble/SigilImpact"
{
    Properties
    {
        [PerRendererData] _MainTex ("Scene", 2D) = "black" {}
        _Softness("Focus",Float)=1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float _Softness;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Pixel Vert(Vertex v) { Pixel o; o.pos=TransformObjectToHClip(v.pos.xyz); o.uv=v.uv; return o; }
            half4 Frag(Pixel i):SV_Target
            {
                float2 p=i.uv*2-1;
                float rim=smoothstep(.18,1.25,dot(p,p));
                float mask=1-.34*rim*_Softness;
                float spread=(2.45+2.25*rim)*_Softness;
                half3 scene=0;
                // Weighted focus kernel evaluated on the existing low-res feed.
                [unroll] for(int u=-2;u<=2;u++)
                [unroll] for(int v=-2;v<=2;v++)
                {
                    float2 offset=float2(u,v)*_MainTex_TexelSize.xy*spread;
                    scene+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+offset).rgb *
                        ((3-abs(u))*(3-abs(v)) / 81.0);
                }
                return half4(scene*mask,1);
            }
            ENDHLSL
        }
    }
}
