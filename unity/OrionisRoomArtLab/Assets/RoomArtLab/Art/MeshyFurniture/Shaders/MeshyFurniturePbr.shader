Shader "Orionis/Art/Meshy Furniture PBR"
{
    Properties
    {
        _Color ("Base color", Color) = (1,1,1,1)
        _MainTex ("Original base color", 2D) = "white" {}
        _MetallicGlossMap ("Metallic R / Smoothness A", 2D) = "white" {}
        _BumpMap ("Original tangent normal", 2D) = "bump" {}
        _Metallic ("Metallic scale", Range(0,1)) = 1
        _GlossMapScale ("Smoothness scale", Range(0,1)) = 1
        _BumpScale ("Normal scale", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        // Source glTF explicitly uses doubleSided=true, alphaMode=OPAQUE.
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _MetallicGlossMap, _BumpMap;
        fixed4 _Color;
        half _Metallic, _GlossMapScale, _BumpScale;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input input, inout SurfaceOutputStandard output)
        {
            fixed4 color = tex2D(_MainTex, input.uv_MainTex) * _Color;
            fixed4 packed = tex2D(_MetallicGlossMap, input.uv_MainTex);
            output.Albedo = color.rgb;
            output.Metallic = packed.r * _Metallic;
            output.Smoothness = packed.a * _GlossMapScale;
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, input.uv_MainTex), _BumpScale) * (input.facing >= 0 ? 1 : -1);
            output.Occlusion = 1;
            output.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
