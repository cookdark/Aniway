Shader "AniWay/EnemyAttackFx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        _ShadowColor ("오염 그림자", Color) = (0.14, 0.04, 0.22, 1)
        _CorruptionColor ("보라색 오염", Color) = (0.63, 0.19, 0.88, 1)
        _CoreColor ("독성 녹색 중심", Color) = (0.69, 1, 0.24, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_vertex _ ANIWAY_UI
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadowColor;
                half4 _CorruptionColor;
                half4 _CoreColor;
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
                #if defined(ANIWAY_UI)
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color * _Color;
                #else
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                output.color = input.color * _Color * unity_SpriteColor;
                #endif
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half4 source = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // 원색을 곱해 어둡게 만들지 않고, 밝기와 투명도를 유지한 채 오염 팔레트로 바꾼다.
                half value = max(source.r, max(source.g, source.b));
                half3 shade = lerp(_ShadowColor.rgb, _CorruptionColor.rgb, smoothstep(0.08h, 0.65h, value));
                half3 color = lerp(shade, _CoreColor.rgb, smoothstep(0.65h, 0.95h, value));
                return half4(color * input.color.rgb, source.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
