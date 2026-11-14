Shader "Orionis/Gate Event Horizon"
{
    Properties { _Color("Water blue",Color)=(.035,.4,.9,1) }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry+10"}
        Pass
        {
            Cull Off ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct A {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.position=UnityObjectToClipPos(i.vertex);o.uv=i.uv;return o;}
            fixed4 frag(V i):SV_Target{float2 p=i.uv*2-1;float r=length(p);float waves=sin(r*65-_Time.y*3+sin(p.y*19+_Time.y)*1.8)*.09+sin((p.x+p.y)*29+_Time.y*1.4)*.05;float rim=pow(saturate(r),8);return fixed4(_Color.rgb*(.65+waves)+float3(.15,.55,.9)*rim,1);}
            ENDCG
        }
    }
}
