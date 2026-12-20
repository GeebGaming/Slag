Shader "CrashCrew/SignText"
{   // the stock font shader draws through walls; this one does not
    Properties { _MainTex ("Font", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _SceneLight; struct a { float4 v:POSITION; float2 u:TEXCOORD0; fixed4 c:COLOR; }; struct v2f { float4 p:SV_POSITION; float2 u:TEXCOORD0; fixed4 c:COLOR; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.u = i.u; o.c = i.c; return o; }
            half4 frag(v2f i):SV_Target { return half4(i.c.rgb * max(_SceneLight.rgb, .55), i.c.a * tex2D(_MainTex, i.u).a); }
            ENDCG
        }
    }
}
