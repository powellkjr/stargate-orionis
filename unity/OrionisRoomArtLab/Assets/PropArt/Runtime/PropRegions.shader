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
