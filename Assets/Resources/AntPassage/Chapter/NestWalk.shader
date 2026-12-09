Shader "Hidden/SaucerAnts/NestWalk"
{
    Properties
    {
        _MainTex ("Nest scene", 2D) = "white" {}
        _AntArt ("Ant illustration", 2D) = "white" {}
        _AntMasks ("Ant coverage", 2D) = "black" {}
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

            sampler2D _MainTex, _AntArt, _AntMasks;
            float _Seconds, _AmbientSeconds, _FrameWidth;
            static const float2 ArtSize = float2(1086, 1448);
            static const float2 AntFoot = float2(350, 1157);
            static const float2 NestCenter = float2(691, 869);
            static const float2 NestRadius = float2(86, 74);

            float2 ArtUV(float2 p)
            {
                return float2(p.x / ArtSize.x, 1 - p.y / ArtSize.y);
            }

            float2 Rotate(float2 p, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            float2 Breeze(float2 p)
            {
                float edge = max(1 - smoothstep(92, 315, p.x), smoothstep(780, 1020, p.x));
                float leaves = edge * (1 - smoothstep(185, 509, p.y));
                float sway = leaves * sin(_AmbientSeconds * 2.9 + p.y * 0.015) * 9;
                return p + float2(sway, sway * 0.7);
            }

            float NestOpening(float2 p)
            {
                float2 arch = (p - NestCenter) / NestRadius;
                // Follow the roof and sidewalls while leaving the path across the threshold open.
                arch.y = min(arch.y, 0);
                arch.x += arch.y * 0.06;
                return 1 - smoothstep(0.95, 1.01, length(arch));
            }

            float3 WalkToNest(float3 color, float2 p)
            {
                float travel = smoothstep(0.03, 1.68, _Seconds);
                float depth = smoothstep(0.78, 1, travel);
                float2 start = float2(354, 1219);
                float2 firstBend = float2(501, 1194);
                float2 secondBend = float2(661, 1006);
                float2 end = float2(698, 880);
                float2 a = lerp(start, firstBend, travel);
                float2 b = lerp(firstBend, secondBend, travel);
                float2 c = lerp(secondBend, end, travel);
                float2 ground = lerp(lerp(a, b, travel), lerp(b, c, travel), travel);

                float phase = travel * (37 + 12 * travel);
                float stride = smoothstep(0.05, 0.25, _Seconds) * (1 - smoothstep(0.89, 1, travel));
                // One perspective curve keeps the ant larger along the path and through the entrance.
                float perspective = travel * travel * (2 - travel);
                float size = lerp(0.69, 0.14, perspective);
                float2 shadow = (p - ground - float2(-49 * size, 5 * size)) / (float2(147, 28) * size);
                color *= 1 - 0.25 * exp(-dot(shadow, shadow)) * (1 - smoothstep(0.77, 0.94, travel));
                float2 pivot = ground - float2(0, 6.5 * size * abs(sin(phase)) * stride);
                float tilt = -0.05 * travel + 0.017 * sin(phase) * stride;
                float2 local = AntFoot + Rotate(p - pivot, tilt) / size;
                if (local.x < 28 || local.x > 628 || local.y < 584 || local.y > 1260)
                    return color;

                float feet = smoothstep(966, 1200, local.y) * stride;
                float antenna = 1 - smoothstep(658, 783, local.y);
                float step = sin(phase + local.x * 0.021);
                local.x += feet * step * 30 + antenna * sin(phase * 0.28 + local.x * 0.024) * 12 * stride;
                local.y += feet * max(0, -step) * 16 + antenna * sin(phase * 0.23) * 6 * stride;

                float2 uv = ArtUV(local);
                float behindRim = smoothstep(0.76, 0.84, travel);
                float occlusion = lerp(1, NestOpening(p), behindRim);
                float fade = (1 - smoothstep(0.90, 1, travel)) * occlusion;
                float3 ant = tex2D(_AntArt, uv).rgb * lerp(1, float3(0.43, 0.40, 0.35), depth);
                return lerp(color, ant, tex2D(_AntMasks, uv).r * fade);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 screen = float2(i.uv.x, 1 - i.uv.y);
                float zoom = lerp(1, 0.93, smoothstep(0, 1.65, _Seconds));
                // Ease the lower edge into the last painted row instead of sampling beyond the illustration.
                float lower = max(0, screen.y - .72);
                float2 uv = float2(0.52 + (screen.x - 0.5) * _FrameWidth, screen.y / .87 - 2 * lower * lower);
                float2 p = lerp(float2(0.59, 0.63), uv, zoom) * ArtSize;
                float3 color = tex2D(_MainTex, ArtUV(Breeze(p))).rgb;
                color = WalkToNest(color, p);
                float shade = smoothstep(0.67, 1, screen.y) * 0.92;
                return fixed4(lerp(color, float3(0.045, 0.10, 0.12), shade), 1);
            }
            ENDCG
        }
    }
}
