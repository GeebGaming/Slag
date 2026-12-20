Shader "CrashCrew/FxAdd"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Gain ("Gain", Float) = 2 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Gain;
            struct a { float4 v:POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
            struct v2f { float4 p:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(v2f i):SV_Target { half4 t = tex2D(_MainTex, i.uv); return half4(i.c.rgb * t.rgb * _Gain, i.c.a * t.a); }
            ENDCG
        }
    }
}
