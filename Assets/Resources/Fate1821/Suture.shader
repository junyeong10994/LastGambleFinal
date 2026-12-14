Shader "LastGamble/Suture"
{
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(float4 position:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.position=TransformObjectToHClip(position.xyz);o.uv=uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float x=i.uv.x,y=i.uv.y*2-1,t=_Time.y;
                float pulse=.5+.5*sin(15*x-4*t+1.1*sin(21*x+t));
                float a=y+.26*sin(14*x-t*3+.55*sin(36*x+t*3));
                float edge=abs(a);
                float mask=saturate(6*x*(1-x))*(1-smoothstep(.72,1.,abs(y)));
                if(_BaseColor.r<.06){
                    float smoke=(.55+.43*sin(t*4.+12.*x+3.*y+sin(45*x-6*t)));
                    float seam=exp(-125*pow(abs(edge-.53-.14*smoke),2));
                    return half4(lerp(_BaseColor.rgb,float3(.65,.52,.78),seam*.84),mask*(.85*exp(-2*a*a)+.62*seam)*(.52+.48*smoke));
                }
                float core=exp(-190*a*a), fog=exp(-4*a*a);
                float split=exp(-118*pow(abs(y-.47*sin(21*x-3*t)),2));
                return half4(_BaseColor.rgb*(.5+core+float3(.0,.07,.04)*core),mask*(.3*fog+.76*core+.26*split)*(.49+.51*pulse));
            }
            ENDHLSL
        }
    }
}
