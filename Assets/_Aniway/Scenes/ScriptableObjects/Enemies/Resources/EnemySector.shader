Shader "AniWay/EnemySector"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shape mask", 2D) = "white" {}
        _Color ("Warning color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        // 배경색에 남길 비율을 곱한 뒤 예고 색을 더한다. 배경의 알파는 그대로 둔다.
        Blend One SrcAlpha, Zero One
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ ANIWAY_TELEGRAPH_SPRITE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                #if defined(ANIWAY_TELEGRAPH_SPRITE)
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                #endif
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                #if defined(ANIWAY_TELEGRAPH_SPRITE)
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                #endif
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                #if defined(ANIWAY_TELEGRAPH_SPRITE)
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                output.uv = input.uv;
                output.color = input.color * unity_SpriteColor;
                #else
                output.positionCS = TransformObjectToHClip(input.positionOS);
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tint = _Color;
                #if defined(ANIWAY_TELEGRAPH_SPRITE)
                tint *= input.color;
                tint.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                #endif
                half strength = saturate(tint.a);
                half floorWeight = 1.0h - strength * 0.94h;
                half3 warningLight = tint.rgb * (strength * 0.68h);
                return half4(warningLight, floorWeight);
            }
            ENDHLSL
        }
    }
}
