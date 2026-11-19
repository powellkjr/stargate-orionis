Shader "Orionis/Accessory Hair Color"
{
    Properties
    {
        _BaseMap("Original atlas",2D)="white"{}
        _HairMask("Hair only",2D)="white"{}
        _HairReference("Original hair reference",Color)=(.35,.23,.15,1)
        _HairColor("Hair color",Color)=(.35,.23,.15,1)
        _ApplyHair("Replace hair color",Float)=0
        _DebugHair("Show mask",Float)=0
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
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_HairMask);SAMPLER(sampler_HairMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST,_HairReference,_HairColor;float _ApplyHair,_DebugHair;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct V{float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float2 uv:TEXCOORD1;};
            V Vert(A input){V o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.normalWS=TransformObjectToWorldNormal(input.normalOS);o.uv=TRANSFORM_TEX(input.uv,_BaseMap);return o;}
            half4 Frag(V input):SV_Target
            {
                half3 original=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb;half mask=SAMPLE_TEXTURE2D(_HairMask,sampler_HairMask,input.uv).r;
                if(_DebugHair>.5)return half4(mask,mask,mask,1);
                half shade=clamp(dot(original,half3(.2126,.7152,.0722))/max(.005,dot(_HairReference.rgb,half3(.2126,.7152,.0722))),.16,1.2);
                half3 color=lerp(original,_HairColor.rgb*shade,mask*_ApplyHair);
                half light=.68+.32*saturate(dot(normalize(input.normalWS),GetMainLight().direction));return half4(color*light,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    // Game Content Lab retains its built-in room/map renderer.
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        Cull Off
        CGPROGRAM
        #pragma surface Surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _BaseMap,_HairMask;float4 _HairReference,_HairColor;float _ApplyHair,_DebugHair;
        struct Input {float2 uv_BaseMap;float4 color:COLOR;};
        void Surf(Input input,inout SurfaceOutputStandard o)
        {
                half3 original=tex2D(_BaseMap,input.uv_BaseMap).rgb;half mask=tex2D(_HairMask,input.uv_BaseMap).r;
                if(_DebugHair>.5){o.Albedo=0;o.Emission=mask;o.Alpha=1;return;}
                half shade=clamp(dot(original,half3(.2126,.7152,.0722))/max(.005,dot(_HairReference.rgb,half3(.2126,.7152,.0722))),.16,1.2);
                o.Albedo=lerp(original,_HairColor.rgb*shade,mask*_ApplyHair);o.Smoothness=.15;o.Alpha=1;
        }
        ENDCG
    }
}
