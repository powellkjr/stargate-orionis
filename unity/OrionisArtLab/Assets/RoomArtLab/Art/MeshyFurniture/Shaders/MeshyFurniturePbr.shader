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
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"} Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);TEXTURE2D(_MetallicGlossMap);SAMPLER(sampler_MetallicGlossMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST,_Color;float _Metallic,_GlossMapScale,_BumpScale;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;};
            struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;};
            V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);VertexNormalInputs n=GetVertexNormalInputs(a.normalOS,a.tangentOS);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;o.tangentWS=float4(n.tangentWS,a.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(a.uv,_MainTex);return o;}
            half4 Frag(V i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                half3 tn=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
                half3 normal=normalize(TransformTangentToWorld(tn,half3x3(i.tangentWS.xyz,i.tangentWS.w*cross(i.normalWS,i.tangentWS.xyz),i.normalWS)))*IS_FRONT_VFACE(face,1,-1);
                half4 packed=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,i.uv);
                InputData data=(InputData)0;data.positionWS=i.positionWS;data.normalWS=normal;data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);data.bakedGI=SampleSH(normal);data.shadowMask=1;
                SurfaceData surface=(SurfaceData)0;surface.albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb*_Color.rgb;surface.alpha=1;surface.normalTS=tn;surface.occlusion=1;surface.metallic=packed.r*_Metallic;surface.smoothness=packed.a*_GlossMapScale;
                return UniversalFragmentPBR(data,surface);
            }
            ENDHLSL
        }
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
