Shader "AniWay/FoodPickupOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        _RimColor ("Rim", Color) = (1, 0.83, 0.50, 1)
        _EdgeColor ("Outer edge", Color) = (0.22, 0.11, 0.08, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                half4 _EdgeColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // The meat sprite uses the full texture; extend the quad by four texels on each edge.
                float2 stretch = 1.0 + 8.0 * _MainTex_TexelSize.xy;
                float3 position = float3(input.positionOS.xy * stretch, input.positionOS.z);
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(position, unity_SpriteProps.xy));
                output.uv = (input.uv - 0.5) * stretch + 0.5;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 SampleSprite(float2 uv)
            {
                half inside = all(uv >= 0.0) && all(uv <= 1.0) ? 1.0h : 0.0h;
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv)) * inside;
            }

            half Rim(float2 uv, float radius)
            {
                float2 dx = float2(radius * _MainTex_TexelSize.x, 0);
                float2 dy = float2(0, radius * _MainTex_TexelSize.y);
                float2 d1 = (dx + dy) * 0.7071;
                float2 d2 = (dx - dy) * 0.7071;
                half axial = max(max(SampleSprite(uv + dx).a, SampleSprite(uv - dx).a),
                                 max(SampleSprite(uv + dy).a, SampleSprite(uv - dy).a));
                half diagonal = max(max(SampleSprite(uv + d1).a, SampleSprite(uv - d1).a),
                                    max(SampleSprite(uv + d2).a, SampleSprite(uv - d2).a));
                return max(axial, diagonal);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 meat = SampleSprite(input.uv);
                half inner = Rim(input.uv, 3.0);
                half outer = max(inner, Rim(input.uv, 4.0));
                half rimAlpha = outer * (1.0h - meat.a);
                half alpha = meat.a + rimAlpha;
                half3 rim = lerp(_EdgeColor.rgb, _RimColor.rgb, inner);
                half3 color = (meat.rgb * meat.a + rim * rimAlpha) / max(alpha, 0.001h);
                return half4(color * input.color.rgb, alpha * input.color.a);
            }
            ENDHLSL
        }
    }
}
