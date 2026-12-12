Shader "SaucerAnts/Toony Ant Shell"
{
    Properties
    {
        [NoScaleOffset] _Ramp ("TCP2 lighting ramp", 2D) = "gray" {}
        _RampOffset ("Ramp offset", Range(-0.5, 0.5)) = 0.09
        _RampScale ("Ramp scale", Range(0.2, 2)) = 1.05
        _SColor ("Shadow tint", Color) = (0.35, 0.32, 0.39, 1)
        [HDR] _HColor ("Highlight tint", Color) = (1.08, 1.06, 1.02, 1)
        _Gloss ("Gloss", Range(0, 1)) = 0.46
        [HideInInspector] _PoseTint ("Pose tint", Vector) = (1, 1, 1, 1)
    }

    SubShader
    {
        Cull Back ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Ramp;
            half _RampOffset, _RampScale, _Gloss;
            half4 _SColor, _HColor;
            half4 _PoseTint;

            struct Vertex
            {
                float4 position : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                half4 color : COLOR;
            };

            // Textured ramp from Toony Colors Pro+Mobile 2 Hybrid 2.
            // (c) 2014-2023 Jean Moreno.
            half3 CalculateRamp(half ndlWrapped)
            {
                half3 ramp = tex2D(_Ramp, _RampOffset + ((ndlWrapped.xx - 0.5) * _RampScale) + 0.5).rgb;
                return ramp;
            }

            Varyings vert(Vertex input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.normal = input.normal;
                // Only shell parts use the palette. The eyes retain their authored colors.
                half usePalette = step(2.0h, input.color.a);
                output.color = half4(input.color.rgb * lerp(1.0h, _PoseTint.rgb, usePalette),
                    input.color.a - 2.0h * usePalette);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                const half3 light = half3(-0.42, 0.59, 0.69);
                half wrapped = saturate(dot(normal, light) * 0.8 + 0.2);
                half3 lighting = lerp(_SColor.rgb, _HColor.rgb, CalculateRamp(wrapped));
                const half3 view = half3(0, 0, 1);
                half glint = smoothstep(0.81, 0.97, dot(normal, normalize(light + view)));
                half rim = smoothstep(0.68, 0.98, 1 - saturate(normal.z));
                half3 shell = input.color.rgb * lighting + half3(1, 0.91, 0.72) * (_Gloss * glint * input.color.a);
                return half4(shell + rim * input.color.rgb * 0.13, 1);
            }
            ENDCG
        }
    }
}
