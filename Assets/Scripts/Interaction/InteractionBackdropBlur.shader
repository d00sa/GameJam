Shader "Hidden/GameJam/InteractionBackdropBlur"
{
    Properties
    {
        _MainTex ("Screen Capture", 2D) = "black" {}
        _BlurStep ("Blur Step", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _BlurStep;

            half4 frag(v2f_img input) : SV_Target
            {
                float2 nearOffset = _BlurStep.xy * 1.384615;
                float2 farOffset = _BlurStep.xy * 3.230769;
                half3 color = tex2D(_MainTex, input.uv).rgb * 0.227027;
                color += (tex2D(_MainTex, input.uv + nearOffset).rgb
                        + tex2D(_MainTex, input.uv - nearOffset).rgb) * 0.316216;
                color += (tex2D(_MainTex, input.uv + farOffset).rgb
                        + tex2D(_MainTex, input.uv - farOffset).rgb) * 0.070270;
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
