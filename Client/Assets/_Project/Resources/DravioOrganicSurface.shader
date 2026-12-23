Shader "Dravio/OrganicSurface"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 ambient : TEXCOORD0;
                half3 direct : TEXCOORD1;
                fixed4 color : COLOR;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                half3 n = UnityObjectToWorldNormal(v.normal);
                half3 ambient = lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb, saturate(n.y));
                ambient = lerp(ambient, unity_AmbientGround.rgb, saturate(-n.y));
                o.ambient = max(ambient * .78, half3(.20,.20,.20));
                half lambert = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                o.direct = _LightColor0.rgb * (.54 * lambert);
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb = GammaToLinearSpace(o.color.rgb);
                #endif
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half shadow = SHADOW_ATTENUATION(i);
                fixed4 c = fixed4(i.color.rgb * min(i.ambient + i.direct * shadow, 1.20), 1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
        // Explicit caster for forest/rocks; no dependency on a legacy pass
        // being present in the player. Land/details renderers never cast.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vertShadow(appdata v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 fragShadow(v2f i):SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    FallBack Off
}
