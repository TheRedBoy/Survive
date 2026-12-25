// Warp the painted lids before the existing blink and gaze pass. Keep the
// centre of each iris almost still as the upper and lower lashes separate.
float2 MinaExpressionPixel(float2 p, float4 expression)
{
    bool farEye = p.x < 1250;
    float side = farEye ? -1 : 1;
    float x = p.x - (farEye ? 1237 : 1297);
    float y = p.y - (farEye ? 398 : 389);
    float browY = farEye ? 383 + .47 * x : min(380, 364 - .48 * x);
    float brow = 1 - smoothstep(6, 22, abs(p.y - browY));
    brow *= farEye ? smoothstep(1216, 1227, p.x) * (1 - smoothstep(1240, 1250, p.x))
                   : smoothstep(1250, 1261, p.x) * (1 - smoothstep(1290, 1311, p.x));
    brow *= 1 - smoothstep(-11, -4, y);
    float inner = 1 - smoothstep(-15, 10, x * side);
    float lift = expression.x * (4 + 3 * inner) + side * expression.z * 4;
    p.y += brow * (lift - 3 * inner * expression.y);
    p.x += side * brow * inner * expression.y * 2;

    float lid = (1 - smoothstep(farEye ? 5 : 10, farEye ? 12 : 21, abs(x))) *
                (1 - smoothstep(10, 22, abs(y)));
    p.y += lid * expression.w * (2.4 - 3.8 * smoothstep(-8, 7, y));
    return p;
}

// Top row of the artist's 6 x 3 sheet. Each panel starts at (1200,330)
// in artwork space. The blink and brow rig stays independent of the mouth.
half3 MinaMouthPose(float2 p, float column, float shift, float narrow)
{
    // Register the lower lip and corners before blending. Keep the nose
    // and chin still, and keep the upper teeth anchored during speech.
    float2 q = p;
    q.y += shift * smoothstep(464, 473, p.y) * (1 - smoothstep(484, 498, p.y));
    q.x += narrow * smoothstep(1268, 1293, p.x) * (1 - smoothstep(1294, 1306, p.x));
    float2 uv = (q - float2(1200, 330) + float2(160 * column, 0)) / float2(960, 540);
    return tex2Dlod(_MinaExpressions, float4(uv.x, 1 - uv.y, 0, 0)).rgb;
}

half3 ApplyMinaMouth(half3 art, float2 p, float3 speech)
{
    float mask = smoothstep(1254, 1260, p.x) * (1 - smoothstep(1299, 1309, p.x));
    mask *= smoothstep(451, 458, p.y) * (1 - smoothstep(489, 500, p.y));
    mask *= smoothstep(0, 3, p.x - 1256 - .52 * (p.y - 461));
    float jaw = saturate(speech.x);
    float rounding = smoothstep(.25, .65, jaw) * smoothstep(.1, .8, speech.y);
    float width = 6 * rounding - 2 * smoothstep(.4, 1, speech.z);
    // The closed, parting, speaking and wide poses have lower lip offsets
    // of 0, 4, 7 and 11 pixels respectively. rounding is a separate vowel.
    float offset = jaw < .25 ? jaw * 16 : jaw < .6 ? 4 + (jaw - .25) * (3.0 / .35)
                                                        : 7 + (jaw - .6) * 10;
    float a = offset < 4 ? 1 : offset < 7 ? 2 : 3;
    float b = a == 3 ? 5 : a + 1;
    float low = a == 1 ? 0 : a == 2 ? 4 : 7;
    float high = a == 1 ? 4 : a == 2 ? 7 : 11;
    half3 lips = lerp(MinaMouthPose(p, a, low - offset, width),
                      MinaMouthPose(p, b, high - offset, width), smoothstep(low, high, offset));
    UNITY_BRANCH
    if (rounding > 0)
        lips = lerp(lips, MinaMouthPose(p, 4, 8.5 - offset, width - 6), rounding);
    return lerp(art, lips, mask);
}
