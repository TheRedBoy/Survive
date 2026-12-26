Shader "Survive/Menu Smoke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Menu artwork", 2D) = "white" {}
        [NoScaleOffset] _MinaExpressions ("Mina mouth poses", 2D) = "white" {}
        _RiseSpeed ("Smoke rise speed", Range(0, 2)) = 1
        _FlameStrength ("Flame strength", Range(0, 1)) = 0.9
        _Density ("Smoke density", Range(0, 1)) = 0.55
        [HideInInspector] _RadioPulse ("Radio pulse", Range(0, 1)) = 0
        [HideInInspector] _PowerDip ("Room power dip", Range(0, 1)) = 0
        [HideInInspector] _BlastAftermath ("Light dip, debris progress and seed", Vector) = (0,0,0,0)
        [HideInInspector] _Blast ("Camera sample XY, brass travel, flinch", Vector) = (0,0,0,0)
        [HideInInspector] _MinaPose ("Breath, follow, grip, attention", Vector) = (0,0,0,0)
        [HideInInspector] _MinaHair ("Loose curl and temple displacement", Vector) = (0,0,0,0)
        [HideInInspector] _MinaFace ("Blink, gaze and radio response", Vector) = (0,0,0,0)
        [HideInInspector] _MinaSpeech ("Jaw, rounding, spread, enabled", Vector) = (0,0,0,0)
        [HideInInspector] _MinaExpression ("Lift, furrow, asymmetry, widening", Vector) = (0,0,0,0)
        [HideInInspector] _MinaHands ("Mic squeeze, map index, map middle, mic lowering", Vector) = (0,0,0,0)
        [HideInInspector] _LampTimeOverride ("Lamp preview time", Float) = -1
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

            sampler2D _MainTex, _MinaExpressions;
            half _Density, _RiseSpeed, _FlameStrength;
            half _RadioPulse;
            half _PowerDip;
            float4 _Blast, _BlastAftermath;
            float4 _MinaPose, _MinaFace, _MinaHands, _MinaHair;
            float4 _MinaSpeech, _MinaExpression;
            float _LampTimeOverride;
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

                // Each parcel expands as it rises. Adjacent parcels overlap, but
                // their centers drift independently in the crosswind.
                float seconds = time * _RiseSpeed;
                float speed = distant ? 39 : 34;
                float travel = seconds * speed + (distant ? 159 : 0);
                float age = rise - travel;
                float spread = saturate(rise / 150);
                float wind = CloudNoise(float2(distant ? 7 : 3, age / 63)) - .5;
                float crosswind = offset + wind * (7 + 34 * spread);
                float radius = 16 + 39 * spread;

                // The center climbs faster than the margins. Curl the density field
                // on either side and carry the smaller folds along with the flow.
                float2 flow = float2(crosswind, age) / 22;
                float2 curl = float2(CloudNoise(flow * .68), CloudNoise(flow * .68 + 7.3)) - .5;
                flow += curl * (1.1 + spread);
                flow.y += .44 * abs(crosswind) / radius;
                float coarse = CloudNoise(flow);
                float2 diagonal = float2(flow.x + flow.y, flow.y - flow.x);
                float fine = CloudNoise(diagonal * 1.53 + coarse * 1.6);
                float grain = CloudNoise(flow * 5.2 + fine * .75);
                float folds = .43 * coarse + .37 * fine + .20 * grain;

                float column = 1 - smoothstep(.18, .94, abs(crosswind) / radius);
                float thickness = column * (.85 - .42 * spread);
                float parcel = floor(age / 30 + .5);
                [unroll]
                for (int j = -1; j <= 1; j++)
                {
                    float id = parcel + j;
                    float h = travel + 30 * id;
                    float expansion = saturate(h / 150);
                    float drift = (CloudNoise(float2(id, 17)) - .5) * (15 + 44 * expansion);
                    float2 delta = float2(crosswind - drift + .22 * (h - rise), rise - h);
                    delta += curl * (8 + 14 * spread);
                    delta /= float2(19 + 37 * expansion, 22 + 13 * expansion);
                    float d = length(delta) + (.5 - folds) * 1.12;
                    float puff = 1 - smoothstep(.53, 1.12, d);
                    thickness += puff * (1 - smoothstep(32, 45, abs(rise - h)));
                }
                float density = thickness * (.36 + 1.43 * folds);
                float opacity = 1 - exp2(-3.45 * _Density * density);
                opacity *= smoothstep(0, 26, rise) * (1 - smoothstep(105, 177, rise));

                // Thin edges scatter cool skylight. The fire lights the lower
                // smoke from below and loses intensity rapidly with height.
                float light = saturate(.84 - .32 * density + .74 * (fine - .5) + .36 * (grain - .5));
                half3 ash = lerp(half3(.004, .007, .012), half3(.062, .082, .117), light * light);
                ash += half3(.38, .083, .016) * exp2(-max(0, rise) / 14) * (.44 + light);
                return lerp(background, ash, glass * opacity);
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

            #include "MenuLamp.cginc"
            #include "MenuRadio.cginc"
            #include "MenuDebris.cginc"
            #include "MenuMinaBody.cginc"
            #include "MenuMinaEyes.cginc"
            #include "MenuMinaSpeech.cginc"

            // Distances in original artwork pixels, positive inside the window.
            float WindowLight(float2 p)
            {
                float glass = min(min(p.x - 744, 1494 - p.x), 351 + .068 * (p.x - 744) - p.y);

                // Follow Mina's hair, hood and sloping shoulder across the right pane.
                float2 h = p - float2(1332, 216);
                float hood = max(-h.y, max(-.34 * h.x - h.y - 14, .44 * h.x - h.y - 17));
                hood = max(hood, max(-1.13 * h.x - h.y - 70, .83 * h.x - h.y - 38));
                hood = max(hood, max(-h.x - .43 * h.y - 116, -h.x - 159));
                glass = min(glass, hood);

                // The lamp shade and pivot overlap the bottom of the glass.
                float2 shade = (p - float2(928, 412)) / float2(84, 82);
                glass = min(glass, (dot(shade, shade) - 1) * 40);
                float2 pivot = (p - float2(892, 326)) / float2(36, 44);
                glass = min(glass, (dot(pivot, pivot) - 1) * 20);
                return smoothstep(-8, 8, glass);
            }

            half3 ApplyPowerDip(half3 art, float2 p, half dip)
            {
                float room = p.y < 415 ? 1 - WindowLight(p) : 1;
                // Retain cool ambient light, but extinguish the painted bulb and spill.
                float2 local = p - float2(928, 412);
                float2 glow = float2(local.x, local.y + .35 * local.x) / float2(139, 94);
                float lamp = 1 - smoothstep(.34, 1.65, dot(glow, glow));
                float2 led = p - float2(1073, 585);
                room *= smoothstep(9 * 9, 23 * 23, dot(led, led));
                half3 residual = half3(.18, .27, .39) * (1 - .96 * lamp);
                return lerp(art, art * residual, dip * room);
            }

            // Feather the travel of each casing through its contact shadow.
            float BrassWeight(float2 p, float2 center, float2 axis, float extent)
            {
                float2 d = p - center;
                float along = abs(dot(d, axis)) - extent;
                float across = abs(dot(d, float2(-axis.y, axis.x))) - 12;
                return 1 - smoothstep(0, 8, max(along, across));
            }

            float2 RattleBrass(float2 p, float travel)
            {
                float roll = BrassWeight(p, float2(867, 795), float2(.98, -.20), 35);
                roll += .65 * BrassWeight(p, float2(912, 765), float2(.98, .18), 33);
                roll += .8 * BrassWeight(p, float2(634, 801), float2(.98, -.19), 35);
                roll += .5 * BrassWeight(p, float2(702, 832), float2(.98, .18), 33);
                roll += .9 * BrassWeight(p, float2(804, 852), float2(.71, -.71), 25);
                roll += .7 * BrassWeight(p, float2(863, 875), float2(.97, .24), 33);
                return p - float2(travel, -abs(travel) * .5) * roll;
            }

            fixed4 ShadeBackdrop(Varyings i, float2 pixel, float2 p, half dip)
            {
                // Pose in artwork space so cropping never changes the rig or lighting.
                // Add the duck to the rig so the receiver follows but both elbows stay planted.
                float4 pose = _MinaPose + _Blast.w * float4(-1, -3, -1.5, 3);
                float2 source = MinaSourcePixel(p, pose, _MinaHands);
                UNITY_BRANCH
                if (source.x > 1160 && source.x < 1420 && source.y > 300 && source.y < 480)
                    source = MinaHairPixel(source, _MinaHair);
                UNITY_BRANCH
                if (_Blast.z != 0 && p.x > 585 && p.x < 960 && p.y > 735 && p.y < 907)
                    source = RattleBrass(p, _Blast.z);
                UNITY_BRANCH
                if (_MinaSpeech.w > 0 && source.x > 1216 && source.x < 1336 &&
                    source.y > 335 && source.y < 420)
                    source = MinaExpressionPixel(source, _MinaExpression);
                float2 uv = i.uv + (source - pixel) / float2(1672, -941);
                fixed4 art = tex2D(_MainTex, saturate(uv));
                UNITY_BRANCH
                if (_MinaSpeech.w > 0 && source.x > 1254 && source.x < 1309 &&
                    source.y > 451 && source.y < 500)
                    art.rgb = ApplyMinaMouth(art.rgb, source, _MinaSpeech.xyz);
                float blink = max(_MinaFace.x, smoothstep(.3, .85, _Blast.w));
                UNITY_BRANCH
                if (blink > 0 || any(_MinaFace.yz != 0))
                    art.rgb = ApplyMinaEyes(art.rgb, source, blink, _MinaFace.yz);
                art *= i.tint;
                float time = _Time.y;
                if (p.y > 330 && p.y < 550)
                    art.rgb = ApplyLamp(art.rgb, p, _LampTimeOverride < 0 ? time : _LampTimeOverride);
                UNITY_BRANCH
                if (dip > 0)
                    art.rgb = ApplyPowerDip(art.rgb, source, dip);
                UNITY_BRANCH
                if (p.y > 330)
                {
                    if (p.y >= 550)
                        art.rgb = ApplyRadio(art.rgb, p, saturate(_RadioPulse + _MinaFace.w));
                    return art;
                }
                UNITY_BRANCH
                if (p.x >= 1440 && p.x <= 1494 && p.y >= 210 && p.y <= 276)
                {
                    art.rgb = Burn(art.rgb, p, float2(1476, 267), float2(18, 39), time);
                    return art;
                }
                UNITY_BRANCH
                if (p.x < 918 || p.x > 1185 || p.y < 76) return art;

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

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 pixel = float2(i.uv.x, 1 - i.uv.y) * float2(1672, 941);
                float2 p = pixel + _Blast.xy;
                // A blast must never restore the lights during a deeper power cut.
                half dip = max(_PowerDip, _BlastAftermath.x);
                fixed4 art = ShadeBackdrop(i, pixel, p, dip);
                UNITY_BRANCH
                if (_BlastAftermath.y > 0)
                    art.rgb = ApplyDebris(art.rgb, p, _BlastAftermath.y, _BlastAftermath.z, dip);
                return art;
            }
            ENDCG
        }
    }
}
