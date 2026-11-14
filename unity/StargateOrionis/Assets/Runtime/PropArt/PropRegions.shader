Shader "Orionis/Prop Color Regions"
{
    Properties
    {
        _BaseMap("Original color",2D)="white"{}
        _RegionMask("Paint R / Accent G",2D)="black"{}
        _BumpMap("Original normal",2D)="bump"{}
        _MetallicGlossMap("Metallic / smoothness",2D)="white"{}
        _PaintReference("Paint reference",Color)=(.5,.5,.5,1)
        _AccentReference("Accent reference",Color)=(.1,.5,.7,1)
        _PaintColor("Paint",Color)=(1,.3,.1,1)
        _AccentColor("Accent",Color)=(.1,.4,1,1)
        _ApplyPaint("Replace paint",Float)=0
        _ApplyAccent("Replace accent",Float)=0
        _UseMetalMap("Use packed metal map",Float)=0
        _Metallic("Metallic",Range(0,1))=0
        _Smoothness("Smoothness",Range(0,1))=.25
        _DebugMask("Debug mask",Float)=0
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RegionMask);SAMPLER(sampler_RegionMask);
            TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap);SAMPLER(sampler_MetallicGlossMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST,_PaintReference,_AccentReference,_PaintColor,_AccentColor;
            float _ApplyPaint,_ApplyAccent,_UseMetalMap,_Metallic,_Smoothness,_DebugMask;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;};
            struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;};
            V Vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.positionWS=TransformObjectToWorld(i.positionOS.xyz);o.normalWS=TransformObjectToWorldNormal(i.normalOS);o.tangentWS=float4(TransformObjectToWorldDir(i.tangentOS.xyz),i.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(i.uv,_BaseMap);return o;}
            half4 Frag(V i):SV_Target
            {
                half3 original=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half2 mask=SAMPLE_TEXTURE2D(_RegionMask,sampler_RegionMask,i.uv).rg;
                if(_DebugMask>.5)return half4(mask,0,1);
                half value=dot(original,half3(.2126,.7152,.0722));
                half shade=clamp(value/max(.005,dot(_PaintReference.rgb,half3(.2126,.7152,.0722))),.12,1.4);
                half trimShade=clamp(value/max(.005,dot(_AccentReference.rgb,half3(.2126,.7152,.0722))),.12,1.4);
                half3 color=lerp(original,_PaintColor.rgb*shade,mask.r*_ApplyPaint);
                color=lerp(color,_AccentColor.rgb*trimShade,mask.g*_ApplyAccent);
                half4 packed=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,i.uv);
                SurfaceData surface=(SurfaceData)0;surface.albedo=color;surface.alpha=1;surface.occlusion=1;
                surface.metallic=lerp(_Metallic,packed.r,_UseMetalMap);surface.smoothness=lerp(_Smoothness,packed.a,_UseMetalMap);
                surface.normalTS=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));
                InputData data=(InputData)0;data.positionWS=i.positionWS;
                half3 normal=normalize(i.normalWS),tangent=normalize(i.tangentWS.xyz);
                data.normalWS=normalize(TransformTangentToWorld(surface.normalTS,half3x3(tangent,cross(normal,tangent)*i.tangentWS.w,normal)));
                data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);data.shadowCoord=TransformWorldToShadowCoord(i.positionWS);data.bakedGI=SampleSH(data.normalWS);data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                return UniversalFragmentPBR(data,surface);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    SubShader
    {
        Tags {"RenderType"="Opaque"} Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow finalcolor:DebugColor
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _BaseMap,_RegionMask,_BumpMap,_MetallicGlossMap;
        float4 _PaintReference,_AccentReference,_PaintColor,_AccentColor;
        float _ApplyPaint,_ApplyAccent,_UseMetalMap,_Metallic,_Smoothness,_DebugMask;
        struct Input {float2 uv_BaseMap;};
        void DebugColor(Input i, SurfaceOutputStandard o, inout fixed4 color){if(_DebugMask>.5)color=fixed4(tex2D(_RegionMask,i.uv_BaseMap).rg,0,1);}
        void surf(Input i,inout SurfaceOutputStandard o){
            fixed3 source=tex2D(_BaseMap,i.uv_BaseMap).rgb;fixed2 mask=tex2D(_RegionMask,i.uv_BaseMap).rg;
            float value=dot(source,float3(.2126,.7152,.0722));
            o.Albedo=lerp(source,_PaintColor.rgb*clamp(value/max(.005,dot(_PaintReference.rgb,float3(.2126,.7152,.0722))),.12,1.4),mask.r*_ApplyPaint);
            o.Albedo=lerp(o.Albedo,_AccentColor.rgb*clamp(value/max(.005,dot(_AccentReference.rgb,float3(.2126,.7152,.0722))),.12,1.4),mask.g*_ApplyAccent);
            if(_DebugMask>.5){o.Albedo=0;o.Emission=float3(mask,0);}
            fixed4 packed=tex2D(_MetallicGlossMap,i.uv_BaseMap);o.Metallic=lerp(_Metallic,packed.r,_UseMetalMap);o.Smoothness=lerp(_Smoothness,packed.a,_UseMetalMap);o.Normal=UnpackNormal(tex2D(_BumpMap,i.uv_BaseMap));o.Occlusion=1;o.Alpha=1;
        }
        ENDCG
    }
}
