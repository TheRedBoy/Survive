half3 ApplyDebris(half3 art, float2 p, float progress, float seed, float dip)
{
    // Two loose sections of ceiling, clear of the menu and Mina's face.
    float edge = min(abs(p.x - 925) / 235, abs(p.x - 1595) / 105);
    UNITY_BRANCH
    if (edge >= 1 || p.y >= 790) return art;

    // Stagger the release along the cracks. The faster columns carry heavier chips.
    float x = p.x + (.5 - seed) * p.y * .13;
    float column = floor(x / 22);
    float crack = CloudNoise(float2(column * .25, seed * 23));
    float weight = frac(column * .618 + seed * 7);
    float age = max(0, progress - .12 * crack);
    float fall = age * (230 + age * (980 + 2650 * weight));
    float2 grid = float2(x / 22, (p.y - fall) / 43);
    UNITY_BRANCH
    if (grid.y >= 0 || grid.y < -6) return art;

    // One jittered grain in each moving cell. Stretch fast ones along their path.
    float id = column + 71 * floor(grid.y) + seed * 157;
    float3 h = frac(id * float3(.1031, .11369, .13787));
    h *= h + 33.33;
    h = frac(h * (h + h));
    float2 d = (frac(grid) - .5 - .65 * (h.xy - .5)) * float2(22, 43);
    d.y /= 1 + age * weight * 3;
    d.x += (h.y - .5) * d.y;
    float radius = 1.25 + 1.85 * h.z * weight;
    float chip = 1 - smoothstep(.18, 1, dot(d, d) / (radius * radius));
    float dust = .09 * saturate(1 - dot(d, d) / 88) * (1 - weight);
    float fade = (1 - smoothstep(.68, 1, edge)) * (1 - smoothstep(590, 790, p.y));
    fade *= (1 - smoothstep(.72, 1, progress)) * (.35 + .65 * crack);

    float2 lamp = (p - float2(945, 478)) / float2(255, 247);
    float warmth = saturate(1 - dot(lamp, lamp)) * (1 - dip);
    half3 plaster = lerp(half3(.39, .44, .49), half3(1, .76, .43), warmth);
    return lerp(art, plaster, fade * (dust + chip * (.45 + .44 * h.z)));
}
