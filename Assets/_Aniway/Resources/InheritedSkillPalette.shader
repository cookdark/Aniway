Shader "AniWay/InheritedSkillPalette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _PaletteShadow ("Shadow", Vector) = (0.18, 0.18, 0.18, 1)
        [PerRendererData] _PaletteBody ("Body", Vector) = (0.61, 0.61, 0.61, 1)
        [PerRendererData] _PaletteHighlight ("Highlight", Vector) = (1, 1, 1, 1)
        [PerRendererData] _PaletteToneRange ("Input tone range", Vector) = (0, 1, 0, 0)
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _PaletteShadow;
                half4 _PaletteBody;
                half4 _PaletteHighlight;
                float4 _PaletteToneRange;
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
                half4 source = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 textureColor = source.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    textureColor = LinearToSRGB(textureColor);
                #endif
                // Use both peak and luminance so strongly colored source pixels retain detail.
                half peak = max(textureColor.r, max(textureColor.g, textureColor.b));
                float tone = lerp(peak, dot(textureColor, half3(0.299h, 0.587h, 0.114h)), 0.22h);
                tone = saturate((tone - _PaletteToneRange.x) / max(0.001, _PaletteToneRange.y - _PaletteToneRange.x));
                half3 color = lerp(_PaletteShadow.rgb, _PaletteBody.rgb, smoothstep(0.12h, 0.66h, tone));
                color = lerp(color, _PaletteHighlight.rgb, smoothstep(0.63h, 0.99h, tone));
                color *= lerp(0.40h, 1.0h, smoothstep(0.0h, 0.17h, tone));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color = SRGBToLinear(color);
                #endif
                return half4(color, source.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
