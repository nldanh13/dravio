Shader "Dravio/ShoreFoam"
{
    Properties
    {
        _Color ("Foam", Color) = (1,1,1,1)
        _Phase ("Wave phase", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Phase;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; UNITY_TRANSFER_FOG(o,o.pos); return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                // Periodic alongshore UV distortion: no seam at u=0/1 and no square rings.
                float angle = 6.2831853 * i.uv.x;
                float cycle = 6.2831853 * _Phase;
                float ripple = .045 * sin(7 * angle + cycle) + .024 * sin(19 * angle - cycle);
                float u = i.uv.y + ripple;
                float travel = .5 - .5 * cos(cycle);
                half nearFoam = 1 - smoothstep(.025, .12, abs(u - .15 - .10 * travel));
                half wash = 1 - smoothstep(.035, .11, abs(u - .38 - .30 * travel));
                half broken = smoothstep(-.65, .35, sin(13 * angle + cycle) + .4 * sin(31 * angle));
                half edge = smoothstep(0, .07, i.uv.y) * (1 - smoothstep(.8, 1, i.uv.y));
                fixed4 c = fixed4(_Color.rgb, _Color.a * edge * (.65 * nearFoam + .26 * wash * broken));
                UNITY_APPLY_FOG(i.fogCoord,c); return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
