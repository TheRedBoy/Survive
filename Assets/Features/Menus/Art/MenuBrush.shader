Shader "Survive/Menu Brush"
{
    Properties {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Art ("Approved menu atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Art;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                // Stretch the unlettered paint either side of the original caption.
                float x = i.uv.x * 480 + 86;
                x = x < 330 ? min(x, 184 + x * .09) : max(x, 430 + x * .1);
                float2 uv = float2(x, 941 - 378 + i.uv.y * 108) / float2(1672, 941);
                half3 paint = tex2D(_Art, uv).rgb;
                half density = max(0, paint.r - paint.g);
                return fixed4(i.tint.rgb * (.65 + density), i.tint.a * saturate(density * 9));
            }
            ENDCG
        }
    }
}
