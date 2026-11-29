Shader "AniWay/AnimalAttackTelegraph"
{
    Properties
    {
        _Body ("Warning color", Color) = (.968627, .152941, .168627, 1)
        _Area ("Half width, half height, half angle, shape", Vector) = (1, 1, 0, 0)
        _FillDuration ("Fill duration", Float) = 0
        _BossPreview ("Boss preview", Float) = 0
        _SmoothFill ("Smooth fill", Float) = 0
        _DroneWarning ("Drone warning", Float) = 0
        _State ("Progress, release, padding, element", Vector) = (0, -1, .4, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Body;
                float4 _Area;
                float4 _State;
                float _FillDuration;
                float _BossPreview;
                float _SmoothFill;
                float _DroneWarning;
            CBUFFER_END

            static const half3 WarningGlowTint = half3(1.0, 0.40, 0.44);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionInArea : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.positionInArea = positionOS.xy * 2.0 * (_Area.xy + _State.z);
                return output;
            }

            float SoftBand(float distance, float width)
            {
                float t = distance / width;
                return exp2(-t * t);
            }

            float GrainHash(float2 cell)
            {
                float v = frac(dot(cell, float2(0.1031, 0.11369)));
                return frac(v * (v + 33.33) * (v + 1.917));
            }

            half4 ChargeStreaks(float2 positionInArea, float gap, float mask, int element)
            {
                const float cellSize = 0.34;
                float band = smoothstep(0.005, 0.05, gap) * (1.0 - smoothstep(0.117, 0.32, gap));
                float2 cellPosition = (positionInArea + float2(0.044, -0.126)) / cellSize;
                float aa = clamp(length(fwidth(cellPosition)) * 0.44, 0.038, 0.10);
                if (band <= 0.0 || mask <= 0.0) return half4(0.0, 0.0, 0.0, 0.0);
                float2 cell = floor(cellPosition);
                float seed = GrainHash(cell);
                if (seed < 0.49) return half4(0.0, 0.0, 0.0, 0.0);

                float2 jitter = float2(GrainHash(cell + float2(13.3, 2.9)), GrainHash(cell + float2(4.1, 27.7)));
                float2 local = frac(cellPosition) - 0.5 - (jitter - 0.5) * 0.26;
                float sine, cosine;
                sincos((seed - 0.5) * 5.5, sine, cosine);
                float2 along = float2(cosine, sine);
                float x = dot(local, along);
                float y = dot(local, float2(-sine, cosine));

                // IDs match the Element enum in Common/Element.cs.
                float bend;
                half3 tint;
                switch (element)
                {
                    case 1: bend = 0.81; tint = half3(1.0, 0.27, 0.102); break;
                    case 2: bend = 1.22; tint = half3(0.275, 0.638, 0.974); break;
                    case 3: bend = 0.96; tint = half3(0.76, 0.447, 0.236); break;
                    case 4: bend = 1.15; tint = half3(0.359, 0.796, 0.647); break;
                    case 5: bend = 0.63; tint = half3(1.0, 0.745, 0.209); break;
                    default: bend = 0.78; tint = half3(0.442, 0.788, 0.17); break;
                }

                // Tapered curved traces read as part of the ground instead of raised geometry.
                float span = 0.09 + 0.19 * smoothstep(0.56, 0.96, seed);
                float curve = x * (abs(x) * bend - 0.18);
                float taper = saturate(1.0 - abs(x) / span);
                float ribbon = 1.0 - smoothstep(-aa, aa, abs(y - curve) - (0.024 + 0.028 * taper));
                float tip = 1.0 - smoothstep(span - 0.047, span + 0.049, abs(x));
                half3 lightTint = lerp(half3(1.0, 0.315, 0.375), tint, 0.32);
                if (_BossPreview > 0.5) lightTint = WarningGlowTint;
                float detail = ribbon * tip * (0.19 + 0.26 * seed);
                return half4(lightTint, detail * band * mask);
            }

            float LineFractures(float2 positionInArea, float gap, float extent)
            {
                float tail = 1.0 - smoothstep(0.189, 0.68, gap);
                float age = max(0.0, gap) * _FillDuration / extent;
                float lifetime = 1.0 - smoothstep(0.025, 0.17, age);
                float2 uv = (positionInArea + float2(0.12, 0.07)) / float2(0.27, min(0.22, _Area.y * 0.9));
                float aa = clamp(length(fwidth(uv)) * 0.28, 0.04, 0.12);
                if (gap <= 0.0 || tail <= 0.0 || lifetime <= 0.0) return 0.0;

                float2 cell = floor(uv);
                float seed = GrainHash(cell + float2(0.317, 0.719));
                float shape = GrainHash(cell + float2(4.1, 27.7));
                float density = smoothstep(0.15, 0.27, seed - 0.64 * (1.0 - tail));

                // Floor-anchored cracks are exposed as the front passes each cell.
                float2 local = frac(uv) - 0.5 - (float2(seed, shape) - 0.5) * 0.29;
                float sine, cosine;
                sincos((shape - 0.5) * 5.25, sine, cosine);
                float x = dot(local, float2(cosine, sine));
                float y = dot(local, float2(-sine, cosine));
                float span = lerp(0.18, 0.33, shape);
                float zig = abs(x + 0.08) * 0.58 - abs(x - 0.11) * 0.49;
                float spine = max(abs(y - zig) - 0.031, abs(x) - span);
                float fork = max(abs(y - (x * 0.75 + 0.063)) - 0.022, max(-x - 0.055, x - 0.19));
                float crack = 1.0 - smoothstep(-aa, aa, min(spine, fork));
                float2 chipPoint = float2(x + 0.12, y - 0.12);
                float chipDistance = max(chipPoint.y - 0.053,
                                         max(-chipPoint.y + chipPoint.x * 0.85 - 0.058,
                                             -chipPoint.y - chipPoint.x * 0.66 - 0.042));
                float chip = 1.0 - smoothstep(-aa, aa, chipDistance);
                return (0.31 * crack + 0.22 * chip) * tail * lifetime * density * smoothstep(0.007, 0.054, gap);
            }

            half FillRetention(float progress, float normalizedDistance)
            {
                // Fade the fill by how long ago the front reached this point.
                float age = max(0.0, progress - normalizedDistance) * _FillDuration;
                return 1.0 - 0.46 * smoothstep(0.06, 0.39, age);
            }

            void ShapeDistances(float2 positionInArea, out float boundary, out float distance, out float extent)
            {
                float radius = _Area.x;
                float radial = length(positionInArea);
                boundary = radius - radial;
                distance = radial;
                extent = radius;
                if (_Area.w == 1.0)
                {
                    boundary = min(_Area.x - abs(positionInArea.x), _Area.y - abs(positionInArea.y));
                    distance = positionInArea.x + _Area.x;
                    extent = 2.0 * _Area.x;
                }
                else if (_Area.w == 2.0 && _Area.z < 3.14159)
                {
                    float angle = atan2(abs(positionInArea.y), positionInArea.x + 0.00001);
                    float side = sin(clamp(_Area.z - angle, -1.5708, 1.5708)) * radial;
                    boundary = min(boundary, side);
                }
            }

            half3 BossPreviewGlow(float2 positionInArea, float boundary, float gap, float mask,
                                  float reveal, float lightEnvelope, float narrowLine)
            {
                float width = clamp(min(_Area.x, _Area.y), 0.12, 0.65);
                float inset = min(0.13, width * 0.30);
                float warningPeak = smoothstep(0.30, 0.86, _State.x)
                                  * (1.0 - smoothstep(0.91, 0.995, _State.x));

                // Use the leading edge as the highlight and keep the secondary glow inside the hit area.
                float leadingEdge = SoftBand(gap - lerp(0.06, 0.13, narrowLine), lerp(0.10, 0.20, narrowLine))
                                  * smoothstep(-0.075, 0.025, gap) * lightEnvelope;
                float innerLight = SoftBand(boundary - inset, max(0.048, width * 0.17))
                                 * reveal * (0.025 + 0.085 * warningPeak);

                float segments = ceil(clamp(_Area.x * 14.0, 12.0, 72.0));
                float angle = atan2(positionInArea.y, positionInArea.x + 0.00001);
                float lane = angle * (segments / 6.2831853);
                if (_Area.w == 1.0)
                {
                    float2 distanceToEdge = _Area.xy - abs(positionInArea);
                    lane = (distanceToEdge.x < distanceToEdge.y ? positionInArea.y : positionInArea.x) * 5.2;
                }
                float dashAA = clamp(fwidth(lane), 0.04, 0.19);
                float dash = 1.0 - smoothstep(0.12, 0.12 + dashAA, abs(frac(lane + 0.5) - 0.5));
                float innerBand = SoftBand(boundary - inset * 1.8, max(0.025, width * 0.075));
                float accents = dash * innerBand * warningPeak * 0.085 * (1.0 - _SmoothFill);

                return WarningGlowTint * (mask * (innerLight + lerp(0.16, 0.24, narrowLine) * leadingEdge + accents));
            }

            half3 DroneChargeGlow(float2 positionInArea)
            {
                float2 muzzle = float2(-_Area.x + min(0.43, _Area.x), 0.0);
                float radius = length(positionInArea - muzzle);
                float charge = smoothstep(0.03, 0.93, _State.x);
                float core = SoftBand(radius, lerp(0.026, 0.051, charge));
                float halo = SoftBand(radius, lerp(0.072, 0.112, charge));

                return charge * (half3(0.43, 0.96, 1.0) * (0.60 * core)
                               + half3(0.07, 0.68, 0.75) * (0.25 * halo));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 positionInArea = input.positionInArea;
                float boundary, distance, extent;
                ShapeDistances(positionInArea, boundary, distance, extent);

                float antialias = max(fwidth(boundary) * 0.65, 0.005);
                float mask = smoothstep(-antialias, antialias, boundary);
                float rim = mask * SoftBand(boundary - 0.012, max(0.064, antialias));

                if (_State.y >= 0.0)
                {
                    half opacity = 0.45 * mask * FillRetention(1.0, distance / extent)
                                 * (1.0 - smoothstep(0.0, 0.94, saturate(_State.y)));
                    return half4(_Body.rgb * opacity, opacity);
                }

                float depth = min(0.235, min(_Area.x, _Area.y) * 0.36);
                float inner = mask * exp2(-2.0 * max(boundary, 0.0) / depth);
                float charge = saturate((_State.x - 0.045) / 0.955);
                charge *= 1.06 - 0.06 * charge;
                float gap = charge * extent - distance;
                float grows = saturate(charge * extent / 0.12);
                float frontAA = max(fwidth(gap) * 0.95, 0.079);
                float fill = mask * smoothstep(-frontAA, frontAA, gap) * grows;
                half edgeOpacity = saturate(0.26 * rim + 0.18 * inner);
                half flow = 0.014 * sin(dot(positionInArea, float2(5.94, 3.51)))
                          + 0.012 * sin(dot(positionInArea, float2(2.97, -8.1)));
                half fullOpacity = (0.28 + 0.17 * charge + flow * (1.0 - _SmoothFill))
                                 * FillRetention(_State.x, distance / extent);
                // Use one color and merge coverage as the fill reaches the outline.
                half reveal = lerp(0.08, 1.0, smoothstep(0.0, 0.16, _State.x));
                // Narrow boss lanes need more coverage since the same red spans fewer screen pixels.
                float narrowLine = 0.0;
                if (_BossPreview > 0.5 && _Area.w == 1.0)
                    narrowLine = 1.0 - smoothstep(0.10, 0.24, _Area.y);
                edgeOpacity = max(edgeOpacity, 0.14 * mask * narrowLine);
                fullOpacity += 0.12 * narrowLine;
                half opacity = lerp(edgeOpacity, max(edgeOpacity, fullOpacity), fill) * reveal;
                float lightEnvelope = reveal * smoothstep(0.02, 0.14, charge)
                                    * (1.0 - smoothstep(0.81, 0.99, _State.x));
                float glowCore = SoftBand(gap - 0.120, 0.163);
                float glowFalloff = SoftBand(gap - 0.189, 0.400);
                float light = (0.150 * glowCore + 0.105 * glowFalloff) * smoothstep(-0.093, 0.089, gap);

                float2 cellUV = positionInArea / float2(0.161, 0.119);
                float row = floor(cellUV.y);
                float2 cell = abs(frac(cellUV + float2(row * 0.5, 0.0)) - 0.5);
                float cellShape = max(0.95 * cell.x, 0.56 * cell.x + 0.83 * cell.y);
                float cellAA = clamp(length(fwidth(cellUV)) * 0.17, 0.025, 0.17);
                float cutout = 1.0 - smoothstep(0.20 - cellAA, 0.37 + cellAA, cellShape);
                light *= 1.0 - 0.29 * cutout * glowCore * (1.0 - _SmoothFill);
                half3 glow = WarningGlowTint * (light * mask * lightEnvelope);
                if (_Area.w == 1.0 && _SmoothFill < 0.5)
                {
                    float fractures = LineFractures(positionInArea, gap, extent);
                    float fractureEnvelope = reveal * (1.0 - smoothstep(0.90, 1.0, _State.x));
                    glow += half3(1.0, 0.65, 0.56) * (fractures * mask * fractureEnvelope);
                }

                half4 warning = half4(_Body.rgb * opacity, opacity);

                if (_Area.w == 2.0)
                {
                    half4 streaks = ChargeStreaks(positionInArea, gap, mask, (int)_State.w);
                    streaks.a *= reveal;
                    warning = warning * (1.0 - streaks.a) + half4(streaks.rgb * streaks.a, streaks.a);
                }

                if (_BossPreview > 0.5)
                    glow += BossPreviewGlow(positionInArea, boundary, gap, mask, reveal, lightEnvelope, narrowLine);

                if (_DroneWarning > 0.5)
                    glow += DroneChargeGlow(positionInArea);

                return half4(warning.rgb + glow, warning.a);
            }
            ENDHLSL
        }
    }
}
