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
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 position : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; fixed4 color : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                half3 n = UnityObjectToWorldNormal(v.normal);
                half sun = saturate(dot(n, half3(-.45, .80, -.39)));
                half rim = saturate(dot(n, half3(.63, .55, .54)));
                half3 sky = lerp(half3(.44,.48,.59), half3(.70,.77,.85), n.y * .5 + .5);
                half3 light = sky + sun * half3(.49,.43,.32) + rim * half3(.15,.14,.09);
                // Vertex alpha is the requested lighting weight. Keep hit cues unlit.
                // Vertex colors are authored in sRGB; convert once here, not in C#.
                half3 albedo = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                albedo = GammaToLinearSpace(albedo);
                #endif
                o.color = fixed4(albedo * lerp(half3(1,1,1), light, v.color.a), 1);
                return o;
            }
            fixed4 frag(Output i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    FallBack Off
}
