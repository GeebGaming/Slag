Shader "CrashCrew/Beam"
{
    Properties { _Color ("Color", Color) = (1,.3,.2,1) }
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
            half4 _Color;
            struct a { float4 v:POSITION; };
            struct v2f { float4 p:SV_POSITION; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); return o; }
            half4 frag(v2f i):SV_Target { return half4(_Color.rgb * 1.5, .22); }
            ENDCG
        }
    }
}
