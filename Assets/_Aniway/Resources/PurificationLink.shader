Shader "AniWay/PurificationLink"
{
    Properties
    {
        [HideInInspector] _LinkLength ("Link Length", Float) = 1.6
        [HideInInspector] _LinkWidth ("Link Width", Float) = 0.34
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float _LinkLength;
            float _LinkWidth;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            float Stroke(float distanceToCenter, float radius, float smoothing)
            {
                return 1.0 - smoothstep(radius - smoothing, radius + smoothing, distanceToCenter);
            }

            float4 Over(float4 under, float3 color, float opacity)
            {
                return float4(color * opacity, opacity) + under * (1.0 - opacity);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                const float Tau = 6.2831853;
                const float3 Gold = float3(1.0, 0.75, 0.40);
                const float3 Ivory = float3(1.0, 0.97, 0.88);

                float along = saturate(input.uv.x);
                float linkLength = max(_LinkLength, 0.001);
                float x = along * linkLength;
                float y = (input.uv.y - 0.5) * _LinkWidth;
                float aa = clamp(fwidth(y) * 0.55, 0.001, 0.008);
                float taper = sqrt(saturate(sin(along * 3.14159265)));
                float angle = (x * 1.20 - _Time.y * 1.38) * Tau;
                float depth = cos(angle);
                float filamentY = sin(angle) * 0.087 * taper;
                float filament = Stroke(abs(y - filamentY), 0.009, aa);

                const float ParticleSpacing = 0.132;
                float cell = floor(x / ParticleSpacing);
                float seed = frac(cell * 0.618034 + 0.27);
                float centerX = (cell + lerp(0.34, 0.66, seed)) * ParticleSpacing;
                float spin = (_Time.y * lerp(0.94, 1.33, seed) + seed) * Tau;
                float sparkDepth = cos(spin);
                float sparkY = sin(spin) * lerp(0.063, 0.132, seed);
                float twinkle = pow(0.5 + 0.5 * cos((_Time.y * 2.7 + seed * 3.3) * Tau), 3.0);
                float sparkDistance = length(float2(x - centerX, y - sparkY));
                float spark = Stroke(sparkDistance, 0.011, aa) * step(centerX + 0.014, linkLength);

                float ends = smoothstep(0.0, 0.018, min(x, linkLength - x));
                float4 color = float4(0.0, 0.0, 0.0, 0.0);
                color = Over(color, Gold, filament * step(depth, 0.0) * 0.36);
                color = Over(color, Gold, spark * step(sparkDepth, 0.0) * (0.12 + 0.31 * twinkle));
                color = Over(color, Ivory, 0.93 * Stroke(abs(y), 0.022, aa));
                color = Over(color, lerp(Gold, Ivory, 0.52), filament * step(0.0, depth) * 0.76);
                color = Over(color, Ivory, spark * step(0.0, sparkDepth) * (0.30 + 0.68 * twinkle));
                return color * ends;
            }
            ENDCG
        }
    }
}
