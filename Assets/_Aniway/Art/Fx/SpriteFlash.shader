// 스프라이트 실루엣 번쩍임(적 맞음·보스 상태 덮개): 그림의 '모양'(투명도)만 쓰고 색은 SpriteRenderer 색 하나로 칠한다.
// 몸 그림 위에 겹친 별도 그림(SpriteFlash 부품)이 이 재질을 쓴다 → 몸의 상태 색·오염 색은 건드리지 않는다.
// 구조는 URP 기본 스프라이트 셰이더(Sprite-Unlit-Default)와 같다. 다른 곳은 마지막 색 계산 한 줄뿐이다:
//   기본: 색 = 렌더러 색 × 그림 색   →   여기: 색 = 렌더러 색, 투명도 = 렌더러 투명도 × 그림 투명도
// Unity 6의 URP는 렌더러 색과 좌우 뒤집기를 unity_SpriteColor·unity_SpriteProps로 넘기므로 기본 셰이더처럼 그 값을 쓴다.
Shader "AniWay/SpriteFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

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

            // 기본 셰이더와 같은 칸 배치(SRP 배처가 같은 방식으로 묶어 그린다)
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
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
                // 좌우·위아래 뒤집기(flipX·flipY)
                float3 position = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                output.positionCS = TransformObjectToHClip(position);
                output.uv = input.uv;
                // 렌더러 색(번쩍임 색과 진하기)
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                return half4(input.color.rgb, input.color.a * shape);
            }
            ENDHLSL
        }
    }
}
