half3 ApplyLamp(half3 art, float2 p, float time)
{
    UNITY_BRANCH
    if (p.x < 760 || p.x > 1140 || p.y < 370 || p.y > 540) return art;

    // Follow the tilted rim, then widen the light down to the radio.
    float2 local = p - float2(928, 412);
    float depth = local.y + .35 * local.x;
    float width = 83 + .54 * max(0, depth);
    float beam = smoothstep(-16, -5, depth) * smoothstep(370, 390, p.y);
    beam *= 1 - smoothstep(.44, 1, abs(local.x - .24 * local.y) / width);
    beam *= 1 - smoothstep(450, 540, p.y);
    UNITY_BRANCH
    if (beam <= 0) return art;

    // Bias the slower fluctuations toward dimming to retain the painted highlights.
    float flicker = .24 * (CloudNoise(float2(time * 1.25, 0)) - .65)
                  + .07 * (CloudNoise(float2(time * 11.25, 0)) - .55);

    // Move the grid with the updraft. Each mote stays inside its cell
    // as it sways, so adjacent cells never need sampling.
    float2 grid = (local + float2(-3, 8) * time) / 25;
    float seed = dot(floor(grid), float2(1, 37));
    float3 h = frac(seed * float3(.1031, .11369, .13787));
    h *= h + 33.33;
    h = frac(h * (h + h));
    float2 delta = frac(grid) - .5 - .48 * (h.xy - .5);
    delta += float2(.12, .09) * sin(time * (.9 + h.yx) + h.zx * 6.28);
    float radius = .065 + .055 * h.z;
    float dust = 1 - smoothstep(0, radius * radius, dot(delta, delta));
    dust *= smoothstep(10, 34, depth) * (.16 + .34 * h.z) * (1 + flicker);
    return art * (1 + beam * flicker) + half3(1, .68, .28) * (beam * dust);
}
