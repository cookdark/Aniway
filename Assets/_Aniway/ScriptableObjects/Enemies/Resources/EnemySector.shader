Shader "AniWay/EnemySector"
{
    Properties
    {
        _Color ("Warning color", Color) = (1, 0.14, 0.10, 0.45)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float4 Vert(float4 position : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(position);
            }
            fixed4 Frag() : SV_Target
            {
                return _Color;
            }
            ENDCG
        }
    }
}
