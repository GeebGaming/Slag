Shader "CrashCrew/FxAlpha"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct a { float4 v:POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
            struct v2f { float4 p:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(v2f i):SV_Target { return tex2D(_MainTex, i.uv) * i.c; }
            ENDCG
        }
    }
}
