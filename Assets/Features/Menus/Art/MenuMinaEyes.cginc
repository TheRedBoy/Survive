// All distances refer to the unposed, top-left pixel coordinates of LastBroadcast.
half3 MinaArtSample(float2 p)
{
    return tex2Dlod(_MainTex, float4(p.x / 1672, 1 - p.y / 941, 0, 0)).rgb;
}

half3 ApplyMinaEyes(half3 art, float2 p, float blink, float2 gaze)
{
    UNITY_BRANCH
    if (p.y < 375 || p.y > 408 || p.x < 1229 || p.x > 1318 ||
        (p.x > 1251 && p.x < 1279))
        return art;

    // The foreshortened eye curves around the bridge of the nose.
    bool distant = p.x < 1251;
    float x = p.x - (distant ? 1236 : 1296);
    float upper = distant ? 390 + .055 * x * x : 380 + (x < 0 ? .026 : .016) * x * x;
    float dx = p.x - (distant ? 1238 : 1292);
    float corner = max(1234 - p.x, 0);
    float lower = distant ? 405.4 - .043 * dx * dx - .46 * corner * corner
                          : 398.7 - .026 * dx * dx;
    float left = distant ? 1229.3 + .24 * max(0, p.y - 399) : 1279.5;
    float right = distant ? 1250.4 : 1317;
    float edge = min(p.x - left, right - p.x);

    // Anchor the gaze at the corners and lash lines. The painted iris and its
    // catchlight travel together while the surrounding whites absorb the shift.
    float aperture = min(p.y - upper, lower - p.y);
    float motion = smoothstep(0, 4, aperture) * smoothstep(0, 5, edge);
    half3 eye = MinaArtSample(p - gaze * (distant ? .72 : 1) * motion);
    art = lerp(art, eye, saturate(motion * 8));
    UNITY_BRANCH
    if (blink <= 0) return art;

    // The upper lid sweeps over the iris. The lower lid rises only slightly.
    float height = max(0, lower - upper);
    float seam = lower - .13 * height;
    float lash = lerp(upper, seam, blink);
    float bottom = lerp(lower, seam, blink);
    float thickness = lerp(.65, 1.65, smoothstep(0, 7, edge));
    float cover = max(1 - smoothstep(-.5, 1, p.y - lash),
                      smoothstep(-1, .5, p.y - bottom));
    float mask = smoothstep(-4, -1.5, p.y - upper) * (1 - smoothstep(.5, 2, p.y - lower));
    mask *= smoothstep(0, 2, edge) * smoothstep(0, .22, blink);

    // Borrow painted skin from the cheek, preserving local grain under the
    // shadow of the brow. Taper the ink stroke toward the corners.
    half3 skin = MinaArtSample(float2(p.x + (distant ? 18 : 0), 418 + .65 * (p.y - 391)));
    float ridge = smoothstep(-2, 6, p.y - upper) * smoothstep(0, 5, edge);
    skin *= lerp(half3(.13, .08, .08), half3(.7, .52, .43), ridge);
    float stroke = 1 - smoothstep(thickness - .7, thickness + .65, abs(p.y - lash));
    half3 lid = lerp(art, skin, cover);
    lid = lerp(lid, half3(.004, .002, .002), stroke);
    return lerp(art, lid, mask);
}
