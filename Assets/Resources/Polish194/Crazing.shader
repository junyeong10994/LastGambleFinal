Shader "LastGamble/Crazing194"
{
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+16" "RenderType"="Transparent" }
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
                float2 p=(i.uv-float2(.39,.59))*float2(1.74,1);
                float r=length(p),a=atan2(p.y,p.x);
                float t=_BaseColor.a;
                float noise=sin(49*r+a*3)+.48*sin(133*r+a*7.);
                float ray=abs(sin(8*a+.33*noise+.5*sin(7*a)));
                float ring=abs(frac(6*r+.22*sin(9*a)+.037*noise)-.5);
                float lines=max(1-smoothstep(.027,.097,ray*r),(1-smoothstep(.015,.07,ring))*(1-smoothstep(.15,.47,r)));
                float scan=frac(sin(dot(floor(i.uv*float2(38,86)),float2(23.43,43.84))+floor(t*37))*24334.);
                float flicker=.19*step(.74,scan)*saturate(1-abs(t-.29)*5);
                float hit=saturate(t*6-r*2);
                return half4(lerp(float3(.02,.008,.006),float3(1.52,1.44,1.27),lines+flicker),hit*saturate(.38+lines+flicker));
            }
            ENDHLSL
        }
    }
}
