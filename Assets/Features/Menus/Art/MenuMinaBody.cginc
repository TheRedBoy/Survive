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
    // Keep the books clear of the wrist. The cable moves with its plug
    // then compresses toward the desk alongside the planted forearm.
    float wrist = smoothstep(550, 588, p.y);
    float left = smoothstep(1140 + 26 * wrist, 1160 + 25 * wrist, p.x);
    float cuff = lerp(574, 634, smoothstep(1178, 1235, p.x));
    float blend = smoothstep(cuff, 698, p.y);
    float2 elbow = p - float2(1176, 690);
    float2 forearm = float2(-elbow.y, elbow.x) * (wristTravel.x / 106);
    travel = lerp(travel, forearm, blend);
    return p - travel * (left * (1 - smoothstep(655, 707, p.y)));
}

float2 MinaSourcePixel(float2 p, float4 pose, float4 hands, out float2 receiver)
{
    receiver = p;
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

    // Keep the duck inside the painted outline. Stretching the bright rim
    // also pulls the window frame and the fire behind it into the hair.
    float inside = smoothstep(25, 50, p.y - top);
    float cheek = smoothstep(1190, 1223, p.x);
    float duck = inside * max(cheek, smoothstep(405, 449, p.y));
    pose += (_Blast.w * duck) * float4(-1, -3, -1.5, 3);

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

    float2 body = p - weight * motion;
    UNITY_BRANCH
    if (p.x <= 1140 || p.x >= 1295 || p.y <= 430) return body;

    // Keep the forearm and grip on a separate sampling path. Lowering the
    // radio must never change where we sample the face or the scarf.
    float2 q = hands.w > 0 ? MinaLowerReceiver(p, hands.w) : p;
    float2 grip = float2(2 * pose.z, -pose.y);
    float2 elbow = q - float2(1176, 690);
    float2 forearm = float2(-elbow.y, elbow.x) * (.018 * pose.z);
    float2 arm = lerp(grip, forearm, smoothstep(580, 665, q.y));
    receiver = q - arm * (1 - smoothstep(603, 710, q.y));
    if (receiver.x > 1195 && receiver.x < 1270 && receiver.y > 480 && receiver.y < 514)
    {
        float squeeze = MinaFingerWeight(receiver - float2(1248, 497), float2(-1, 0));
        receiver.y -= 2 * hands.x * squeeze;
    }

    // Below the fingers the sleeve rejoins the jacket at the planted elbow.
    float sleeveBlend = smoothstep(1140, 1160, p.x) * (1 - smoothstep(1273, 1295, p.x));
    return lerp(body, receiver, sleeveBlend * smoothstep(553, 585, p.y));
}

// Signed inset of the microphone cap, grille and gripping hand. Trace the
// painted contour in receiver coordinates so the matte rotates with it.
float ReceiverInset(float2 p)
{
    float top = max(450.4, 451.6 - .21 * (p.x - 1220));
    top = max(top, 456.8 - .49 * (p.x - 1200));
    float cap = min(p.y - top, .83 * (p.x - 1191) + .55 * (p.y - 462));
    float left = 1185.4 + .011 * (p.y - 479) * (p.y - 479);
    left = min(left, max(1177, 1190 - 1.15 * (p.y - 502)));
    float right = min(1239 + 1.8 * (p.y - 451), 1246 + .63 * (p.y - 455));
    right = min(right, 1272);
    return min(cap, min(p.x - left, right - p.x));
}

half3 CompositeReceiver(half3 art, float2 body, float2 receiver)
{
    float front = ReceiverInset(receiver);
    float cover = smoothstep(-.8, .8, front);
    cover = max(cover, smoothstep(515, 545, receiver.y) *
        smoothstep(1140, 1160, receiver.x) * (1 - smoothstep(1272, 1295, receiver.x)));

    // Continue the painted scarf fold through the part hidden in the atlas.
    // The fold follows the portrait, even when the grip passes in front.
    float hole = smoothstep(-2, -.3, ReceiverInset(body));
    if (hole > 0 && cover < 1)
    {
        float depth = max(0, body.y - 448);
        float2 fold = float2(body.x - depth * (.42 + .003 * depth), 448 - .08 * depth);
        fold.x = clamp(fold.x, 1196, 1239 - .05 * depth);
        half3 cloth = MinaArtSample(fold);
        half3 wall = MinaArtSample(float2(1157 + .45 * (body.x - 1177), body.y));
        cloth = lerp(wall, cloth, smoothstep(1186, 1216, body.x));
        half3 jacket = MinaArtSample(float2(1280 + .22 * max(-20, body.x - 1250), 534 + .46 * (body.y - 506)));
        float hem = body.y - .54 * max(-10, body.x - 1250);
        cloth = lerp(cloth, jacket, smoothstep(485, 520, hem));
        art = lerp(art, cloth * lerp(.45, .92, smoothstep(0, 12, -front)), hole);
    }
    return lerp(art, MinaArtSample(receiver), cover);
}
