Shader "LastGamble/StagePulse"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
  Pass
  {
   Blend One OneMinusSrcAlpha
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Life;
   struct A {float3 pos: POSITION; float2 uv:TEXCOORD0;};
   struct V {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(A v) {
      V o; o.p=TransformObjectToHClip(v.pos);o.uv=v.uv*2-1;return o;
   }
   half4 frag(V i):SV_Target
   {
      float2 q=i.uv;
      float r=length(q);
      float a=atan2(q.y,q.x+.00001);
      float t=_Life;
      float twist=a+.15*sin(14*r+t)+.09*cos(9*a+3*t);
      float tongue=saturate(.29+.19*cos(5*twist+3.1*t)+.18*sin(3*a-1.8*t)+.14*sin(13*twist+4*t)
                            +.08*cos(38*a+8*r)+.04*sin(51*a+13*r));
      float edge=.215+.69*tongue+.035*sin(23*a+6*r+2*t);
      float f=r/max(.07,edge);
      float opacity=1-smoothstep(.42,1,t);
      float flame=1-smoothstep(.37,1.04,f);
      float halo=exp(-5.6*r*r)*(1-smoothstep(.65,1,r));
      float3 hue=lerp(float3(1,.135,.008),float3(1.45,1.17,.65),1-smoothstep(.20,.85,f));
      float3 light=hue*flame+float3(1,.27,.015)*halo*.32;
      return half4(light*opacity,saturate(flame+halo*.21)*opacity);
   }
   ENDHLSL
  }
 }
}