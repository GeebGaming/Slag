Shader "CrashCrew/LightCone"
{
    Properties { _Color ("Color", Color) = (1,.9,.7,.1) _Len ("Length", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color; float _Len;
            struct a { float4 v:POSITION; float3 n:NORMAL; };
            struct v2f { float4 p:SV_POSITION; float t:TEXCOORD0; float3 n:TEXCOORD1; float3 w:TEXCOORD2; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.t = saturate(.5 - i.v.y / _Len); o.n = UnityObjectToWorldNormal(i.n); o.w = mul(unity_ObjectToWorld, i.v).xyz; return o; }
            half4 frag(v2f i):SV_Target
            {
                float3 view = _WorldSpaceCameraPos - i.w; float d = length(view); float edge = abs(dot(normalize(i.n), view / d));
                return half4(_Color.rgb * 1.6, _Color.a * pow(1 - i.t, 1.6) * smoothstep(0, .75, edge) * saturate(d * .35 - .5));
            }
            ENDCG
        }
    }
}
