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

float2 MinaSpeechPixel(float2 p, float3 speech, float4 expression, out half light, out float2 lip)
{
    light = 1;
    lip = 0;
    UNITY_BRANCH
    if (p.y < 420) return MinaExpressionPixel(p, expression);
    UNITY_BRANCH
    if (p.y < 450 || p.x < 1256 || p.x > 1318) return p;

    // Keep the lit edge of the cheek, microphone and scarf fixed.
    float mask = smoothstep(0, 6, p.x - 1256 - .56 * (p.y - 461));
    mask *= smoothstep(1256, 1263, p.x) * (1 - smoothstep(1298, 1318, p.x));
    mask *= smoothstep(450, 458, p.y) * (1 - smoothstep(477, 500, p.y));
    float jaw = speech.x;
    float purse = speech.y;
    float spread = speech.z;
    float2 source = p;
    // Perspective leaves the far corner closer to the centre of rotation.
    source.x += ((p.x - 1273) * (.43 * purse - .16 * spread) + 1.6 * purse) * mask;
    float x = source.x - 1278;
    float corner = smoothstep(4, 20, abs(x));
    float paintedSeam = 467.6 + .115 * x + .85 * (1 - smoothstep(0, 8, abs(x + 10)));
    float seam = paintedSeam + corner * (1.3 * purse - 1.5 * spread + .8 * expression.y);
    // Let the centre of the upper lip settle over the lower lip on closure.
    seam += (1 - smoothstep(.02, .38, jaw)) * (1 - corner) *
            (.9 - 1.25 * smoothstep(0, 7, abs(x + 4)));

    // Inner painted lip edges meet along the seam. The upper lip rolls up
    // a few pixels while the lower lip and chin carry most of the motion.
    float arch = saturate(1 - x * x / 342);
    float upper = 4 * arch;
    float lower = 7.8 * arch;
    float top = seam - upper * jaw;
    float bottom = seam + lower * jaw * 1.9;
    float gap = bottom - top;
    float depth = p.y - top;
    float fromTop = depth - upper;
    float fromBottom = p.y - bottom + lower;
    // Expand the dark interior between the teeth instead of stretching them.
    float t = saturate(depth / max(.1, gap));
    float inside = lerp(fromTop, fromBottom, t);
    // Follow the slight upward slope of the ink between the two rows.
    // Shadow the extended part so texture compression cannot bleed enamel
    // into the back of the mouth.
    float throat = clamp(469.3 - .08 * x - paintedSeam, -upper, lower);
    if (gap > upper + lower)
    {
        inside = clamp(throat, fromBottom, fromTop);
        float extension = min(fromTop - throat, throat - fromBottom);
        light *= 1 - .96 * mask * smoothstep(-.8, 1, extension);
    }
    float mapped = depth < 0 ? fromTop : depth > gap ? fromBottom : inside;
    source.y = lerp(p.y, paintedSeam + mapped, mask);
    // The chin edge runs diagonally. Follow it when lifting the lower lip so
    // the rim light stays on the silhouette instead of streaking into the lip.
    float chin = (1 - smoothstep(1267, 1279, p.x)) * smoothstep(0, 3, depth - gap);
    source.x += .56 * chin * (source.y - p.y);

    // At closure the painted lower-lip glint would stretch into the cheek
    // highlight. Roll that small patch inward along the lip as it compresses.
    float rim = p.x - 1263 - .56 * (p.y - 475);
    float roll = (1 - smoothstep(.22, .65, jaw)) * smoothstep(.4, 2.6, rim);
    roll *= smoothstep(0, 2.5, p.y - bottom) * (1 - smoothstep(1271, 1277, p.x));
    roll *= 1 - smoothstep(480, 485, source.y);
    // Blend colours rather than dragging the sample through the highlight.
    lip = float2(roll, max(source.y, 475 + .63 * (p.y - bottom)));

    float ink = (1 - smoothstep(.35, 1.5, abs(p.y - seam))) * (1 - smoothstep(.03, .31, jaw));
    float cavity = smoothstep(-.5, 1, min(depth, gap - depth));
    light *= 1 - mask * smoothstep(0, .35, arch) *
            max(.94 * ink, cavity * (.66 * purse + .28 * (1 - smoothstep(.08, .45, jaw))));
    return source;
}
