Shader "LastGamble/SigilEyelids"
{
    Properties
    {
        [PerRendererData] _MainTex ("Scene", 2D) = "black" {}
        _Opening("Opening",Float)=0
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
            float _Opening, _Softness;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Pixel Vert(Vertex v) { Pixel o; o.pos=TransformObjectToHClip(v.pos.xyz); o.uv=v.uv; return o; }
            half4 Frag(Pixel i):SV_Target
            {
                float2 p=i.uv*2-1;
                float y=p.y+.048*p.x*p.x;
                float edge=abs(y)+.25*p.x*p.x;
                float aperture=1.64*_Opening-.15;
                float mask=1-smoothstep(aperture-.09,aperture+.12,edge);
                if(mask<=0) return half4(0,0,0,1);
                half3 scene=0;
                // Small separable Gaussian kernel evaluated on the existing low-res feed.
                [unroll] for(int u=-2;u<=2;u++)
                [unroll] for(int v=-2;v<=2;v++)
                {
                    float2 offset=float2(u,v)*_MainTex_TexelSize.xy*(4.4*_Softness);
                    scene+=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+offset).rgb *
                        ((3-abs(u))*(3-abs(v)) / 81.0);
                }
                return half4(scene*mask,1);
            }
            ENDHLSL
        }
    }
}
