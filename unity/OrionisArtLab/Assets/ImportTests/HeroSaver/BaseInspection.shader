Shader "Orionis/ImportTests/BaseInspection"
{
 Properties { _Mode("Mode",Float)=0 _Cells("Checker cells",Float)=12 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Back ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Mode;float _Cells;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR; };
   struct Varyings { float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float2 uv:TEXCOORD1;half4 color:COLOR; };
   Varyings vert(Attributes input){Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.normalWS=TransformObjectToWorldNormal(input.normalOS);output.uv=input.uv;output.color=input.color;return output;}
   half4 frag(Varyings input):SV_Target
   {
    float shade=.72+.28*saturate(dot(normalize(input.normalWS),normalize(float3(.3,.7,.6))));
    float cell=fmod(floor(input.uv.x*_Cells)+floor(input.uv.y*_Cells),2);half3 checker=lerp(half3(.18,.22,.26),half3(.8,.83,.86),cell);
    return half4((_Mode>.5?input.color.rgb:checker)*shade,1);
   }
   ENDHLSL
  }
 }
}
