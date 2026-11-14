Shader "Orionis/Character Color Regions"
{
    Properties
    {
        _BaseMap("Source colors",2D)="white"{}
        _BaseColor("Source multiplier",Color)=(1,1,1,1)
        _SkinMask("Skin region",2D)="black"{}
        _SkinReference("Original skin reference",Color)=(.8,.55,.32,1)
        _SkinColor("Skin tone",Color)=(.8,.55,.32,1)
        _HairMask("Painted native hair",2D)="black"{}
        _HairReference("Original painted hair",Color)=(.4,.27,.15,1)
        _HairColor("Hair tone",Color)=(.4,.27,.15,1)
        _ApplyHair("Replace painted hair",Float)=0
        _ApplySkin("Replace skin tone",Float)=0
        _DebugSkin("Inspect skin region",Float)=0
        _ClothingTint("Clothing or headgear tint",Color)=(1,1,1,1)
        _BumpMap("Source normals",2D)="bump"{}
        _BumpScale("Normal strength",Float)=1
        _MetallicGlossMap("Source metallic/smoothness",2D)="white"{}
        _UseMetallicMap("Use metallic map",Float)=0
        _Metallic("Metallic",Range(0,1))=0
        _Smoothness("Smoothness",Range(0,1))=.15
        _SourceLit("Source uses lighting",Float)=1
        _Cull("Cull",Float)=0
        _Cutoff("Cutoff",Float)=.5
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
        Pass
        {
            Name "CharacterRegions"
            Tags {"LightMode"="UniversalForward"}
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_SkinMask); SAMPLER(sampler_SkinMask);
            TEXTURE2D(_HairMask); SAMPLER(sampler_HairMask);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST,_BaseColor,_SkinReference,_SkinColor,_ClothingTint,_HairReference,_HairColor;
                float _ApplySkin,_DebugSkin,_BumpScale,_UseMetallicMap,_Metallic,_Smoothness,_SourceLit,_Cull,_Cutoff,_ApplyHair;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;float gate:TEXCOORD4;};
            Varyings Vert(Attributes input)
            {
                Varyings output;VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs n=GetVertexNormalInputs(input.normalOS,input.tangentOS);
                output.positionCS=p.positionCS;output.positionWS=p.positionWS;output.normalWS=n.normalWS;
                output.tangentWS=float4(n.tangentWS,input.tangentOS.w*GetOddNegativeScale());output.uv=TRANSFORM_TEX(input.uv,_BaseMap);output.gate=input.color.r;return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                half3 original=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb*_BaseColor.rgb;
                half skin=saturate(SAMPLE_TEXTURE2D(_SkinMask,sampler_SkinMask,input.uv).r*input.gate);
                if(_DebugSkin>.5)return half4(skin,skin,skin,1);
                half shade=clamp(dot(original,half3(.2126,.7152,.0722))/max(.015,dot(_SkinReference.rgb,half3(.2126,.7152,.0722))),.18,1.08);
                half3 skinColor=lerp(original,_SkinColor.rgb*shade,_ApplySkin);
                half3 albedo=lerp(original*_ClothingTint.rgb,skinColor,skin);
                half hair=SAMPLE_TEXTURE2D(_HairMask,sampler_HairMask,input.uv).r*_ApplyHair;
                half hairShade=clamp(dot(original,half3(.2126,.7152,.0722))/max(.005,dot(_HairReference.rgb,half3(.2126,.7152,.0722))),.16,1.2);
                albedo=lerp(albedo,_HairColor.rgb*hairShade,hair);
                if(_SourceLit<.5)return half4(albedo,1);
                half3 tangentNormal=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,input.uv),_BumpScale);
                half3 bitangent=input.tangentWS.w*cross(input.normalWS,input.tangentWS.xyz);
                half3 normal=NormalizeNormalPerPixel(TransformTangentToWorld(tangentNormal,half3x3(input.tangentWS.xyz,bitangent,input.normalWS)));
                InputData data=(InputData)0;data.positionWS=input.positionWS;data.normalWS=normal;data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.shadowCoord=TransformWorldToShadowCoord(input.positionWS);data.bakedGI=SampleSH(normal);data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);data.shadowMask=half4(1,1,1,1);
                half4 packed=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,input.uv);
                SurfaceData surface=(SurfaceData)0;surface.albedo=albedo;surface.alpha=1;surface.normalTS=tangentNormal;surface.occlusion=1;
                surface.metallic=lerp(_Metallic,packed.r*_Metallic,_UseMetallicMap)*(1-skin);
                surface.smoothness=lerp(lerp(_Smoothness,packed.a*_Smoothness,_UseMetallicMap),.15,skin);
                half4 lit=UniversalFragmentPBR(data,surface);
                // Painted skin already contains shading. Keep the requested tone
                // readable under bright preview/game lighting without metallic glare.
                half skinLight=.55+.45*saturate(dot(normal,GetMainLight().direction));
                lit.rgb=lerp(lit.rgb,skinColor*skinLight,skin*_ApplySkin);
                return lit;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
