// Inverse skinning in LastBroadcast's top-left pixel coordinates. The painted
// silhouette shares its texture with the window, cabinet and desk behind it.
// Local axes follow each painted finger from its tip toward the knuckle.
// Feather across the outline and contact shadow before reaching the map ink.
float MinaFingerWeight(float2 offset, float2 axis)
{
    float along = dot(offset, axis);
    float across = dot(offset, float2(-axis.y, axis.x));
    return smoothstep(-16, -6, along) * (1 - smoothstep(9, 47, along))
        * (1 - smoothstep(8, 17, abs(across)));
}

float2 MinaLowerReceiver(float2 p, float amount)
{
    // The wrist swings outward midway through the lift, then rolls the
    // grille toward the lips. Keep the receiver rigid relative to the grip.
    float arc = 4 * amount * (1 - amount);
    float2 wristTravel = float2(-5 * amount - 5 * arc, 27 * amount);
    float2 joint = p - float2(1214, 584) - wristTravel;
    float s = .125 * amount * amount;
    float c = sqrt(1 - s * s);
    float2 travel = wristTravel + (1 - c) * joint + s * float2(joint.y, -joint.x);
    // Project travel onto the top and bevels of the mic. Expand only the
    // narrow shadow outside each edge into the gap below the hair and chin.
    // A fixed-width fade here would drag the mouth or leave a second grille.
    float top = (p.y - 443) / (8 + travel.y);
    // Keep the bevel's stretch inside the shadow below the swinging curl.
    float gap = 5 * (1 - smoothstep(1179, 1196, p.x));
    float bevel = (p.y - 454 - gap + .6 * (p.x - 1195)) / (6 - gap + travel.y + .6 * travel.x);
    float chin = (1243 + .63 * (p.y - 451) - p.x) / (2 + .63 * travel.y - travel.x);
    float side = (1295 - p.x) / (22 - travel.x);
    float grip = saturate(min(min(top, bevel), min(chin, side)));

    // Keep the books clear of the wrist. The cable moves with its plug
    // then compresses toward the desk alongside the planted forearm.
    float wrist = smoothstep(550, 588, p.y);
    float left = smoothstep(1140 + 26 * wrist, 1160 + 25 * wrist, p.x);
    float cuff = lerp(574, 634, smoothstep(1178, 1235, p.x));
    float blend = smoothstep(cuff, 698, p.y);
    float2 elbow = p - float2(1176, 690);
    float2 forearm = float2(-elbow.y, elbow.x) * (wristTravel.x / 106);
    travel = lerp(travel, forearm, blend);
    return p - travel * (grip * left * (1 - smoothstep(655, 707, p.y)));
}

// Work in the painted head's coordinates so the roots follow every pose.
float2 MinaHairPixel(float2 p, float4 travel)
{
    if (p.x < 1220)
    {
        // The rim-lit curl bends back towards the mic above the loose tip.
        float bend = smoothstep(300, 444, p.y);
        float outer = smoothstep(1160, 1176, p.x);
        float inner = 1220 - 26 * smoothstep(410, 451, p.y);
        float weight = outer * (1 - smoothstep(inner - 11, inner, p.x));
        return p - travel.xy * (bend * weight * (1 - smoothstep(460, 478, p.y)));
    }

    // The swept fringe runs just above her eyebrow. Its free end has less
    // travel than the hanging lock at the ear.
    float fringeY = min(359, 311 + .95 * (p.x - 1260));
    float fringe = smoothstep(1260, 1314, p.x) * (1 - smoothstep(1320, 1360, p.x));
    fringe *= 1 - smoothstep(3, 14, abs(p.y - fringeY));
    float templeX = 1342 + 48 * smoothstep(355, 435, p.y);
    float temple = smoothstep(345, 440, p.y) * (1 - smoothstep(450, 480, p.y));
    temple *= 1 - smoothstep(12, 30, abs(p.x - templeX));
    return p - travel.zw * (temple + .32 * fringe);
}

float2 MinaSourcePixel(float2 p, float4 pose, float4 hands)
{
    UNITY_BRANCH
    if (p.y >= 755 && p.y < 850 && p.x >= 1325 && p.x < 1518)
    {
        float indexCurl = MinaFingerWeight(p - float2(1347, 809), float2(.707, -.707));
        float middleCurl = MinaFingerWeight(p - float2(1375, 826), float2(.6, -.8));
        return p - float2(3, -2) * (hands.y * indexCurl)
            - float2(2, -3) * (hands.z * middleCurl);
    }

    UNITY_BRANCH
    if (p.x < 1110 || p.y < 198 || p.y >= 710) return p;

    UNITY_BRANCH
    if (hands.w > 0 && p.x > 1140 && p.x < 1295 && p.y > 443)
        p = MinaLowerReceiver(p, hands.w);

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

    // Move the receiver and fingers together. Rotate the forearm around
    // the planted elbow by a small angle, blending at the wrist and cuff.
    float2 grip = float2(2 * pose.z, -pose.y);
    float2 elbow = p - float2(1176, 690);
    float2 forearm = float2(-elbow.y, elbow.x) * (.018 * pose.z);
    float2 arm = lerp(grip, forearm, smoothstep(580, 665, p.y));
    // Track the receiver bevel during a flinch so it cannot pull down the upper lip.
    float2 bevelPoint = p - float2(-3, 3) * _Blast.w;
    float edge = min(1272, 1244 + .67 * (bevelPoint.y - 452));
    float hand = smoothstep(431, 452, p.y) * (1 - smoothstep(-3, 10, bevelPoint.x - edge));
    motion = lerp(motion, arm, hand);
    float2 source = p - weight * motion;

    // Squeeze in receiver space so the fingertip follows the moving grip.
    UNITY_BRANCH
    if (source.x > 1195 && source.x < 1270 && source.y > 480 && source.y < 514)
    {
        float squeeze = MinaFingerWeight(source - float2(1248, 497), float2(-1, 0));
        source.y -= 2 * hands.x * squeeze;
    }
    return source;
}
