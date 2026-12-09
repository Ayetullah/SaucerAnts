Shader "Hidden/SaucerAnts/Splash"
{
    Properties
    {
            _MainTex ("Saucer and ant sprites", 2D) = "white" {}
        _CleanTex ("Background", 2D) = "white" {}
        _AntMasks ("Ant coverage", 2D) = "black" {}
        _TitleTrack ("Unfilled title", 2D) = "black" {}
        _TitleLit ("Filled title", 2D) = "black" {}
        _MenuHold ("Menu saucer hold", Float) = 0
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _CleanTex, _AntMasks, _TitleTrack, _TitleLit;
            float _Seconds, _FrameWidth, _TitleFill, _MenuHold;
            float4 _TitleBounds;
            static const float2 ArtSize = float2(1086, 1448);
            static const float2 EmitterOrigin = float2(650, 416);

            float2 ArtworkUV(float2 p)
            {
                return float2(p.x / ArtSize.x, 1.0 - p.y / ArtSize.y);
            }

            float2 Rotate(float2 p, float radians)
            {
                float s, c;
                sincos(radians, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            float2 Wind(float2 p, float t)
            {
                float left = (1.0 - smoothstep(110, 350, p.x)) * (1.0 - smoothstep(350, 552, p.y));
                float crown = (1.0 - smoothstep(44, 160, p.y)) * (1.0 - smoothstep(470, 620, p.x));
                float right = smoothstep(737, 1040, p.x) * (1.0 - smoothstep(315, 525, p.y));
                float bank = smoothstep(900, 1040, p.x) * smoothstep(498, 700, p.y);
                float foreground = smoothstep(1100, 1390, p.y) * max(1.0 - smoothstep(100, 340, p.x), smoothstep(820, 1030, p.x));
                float sway = sin(t * 2.3 + p.y * 0.011) * (8 * left + 7 * crown)
                           + sin(t * 2.9 + p.x * 0.007) * (13 * right + 9 * bank)
                           + sin(t * 1.9 + p.x * 0.009) * 13 * foreground;
                return p + float2(sway, sway * (p.x < 560 ? -0.8 : 0.9));
            }

            float3 DrawSaucer(float3 color, float2 p, float hover, float pull)
            {
                float2 art = p - float2(0, hover);
                float horizontal = smoothstep(301, 356, art.x) * (1 - smoothstep(944, 996, art.x));
                float vertical = smoothstep(106, 156, art.y) * (1 - smoothstep(431, 445, art.y));
                float matte = horizontal * vertical;
                if (matte <= 0) return color;
                float3 saucer = tex2D(_MainTex, ArtworkUV(art)).rgb;
                float2 underside = (art - float2(650, 404)) / float2(194, 52);
                float hatch = 1 - smoothstep(0.76, 1, length(underside));
                float cyan = smoothstep(0.02, 0.20, min(saucer.g, saucer.b) - saucer.r);
                float brightness = dot(saucer, float3(0.18, 0.63, 0.19));
                saucer = lerp(saucer, brightness * float3(1, 0.955, 0.88), hatch * cyan * (1 - pull));
                return lerp(color, saucer, matte);
            }

            float3 TakeoffDust(float3 color, float2 p, float2 feet, float t, float seed)
            {
                float age = t - 0.52;
                float2 field = p - feet;
                if (age < 0 || age > 1.21 || abs(field.x) > 91 || field.y > 8 || field.y < -226)
                    return color;

                [unroll]
                for (int grain = 0; grain < 7; grain++)
                {
                    float scatter = sin(seed * 27 + grain * 11.7);
                    float lifetime = 0.49 + 0.09 * grain;
                    float u = saturate((age - grain * 0.037) / lifetime);
                    float2 travel = float2(scatter * (20 + 60 * u), -3 - (124 + scatter * 66) * u * u);
                    float2 offset = (field - travel) / float2(5.2 - 1.55 * u, 3.3 + 2.1 * u);
                    float alpha = (1 - smoothstep(0.1, 1, length(offset))) *
                                  smoothstep(0, 0.19, u) * (1 - smoothstep(0.63, 1, u));
                    float3 grainColor = lerp(float3(0.67, 0.52, 0.34), float3(1, 0.93, 0.77), u);
                    color = lerp(color, grainColor, alpha * 0.86);
                }
                return color;
            }

            float3 DrawArticulatedAnt(float3 color, float2 local, float clock, float effort, float orange, float mirror);

            float3 LiftAnt(float3 color, float2 p, float2 emitter, float2 center, float2 halfSize,
                           float entryX, float delay, float flightTime, float facing)
            {
                float t = _Seconds - delay;
                float run = smoothstep(0, 0.51, t);
                float brace = smoothstep(0.35, 0.54, t) * (1 - smoothstep(0.56, 0.76, t));
                float u = saturate((t - 0.54) / flightTime);
                float rise = u * u * (1.65 - 0.65 * u);
                float walkStride = sin(t * 23) * smoothstep(0, 0.16, t) * (1 - smoothstep(0.34, 0.53, t));
                float2 ground = lerp(center, float2(entryX, center.y - 24), run);
                float side = entryX - emitter.x;
                float drift = side * (0.44 * sin(rise * UNITY_PI) * (1 - rise));
                float2 position = lerp(ground, emitter - float2(0, 27), rise);
                position.x += drift + (4 + halfSize.x * 0.09) * sin(t * 6.1 + delay * 7) * sin(rise * UNITY_PI);
                position.y += brace * 6 - abs(walkStride) * 6;
                float size = 1 / (1 + 1.30 * rise);
                float swing = sin(t * 6.4 + delay * 3) * sin(rise * UNITY_PI);
                float bankDirection = entryX > center.x && facing > 0 ? 1 : -1;
                float lean = bankDirection * smoothstep(0.002, 0.51, rise) * (0.69 + abs(side) * 0.002)
                             + 0.19 * swing + walkStride * 0.05;
                float squash = 1 - 0.11 * brace + 0.07 * sin(rise * UNITY_PI);
                float2 local = Rotate(p - position, lean) / (size * float2(1, squash));
                float turn = facing < 0 ? cos(smoothstep(0.04, 0.31, t) * UNITY_PI) : 1;
                local.x /= (turn < 0 ? -1 : 1) * max(abs(turn), 0.26);
                float2 shadowExtent = halfSize * lerp(float2(0.70, 0.18), float2(1.1, 0.42), rise);
                float2 shadow = (p - ground - float2(4, halfSize.y * 0.59)) / shadowExtent;
                color *= 1 - 0.25 * exp(-dot(shadow, shadow)) * (1 - smoothstep(0, 0.29, rise));
                color = TakeoffDust(color, p, ground + float2(0, halfSize.y * 0.66), t, delay);
                float opening = smoothstep(emitter.y - 1, emitter.y + 9, p.y);
                float3 original = color;
                if (all(abs(local) <= halfSize))
                {
                    float legs = smoothstep(3, halfSize.y * .82, local.y);
                    float2 uv = ArtworkUV(local + center + legs * float2(walkStride * 5, brace * 3));
                    float3 sprite = tex2D(_MainTex, uv).rgb;
                    original = lerp(color, sprite, tex2D(_AntMasks, uv).g * opening);
                }
                if (halfSize.x < 55 || rise < .07 || any(abs(local) > 108)) return original;
                float3 jointed = DrawArticulatedAnt(color, local, t + delay, sin(rise * UNITY_PI),
                    center.x < 800 ? 1 : 0, 1);
                return lerp(original, lerp(color, jointed, opening), smoothstep(.07, .22, rise));
            }

            float DustHash(float2 cell)
            {
                return frac(sin(dot(cell, float2(57.18, 36.76))) * 43758.5453);
            }

            float3 DrawPullAtmosphere(float3 color, float2 p, float2 emitter, float pull)
            {
                float depth = p.y - emitter.y;
                if (depth < -42 || depth > 655 || abs(p.x - emitter.x) > 420 || pull <= 0)
                    return color;

                float across = p.x - emitter.x;
                float width = lerp(61, 221, saturate(depth / 560));
                float x = (across + 5 * sin(depth * 0.009 + _Seconds * 2.3)) / width;
                float air = exp(-2.15 * x * x) * smoothstep(-9, 38, depth) * (1 - smoothstep(426, 640, depth));
                float shafts = 0.88 + 0.12 * sin(x * 14 + depth * 0.004 - _Seconds * 2);
                float2 mouth = (p - emitter - float2(0, 2)) / float2(82, 23);
                float glow = exp(-dot(mouth, mouth) * 1.45) * 0.38;
                float mist = 0.23 * air * shafts * lerp(1, 0.66, saturate(depth / 640));
                float3 lit = lerp(color, float3(0.46, 0.84, 1), mist * pull);
                lit += (1 - lit) * float3(0.36, 0.74, 1) * (mist * 0.66 + glow) * pull;

                // Let the dust drift beyond the blue center as the air stirs.
                float plume = exp(-1.2 * across * across / (width * width * 2.6))
                            * smoothstep(32, 117, depth) * (1 - smoothstep(520, 655, depth));
                float column = (across + 35 * sin(depth * 0.010 + _Seconds * 1.6)) / 43;
                float lane = DustHash(float2(floor(column), 11));
                float row = (depth + _Seconds * lerp(99, 241, lane)) / lerp(45, 94, lane) + lane * 21;
                float seed = DustHash(float2(floor(column), floor(row)));
                float2 grit = (frac(float2(column, row)) - float2(0.24 + 0.52 * seed, 0.24 + 0.49 * lane))
                              * float2(43, lerp(45, 94, lane));
                float alpha = (1 - smoothstep(0.7, 2.6 + seed * 2.4, length(grit))) *
                              smoothstep(0.24, 0.85, seed) * plume * pull;
                float3 dustColor = lerp(float3(0.72, 0.60, 0.43), float3(1, 0.96, 0.86), lane);
                return lerp(lit, dustColor, alpha * 0.80);
            }

            float3 DrawWatchingAnt(float3 color, float2 p)
            {
                if (p.x < 35 || p.x > 644 || p.y < 570 || p.y > 1243) return color;

                // Bend the upper body and antennae while keeping the feet on the same stones.
                float attention = smoothstep(0.66, 1.45, _Seconds);
                float tracking = smoothstep(1.60, 3.60, _Seconds);
                float upper = 1.0 - smoothstep(812, 961, p.y);
                float tilt = 0.04 * attention + 0.045 * tracking + 0.02 * sin(_Seconds * 5) * attention;
                if (_MenuHold > 0.5)
                {
                    attention = 0.66 + 0.32 * sin(_Seconds * 2.6);
                    tracking = 0.48 + 0.42 * sin(_Seconds * 1.46 + 1.3);
                    tilt = 0.10 * sin(_Seconds * 1.46) + 0.026 * sin(_Seconds * 4.9);
                }
                float2 neck = float2(402, 875);
                float2 local = neck + Rotate(p - neck, tilt * upper);
                local -= upper * float2(13 * attention + 7 * tracking, -3 * attention - 5 * tracking);
                float antenna = 1.0 - smoothstep(658, 778, local.y);
                local.x += 13 * antenna * sin(5.5 * _Seconds + local.x * 0.022);
                local.y += 7 * antenna * cos(6.1 * _Seconds + local.x * 0.019);
                if (_MenuHold > 0.5)
                {
                    float foreleg = smoothstep(423, 507, local.x) * smoothstep(914, 966, local.y) *
                        (1 - smoothstep(1030, 1089, local.y));
                    local.y += foreleg * (7 + 7 * sin(_Seconds * 4.6));
                    local.x += foreleg * sin(_Seconds * 3.6) * 8;
                }
                float2 uv = ArtworkUV(local);
                return lerp(color, tex2D(_MainTex, uv).rgb, tex2D(_AntMasks, uv).r);
            }

            float LegDistance(float2 p, float2 start, float2 end)
            {
                float2 link = end - start;
                return length(p - start - link * saturate(dot(p - start, link) / dot(link, link)));
            }

            float BodyMatte(float2 p, float2 center, float2 extent, float angle)
            {
                return 1 - smoothstep(0.84, 1.14, length(Rotate(p - center, angle) / extent));
            }

            float3 DrawSuspendedAnt(float3 color, float2 p, float2 emitter, float2 offset,
                                    float phase, float size, float orange, float mirror)
            {
                float clock = _Seconds + phase;
                float effort = smoothstep(0.1, 0.96, 0.5 + 0.5 * sin(clock * 2.45));
                float side = offset.x < 0 ? -1 : 1;
                float2 center = emitter + offset + float2(7 * sin(clock * 2.3) + side * effort * 13,
                    12 * sin(clock * 1.75 + 0.7) + effort * 9);
                if (any(abs(p - center) > size * 108)) return color;
                float bank = 0.21 * sin(clock * 2.6) + side * effort * 0.19;
                float2 local = Rotate(p - center, bank) / size;
                return DrawArticulatedAnt(color, local, clock, effort, orange, mirror);
            }

            float3 DrawArticulatedAnt(float3 color, float2 local, float clock, float effort, float orange, float mirror)
            {
                local.x *= mirror;
                float direction = lerp(-1, 1, orange);
                float2 thorax = float2(lerp(4, -4, orange), 1);
                float3 legTint = lerp(float3(0.10, 0.34, 0.42), float3(0.69, 0.36, 0.14), orange);

                // Each leg keeps the same two segment lengths as it folds and reaches.
                [unroll]
                for (int leg = 0; leg < 6; leg++)
                {
                    float pair = (leg % 3) - 1;
                    float far = leg < 3 ? 1 : 0;
                    float pulse = sin(clock * (10.0 + 2.0 * far) + pair * 1.15 + far * 2.15);
                    float curl = cos(clock * (10.0 + 2.0 * far) + pair * 0.9 + far * 2.15);
                    float2 root = thorax + float2(direction * pair * 10, 4 - far * 3);
                    float hip = -direction * pair * .52 + (far ? .97 : -.62) + pulse * (.18 + effort * .33);
                    float knee = hip - (far ? .89 : -.82) + curl * (.21 + effort * .42);
                    float2 joint = root + Rotate(float2(0, 19 - far * 5), hip);
                    float2 foot = joint + Rotate(float2(0, 23 - far * 5), knee);
                    float width = lerp(2.3, 1.5, far);
                    float distance = min(LegDistance(local, root, joint), LegDistance(local, joint, foot) + .32);
                    float alpha = 1 - smoothstep(width * .50, width + 1, distance);
                    float highlight = 1 - smoothstep(.24, width, distance);
                    color = lerp(color, lerp(legTint, float3(0.83, 0.87, 0.65), highlight * .36),
                        alpha * lerp(.95, .66, far));
                }

                float2 source = lerp(float2(904, 987), float2(703, 921), orange);
                float2 head = lerp(float2(-17, -8), float2(25, -10), orange);
                float2 abdomen = lerp(float2(34, 16), float2(-43, 11), orange);
                float matte = max(BodyMatte(local, head, float2(17, 13), direction * -.36),
                    BodyMatte(local, thorax, float2(21, 12), direction * -.36));
                matte = max(matte, BodyMatte(local, abdomen, float2(26, 14), direction * -.64));
                float antennae = smoothstep(-68, -60, local.y) * (1 - smoothstep(-20, -13, local.y)) *
                    smoothstep(-6, 8, direction * local.x) * (1 - smoothstep(68, 78, direction * local.x));
                float2 sample = local;
                sample.x += antennae * sin(clock * 8) * 3;
                float2 uv = ArtworkUV(sample + source);
                float3 sprite = tex2D(_MainTex, uv).rgb;
                sprite = lerp(sprite, float3(0.50, 0.83, 0.94), 0.09);
                return lerp(color, sprite, tex2D(_AntMasks, uv).g * max(matte, antennae));
            }

            float3 DrawTitle(float3 color, float2 screen)
            {
                float2 local = (screen - _TitleBounds.xy) / max(_TitleBounds.zw, 0.001);
                if (any(local < 0) || any(local > 1)) return color;

                // The textures share one fixed pixel grid. Only the color mask moves.
                float2 uv = float2(local.x, 1 - local.y);
                float edge = lerp(0.046, 0.954, _TitleFill);
                float feather = 0.009;
                float blend = 1 - smoothstep(edge - feather, edge + feather, local.x);
                blend = _TitleFill <= 0 ? 0 : (_TitleFill >= 1 ? 1 : blend);
                float4 track = tex2D(_TitleTrack, uv);
                float4 fill = tex2D(_TitleLit, uv);
                float4 logo = lerp(track, fill, blend);
                return lerp(color, logo.rgb, logo.a);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 screen = float2(i.uv.x, 1.0 - i.uv.y);
                float lower = max(0, screen.y - .72);
                float artY = _MenuHold > 0.5 ? 0.016 + screen.y * 0.969 : screen.y / .87 - 2 * lower * lower;
                float2 p = float2(0.5 + (screen.x - 0.5) * _FrameWidth, artY) * ArtSize;
                float3 color = tex2D(_CleanTex, ArtworkUV(Wind(p, _Seconds))).rgb;
                float hover = 5 * sin(_Seconds * 2.35);
                float2 emitter = EmitterOrigin + float2(0, hover);
                if (_MenuHold > 0.5)
                {
                    float strength = 0.87 + 0.09 * sin(_Seconds * 2.8);
                    color = DrawSaucer(color, p, hover, strength);
                    color = DrawPullAtmosphere(color, p, emitter, strength);
                    float depth = p.y - emitter.y;
                    float radius = lerp(71, 166, saturate(depth / 408));
                    float cone = (1 - smoothstep(0.52, 1.0, abs(p.x - emitter.x) / radius)) *
                        smoothstep(7, 32, depth) * (1 - smoothstep(351, 476, depth));
                    color = lerp(color, float3(0.35, 0.94, 1.0), cone * strength * 0.32);
                    color = DrawSuspendedAnt(color, p, emitter, float2(-13, 132), 1.2, 0.67, 0, -1);
                    color = DrawSuspendedAnt(color, p, emitter, float2(60, 237), 3.4, 0.89, 0, 1);
                    color = DrawSuspendedAnt(color, p, emitter, float2(-47, 342), 0.2, 0.90, 1, 1);
                    float2 ground = (p - float2(291, 1131)) / float2(143, 28);
                    color *= 1.0 - exp(-dot(ground, ground)) * 0.23;
                    return fixed4(DrawWatchingAnt(color, p), 1.0);
                }
                float pull = smoothstep(1.20, 1.52, _Seconds) * (1 - smoothstep(3.78, 4.10, _Seconds));
                color = DrawSaucer(color, p, hover, pull);
                color = DrawPullAtmosphere(color, p, emitter, pull);
                float2 shadow = (p - float2(291, 1131)) / float2(143, 28);
                color *= 1.0 - exp(-dot(shadow, shadow)) * 0.23;
                color = LiftAnt(color, p, emitter, float2(574, 870), float2(38, 28), 593, 0.92, 1.73, 1);
                color = LiftAnt(color, p, emitter, float2(796, 829), float2(47, 33), 744, 1.08, 1.84, -1);
                color = LiftAnt(color, p, emitter, float2(703, 921), float2(78, 56), 585, 1.23, 2.00, -1);
                color = LiftAnt(color, p, emitter, float2(904, 987), float2(57, 48), 758, 1.44, 1.96, 1);
                color = DrawWatchingAnt(color, p);

                float shade = smoothstep(0.65, 0.98, screen.y) * 0.96;
                color = lerp(color, float3(0.035, 0.11, 0.14), shade);
                return fixed4(DrawTitle(color, screen), 1.0);
            }
            ENDCG
        }
    }
}
