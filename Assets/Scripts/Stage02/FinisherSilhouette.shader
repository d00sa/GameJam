Shader "GameJam/Finisher Silhouette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Highlight", Color) = (1, .74, .16, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            fixed4 frag(v2f_img input) : SV_Target
            {
                return fixed4(_Color.rgb, _Color.a * tex2D(_MainTex, input.uv).a);
            }
            ENDCG
        }
    }
}
