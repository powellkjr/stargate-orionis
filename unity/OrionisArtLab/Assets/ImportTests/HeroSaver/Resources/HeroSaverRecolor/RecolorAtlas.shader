Shader "Hidden/Orionis/HeroSaverRecolorAtlas"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _RegionMask;
            float4 _Target, _Reference, _MaskColor;
            float _ShowMask;

            float4 frag(v2f_img input) : SV_Target
            {
                float4 source = tex2D(_MainTex, input.uv);
                float mask = tex2D(_RegionMask, input.uv).r;
                if (_ShowMask > 0.5)
                    return float4(lerp(source.rgb * .28, _MaskColor.rgb, mask), source.a);

                const float3 luminance = float3(.2126, .7152, .0722);
                float shade = dot(source.rgb, luminance) / max(.002, dot(_Reference.rgb, luminance));
                return float4(lerp(source.rgb, saturate(_Target.rgb * shade), mask), source.a);
            }
            ENDCG
        }
    }
}
