Shader "AniWay/RhinoImpactRadial"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _CellUv ("Atlas cell", Vector) = (0, 0, 1, 1)
        [PerRendererData] _Charge ("Charge", Range(0, 1)) = 0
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float4 _CellUv;
                float _Charge;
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
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                output.uv = input.uv;
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 nextCell = float2(_CellUv.z, 0.0);
                if (_Charge >= 1.0)
                    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + 2.0 * nextCell) * input.color;

                half4 empty = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (_Charge <= 0.0) return empty * input.color;

                // Keep the fill edge on the same texel grid as the shallow ellipse in the sprite.
                float2 pixel = (floor((input.uv - _CellUv.xy) / _MainTex_TexelSize.xy) + 0.5) * _MainTex_TexelSize.xy;
                float2 ellipse = (pixel / _CellUv.zw - float2(0.5, 0.455)) / float2(0.465, 0.31);
                float litAmount = saturate((_Charge - length(ellipse)) * 18.0 + 0.5);
                half4 lit = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + nextCell);
                return lerp(empty, lit, litAmount) * input.color;
            }
            ENDHLSL
        }
    }
}
