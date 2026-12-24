Shader "Survive/Menu Smoke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Menu artwork", 2D) = "white" {}
        _Density ("Smoke density", Range(0, 1)) = 0.55
    }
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half _Density;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }

            // Interpolate four random lattice values without an extra texture.
            float CloudNoise(float2 p)
            {
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float4 corners = dot(floor(p), float2(1, 37)) + float4(0, 1, 37, 38);
                float4 h = frac(corners * 0.1031);
                h *= h + 33.33;
                h = frac(h * (h + h));
                float2 rows = lerp(h.xz, h.yw, f.x);
                return lerp(rows.x, rows.y, f.y);
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 art = tex2D(_MainTex, i.uv) * i.tint;
                // Top-left pixel coordinates in LastBroadcast, independent of screen size.
                float2 p = float2(i.uv.x, 1 - i.uv.y) * float2(1672, 941);
                UNITY_BRANCH
                if (p.x < 920 || p.x > 1180 || p.y < 108 || p.y > 254)
                    return art;

                bool distant = p.x > 1066;
                float scale = distant ? 0.59 : 1;
                float2 source = distant ? float2(1145, 248) : float2(1020, 254);
                float rise = (source.y - p.y) / scale;
                float offset = (p.x - source.x) / scale + 0.54 * rise;
                float mask = smoothstep(0, 22, rise) * (1 - smoothstep(90, 146, rise));
                // Keep the foreground glass fracture and frame clear.
                mask *= smoothstep(774, 784, p.x - p.y) * smoothstep(920, 937, p.x);

                float2 flow = float2(offset, rise - _Time.y * 14) / 25;
                flow.x += distant ? 13 : 0;
                float billow = CloudNoise(flow);
                float detail = CloudNoise(flow * 2.4 + float2(0, _Time.y * 0.23));
                float width = 17 + 0.29 * rise;
                mask *= 1 - smoothstep(0.3, 1, abs(offset + 25 * (billow - 0.5)) / max(width, 1));
                float smoke = smoothstep(0.18, 0.86, lerp(billow, detail, 0.32));
                art.rgb *= 1 - _Density * mask * smoke;
                return art;
            }
            ENDCG
        }
    }
}
