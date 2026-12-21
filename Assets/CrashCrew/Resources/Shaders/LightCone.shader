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
                // interpolation can push t a hair past 1 on the open end and the cap; pow of a negative is NaN, which bloom turns into glowing white dots, so clamp first
                float3 view = _WorldSpaceCameraPos - i.w; float d = max(length(view), 1e-4); float3 n = i.n * rsqrt(max(dot(i.n, i.n), 1e-8)); float edge = abs(dot(n, view / d));
                half fade = pow(saturate(1 - i.t), 1.6);
                return half4(_Color.rgb * 1.6, saturate(_Color.a * fade * smoothstep(0, .75, edge) * saturate(d * .35 - .5)));
            }
            ENDCG
        }
    }
}
