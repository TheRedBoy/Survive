half3 ApplyRadio(half3 art, float2 p, float pulse)
{
    float2 offset = p - float2(1073, 585);
    float radiusSquared = dot(offset, offset);
    UNITY_BRANCH
    if (radiusSquared >= 27 * 27) return art;

    // The source is painted lit. Keep the metal highlights around the lens.
    half radius = sqrt(radiusSquared);
    half lens = 1 - smoothstep(7, 11, radius);
    half halo = 1 - smoothstep(12, 27, radius);
    half red = saturate((art.r - art.g) * 4);
    half3 idle = lerp(art, art * half3(.12, .5, .5), red * halo);
    idle = lerp(idle, art * half3(.09, .012, .012), lens);
    half3 lit = art + half3(.15, .005, 0) * halo;
    return lerp(idle, lit, pulse);
}
