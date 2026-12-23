// Built-in pipeline, opaque procedural island pieces. No extra outline pass,
// texture, additional lights or renderer. Material Color properties arrive in
// the active color space through Unity; island vertex palette comes in sRGB.
Shader "Dravio/PaintedSolid"
{
    Properties
    {
        _Color ("Palette", Color) = (1,1,1,1)
        _EmissionColor ("Window emission", Color) = (0,0,0,0)
        _VertexPalette ("Use vertex palette", Float) = 0
        _WindowColor ("Window palette", Color) = (1,1,1,1)
        _WindowEmission ("Window glow", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardBase"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            UNITY_INSTANCING_BUFFER_START(Paint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EmissionColor)
            UNITY_INSTANCING_BUFFER_END(Paint)

            half _VertexPalette;
            half4 _WindowColor, _WindowEmission;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR; // RGB = skin sRGB, A = window flag
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 ambient : TEXCOORD0;
                half3 direct : TEXCOORD1;
                half3 emission : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };
            v2f vert(appdata v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                half3 n = normalize(UnityObjectToWorldNormal(v.normal));
                half3 view = normalize(UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, v.vertex).xyz));
                half h = saturate(v.vertex.y * .28 + .5);
                half top = saturate(n.y * .5 + .5);
                half3 paint = lerp(half3(.94,.87,.78), half3(1.05,1.03,.95), .65 * top + .35 * h);
                half3 baseColor = UNITY_ACCESS_INSTANCED_PROP(Paint, _Color).rgb;
                half3 emission = UNITY_ACCESS_INSTANCED_PROP(Paint, _EmissionColor).rgb;
                if (_VertexPalette > .5)
                {
                    half3 vertexPalette = v.color.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    vertexPalette = GammaToLinearSpace(vertexPalette);
                    #endif
                    baseColor = lerp(vertexPalette, _WindowColor.rgb, v.color.a);
                    emission = _WindowEmission.rgb * v.color.a;
                }
                half3 albedo = baseColor * paint;
                half3 ambient = lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb, saturate(n.y));
                ambient = lerp(ambient, unity_AmbientGround.rgb, saturate(-n.y));
                half ndl = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                // Gentle warm edge from the same directional light, not emissive
                // white outlines: the rim darkens naturally under night/fog.
                half edge = 1 - saturate(dot(n, view));
                half rim = edge * edge * edge * (.04 + .08 * top);
                o.ambient = albedo * max(ambient * .82, half3(.22,.22,.22));
                o.direct = albedo * _LightColor0.rgb * (.53 * ndl + rim);
                o.emission = emission;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                // Reuse Unity's quality-tier shadow filtering; fill softens
                // hard-tier contrast without another shadow/outline draw.
                half shadow = lerp(.23, 1, SHADOW_ATTENUATION(i));
                half4 c = half4(min(i.ambient + i.direct * shadow, 1.15) + i.emission, 1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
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
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vertShadow(appdata v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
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
