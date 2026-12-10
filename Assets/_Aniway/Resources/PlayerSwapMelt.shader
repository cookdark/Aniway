Shader "AniWay/Player Swap Melt"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Melt ("Melt", Range(0,1)) = 0
        _Foot ("Foot", Vector) = (0,0,0,0)
        _Height ("Height", Float) = 1
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            float _Melt;
            float4 _Foot;
            float _Height;
            float4 _Flip;
            fixed4 _RendererColor;
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float worldHeight : TEXCOORD1;
            };
            v2f vert(appdata v)
            {
                v2f o;
                v.vertex.xy *= _Flip.xy;
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                // Keep the sprite proportions fixed while it passes through the portal plane.
                float sink = round(_Melt * max(_Height, 0.05) * 48) / 48;
                world.y -= sink;
                o.worldHeight = world.y - _Foot.y;
                o.vertex = mul(UNITY_MATRIX_VP, world);
                o.uv = v.uv;
                o.color = v.color * _Color * _RendererColor;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv) * i.color;
                clip(lerp(1, i.worldHeight, step(0.0001, _Melt)));
                return color;
            }
            ENDCG
        }
    }
}
