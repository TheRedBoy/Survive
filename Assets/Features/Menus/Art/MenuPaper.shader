Shader "Survive/Menu Paper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Menu atlas", 2D) = "white" {}
        [Toggle] _Title ("Show only printed title", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Title;
            sampler2D _MainTex;
            half4 frag(v2f_img i) : SV_Target
            {
                if (_Title > .5)
                {
                    half3 ink = tex2D(_MainTex, i.uv).rgb;
                    // Both the ivory lettering and the brush underline contain red.
                    return half4(ink, smoothstep(.013, .055, ink.r));
                }

                // Mirror unprinted paper from the lower left of the original
                // illustration at its native grain scale, below the red button.
                float2 p = i.uv * float2(3.92, 1.86);
                p.x += .13 * sin(p.y * 5);
                float2 tile = 1 - abs(frac(p * .5) * 2 - 1);
                float2 uv = (float2(5, 14) + tile * float2(178, 506)) / float2(1672, 941);
                half3 paper = tex2D(_MainTex, uv).rgb;
                return half4(paper, 1 - smoothstep(.76, 1, i.uv.x));
            }
            ENDCG
        }
    }
}
