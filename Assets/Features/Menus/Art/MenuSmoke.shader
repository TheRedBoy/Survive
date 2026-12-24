Shader "Survive/Menu Smoke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Menu artwork", 2D) = "white" {}
        _RiseSpeed ("Smoke rise speed", Range(0, 2)) = 1
        _FlameStrength ("Flame strength", Range(0, 1)) = 0.9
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
            half _Density, _RiseSpeed, _FlameStrength;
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

            // Blend in clear sky from the same window pane underneath the moving
            // columns. Otherwise the original illustrated smoke stays visible.
            half3 Plume(half3 art, float2 p, bool distant, float time)
            {
                float2 source = distant ? float2(1145, 248) : float2(1020, 257);
                float2 local = (p - source) * (distant ? 1.65 : 1);
                float rise = -local.y;
                float offset = local.x + .39 * rise;
                float glass = smoothstep(920, 928, p.x) * smoothstep(770, 779, p.x - p.y);
                glass *= distant ? smoothstep(1066, 1080, p.x) * (1 - smoothstep(1166, 1184, p.x))
                                 : 1 - smoothstep(1051, 1066, p.x);

                float2 skyPixel = float2(1236 + (p.x - (distant ? 1066 : 918)) * .48, min(p.y, 210));
                half3 sky = tex2D(_MainTex, float2(skyPixel.x / 1672, 1 - skyPixel.y / 941)).rgb;
                float clearMask = smoothstep(18, 50, rise) * (1 - smoothstep(142, 178, rise));
                clearMask *= 1 - smoothstep(44, 64, abs(offset - 6));
                half3 background = lerp(art, sky, clearMask * glass);

                // Transport the turbulent edge and the shading together so each
                // billow moves from the roof to the top of the column.
                float age = rise - time * _RiseSpeed * (distant ? 59 : 51);
                float2 flow = float2(offset, age) / 32;
                flow.x += distant ? 13 : 0;
                float curl = CloudNoise(flow * .71) - .5;
                flow.x += curl * .94;
                float body = CloudNoise(flow);
                float detail = CloudNoise(float2(flow.x + flow.y, flow.y - flow.x) * 1.83);
                float turbulence = body * .67 + detail * .33;
                float radius = 16 + .31 * rise;
                float edge = abs(offset + curl * 46) / radius;
                float coverage = 1 - smoothstep(.47, 1.06, edge + (.5 - turbulence) * 1.28);
                coverage *= smoothstep(0, 27, rise) * (1 - smoothstep(124, 178, rise));
                half shade = smoothstep(.18, .83, turbulence);
                half3 ash = lerp(half3(.048, .066, .098), half3(.003, .005, .010), shade);
                ash += half3(.22, .052, .012) * saturate(1 - rise / 76) * (.9 - .65 * shade);
                return lerp(background, ash, saturate(_Density * 1.8 * glass * coverage));
            }

            // Advect noise through a tapered envelope. Keep the rooftop silhouettes
            // in front of the fire by masking the base with the painted warm pixels.
            half3 Burn(half3 art, float2 p, float2 origin, float2 size, float time)
            {
                float2 q = float2(p.x - origin.x, origin.y - p.y) / size;
                if (abs(q.x) >= 1 || q.y < -.1 || q.y >= 1) return art;
                float t = time * (1.65 + frac(origin.x * .17)) + origin.x;
                float2 flow = float2(q.x * 4, q.y * 2.7 - t);
                float curl = CloudNoise(flow * .57) - .5;
                flow.x += curl * 1.6;
                float heat = .68 * CloudNoise(flow) + .32 * CloudNoise(flow * 2.8);
                float falloff = abs(q.x + q.y * (.16 + curl * .58));
                float tongue = .32 + .93 * heat - q.y - .59 * falloff;
                float warm = smoothstep(.018, .15, art.r - art.b);
                float mask = max(warm, smoothstep(.36, .55, q.y));
                mask *= smoothstep(-.1, .08, q.y) * (1 - smoothstep(.86, 1, q.y));
                mask *= 1 - smoothstep(.62, 1, abs(q.x));
                half3 fire = lerp(half3(.95, .075, .003), half3(1, .71, .12), smoothstep(.05, .72, tongue));
                half3 glow = art * (1 + warm * (heat - .53) * 1.65);
                half3 result = lerp(glow, fire, smoothstep(.03, .23, tongue) * (.58 + .39 * heat));
                return lerp(art, result, mask * _FlameStrength);
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 art = tex2D(_MainTex, i.uv) * i.tint;
                float2 p = float2(i.uv.x, 1 - i.uv.y) * float2(1672, 941);
                float time = _Time.y;
                UNITY_BRANCH
                if (p.x >= 1440 && p.x <= 1494 && p.y >= 210 && p.y <= 276)
                {
                    art.rgb = Burn(art.rgb, p, float2(1476, 267), float2(18, 39), time);
                    return art;
                }
                UNITY_BRANCH
                if (p.x < 918 || p.x > 1185 || p.y < 76 || p.y > 330) return art;

                if (p.y < 257 && (p.x < 1066 || p.y > 138))
                    art.rgb = Plume(art.rgb, p, p.x > 1066, time);
                if (p.y > 196)
                {
                    if (p.x < 978)
                        art.rgb = Burn(art.rgb, p, float2(951, 277), float2(27, 38), time);
                    else if (p.x < 1065)
                        art.rgb = Burn(art.rgb, p, float2(1020, 275), float2(41, 74), time);
                    else if (p.y < 270)
                        art.rgb = Burn(art.rgb, p, float2(1146, 255), float2(23, 45), time);
                    else
                        art.rgb = Burn(art.rgb, p, float2(1156, 320), float2(27, 34), time);
                }
                return art;
            }
            ENDCG
        }
    }
}
