// Inverse skinning in LastBroadcast's top-left pixel coordinates. The painted
// silhouette shares its texture with the window, cabinet and desk behind it.
float2 MinaSourcePixel(float2 p, float4 pose)
{
    UNITY_BRANCH
    if (p.x < 1110 || p.y < 198 || p.y >= 710) return p;

    // Trace the two arcs at the top of the hood and shoulder. Fade through
    // their outlines so the hard vertical lines in the window stay straight.
    float hoodX = p.x - 1332;
    float jacketX = p.x - 1527;
    float top = min(213 + .0042 * hoodX * hoodX, 365 + .0038 * jacketX * jacketX);
    // Clip the feather against the two rooftop fires above the hair.
    top = max(top, 290 + min(0, p.x - 1458));
    float left = 1175 - clamp((p.y - 570) * .75, 0, 55);
    left = max(left, 1182 - .65 * (p.y - 314));
    float weight = smoothstep(-14, 4, p.y - top) * smoothstep(-6, 5, p.x - left);
    weight *= 1 - smoothstep(603, 710, p.y);

    // The head translates rigidly with the delayed breath and leans forward
    // to listen. Blend into the slower scarf below the jaw, then the jacket.
    float2 head = float2(-pose.w, -2.5 * pose.y + .5 * pose.w);
    float2 scarf = float2(-.5 * pose.w, -3.5 * pose.y - pose.x);
    float2 shoulder = float2(0, -5 * pose.x);
    float jaw = max(p.y - 502 + .32 * hoodX, p.x - 1410);
    float collar = max(p.y - 556 + .21 * hoodX, p.x - 1450);
    float2 motion = lerp(head, scarf, smoothstep(0, 38, jaw));
    motion = lerp(motion, shoulder, smoothstep(-2, 38, collar));

    // The map hand bears her weight. Let the sleeve absorb the rise before
    // reaching the exposed forearm, leaving the wrist and watch planted.
    float sleeve = smoothstep(1510, 1575, p.x) * smoothstep(510, 631, p.y);
    motion *= 1 - sleeve;

    // Keep the receiver and fingers on one bone. Rotate the forearm around
    // the planted elbow by a small angle, blending at the wrist and cuff.
    float2 grip = float2(2 * pose.z, -pose.y);
    float2 elbow = p - float2(1176, 690);
    float2 forearm = float2(-elbow.y, elbow.x) * (.018 * pose.z);
    float2 arm = lerp(grip, forearm, smoothstep(580, 665, p.y));
    float edge = min(1272, 1244 + .67 * (p.y - 452));
    float hand = smoothstep(431, 452, p.y) * (1 - smoothstep(-3, 10, p.x - edge));
    motion = lerp(motion, arm, hand);
    return p - weight * motion;
}
