Shader "Dravio/ContextualGrid"
{
    Properties
    {
        _MainTex ("Cell", 2D) = "white" {}
        _Center ("Placement center XZ", Vector) = (32,32,0,0)
        _Radius ("Radius", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Center;
            float _Radius;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 localXZ : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv; o.localXZ = v.vertex.xz; return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float d = length(i.localXZ - _Center.xy) / max(_Radius, .001);
                clip(1.0 - d);
                half a = (1.0 - smoothstep(.38, 1.0, d)) * tex2D(_MainTex, i.uv).a * .52;
                return fixed4(1,1,1,a);
            }
            ENDCG
        }
    }
    FallBack Off
}
