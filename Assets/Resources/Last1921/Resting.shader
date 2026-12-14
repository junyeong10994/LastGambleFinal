Shader "LastGamble/Resting" {
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _Face;
   float _Beat;
   struct V { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; };
   V vert(float4 obj:POSITION) {
     V o;
     float3 w=TransformObjectToWorld(obj.xyz);
     o.pos=TransformWorldToHClip(w);
     float3 d=w-_Face.xyz;
     o.xy=float2(dot(d,float3(.814,0,.581))/.293,d.y/.166);
     return o;
   }
   float peak(float v,float a,float w) { float t=(v-a)/w; return exp(-t*t); }
   half4 frag(V f):SV_Target {
     float x=frac(f.xy.x*2.68-_Beat+.5);
     float y=.04*peak(x,.18,.05)-.082*peak(x,.34,.034)+.25*peak(x,.40,.035)-.115*peak(x,.465,.035)+.053*peak(x,.66,.071);
     float d=abs(f.xy.y-y);
     float2 grid=abs(frac(f.xy*float2(12,7))-.5);
     float ink=1-smoothstep(.008,.021+min(.105,fwidth(f.xy.y-y)*.64),d);
     float glow=exp(-21*d)*.26;
     return half4(float3(.009,.022,.021)+.009*step(.46,max(grid.x,grid.y))+float3(.18,.92,.48)*(ink+glow),1);
   }
   ENDHLSL
  }
 }
}