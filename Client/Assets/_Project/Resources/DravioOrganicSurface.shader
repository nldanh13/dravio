Shader "Dravio/OrganicSurface"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                half3 n = UnityObjectToWorldNormal(v.normal);
                half lambert = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                half3 illumination = max(UNITY_LIGHTMODEL_AMBIENT.rgb, half3(.28,.28,.28)) + _LightColor0.rgb * (.26 + .36 * lambert);
                o.color = fixed4(v.color.rgb * min(illumination, 1.15), 1);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    FallBack Off
}
