Shader "LastGamble/Cinders"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            Pixel Vert(Vertex i)
            {
                Pixel o;
                o.pos=TransformObjectToHClip(i.pos.xyz);
                o.uv=2*i.uv-1;
                o.tint=i.tint;
                return o;
            }
            half4 Frag(Pixel i):SV_Target
            {
                float2 p=i.uv;
                float2 bend=sin(p.yx*5.7+sin(p.xy*3.6));
                float2 q=p+.11*bend;
                float density=exp(-4.4*dot(q,q))*(1-smoothstep(.54,.98,dot(p,p)));
                density*=.84+.16*sin(12*q.x+3*bend.x)*cos(11*q.y+2*bend.y);
                if(i.tint.r>.82){
                    float core=exp(-6.*dot(p,p));
                    float glint=exp(-12.*abs(p.x)-2.*abs(p.y))+exp(-24.*abs(p.y)-4.*abs(p.x));
                    return half4(float3(2.65,1.41,.55)+core*.94,saturate(1.7*core+glint)*i.tint.a);
                }
                float rim=exp(-32.*pow(abs(length(q)-.45),2.));
                return half4(i.tint.rgb+float3(.25,.22,.25)*rim,i.tint.a*saturate(1.3*density+.16*rim));
            }
            ENDHLSL
        }
    }
}
