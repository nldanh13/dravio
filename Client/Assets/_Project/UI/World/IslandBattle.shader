// Local Editor replay stage. Its key/rim and palette are independent of
// island time, scene fog, global ambient settings and realtime lights.
Shader "Hidden/Dravio/IslandBattle"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 position : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; half4 color : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                half3 n = normalize(UnityObjectToWorldNormal(v.normal));
                half sun = saturate(dot(n, half3(-.45, .80, -.39)));
                half3 view = normalize(UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, v.position).xyz));
                half edge = 1 - saturate(dot(n, view));
                half crown = saturate(n.y * .5 + .5);
                half rim = edge * edge * edge * (.04 + .13 * crown);
                half height = saturate(v.position.y * .36 + .5);
                half3 paint = lerp(half3(.94,.84,.74), half3(1.06,1.03,.96), .72 * crown + .28 * height);
                half3 sky = lerp(half3(.61,.57,.50), half3(.79,.79,.74), crown);
                half3 light = paint * (sky + sun * half3(.39,.34,.25) + rim * half3(1,.88,.68));
                // Vertex alpha is the requested lighting weight. Keep hit cues unlit.
                // Vertex colors are authored in sRGB; convert once here, not in C#.
                half3 albedo = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                albedo = GammaToLinearSpace(albedo);
                #endif
                o.color = half4(albedo * lerp(half3(1,1,1), light, v.color.a), 1);
                return o;
            }
            half4 frag(Output i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    FallBack Off
}
