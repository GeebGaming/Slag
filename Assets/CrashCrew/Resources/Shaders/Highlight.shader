Shader "CrashCrew/Highlight"
{   // cars on the gun camera: an outline, a lit body, and a hatched ghost where something is in the way
    Properties { _Color ("Color", Color) = (1,1,1,1) _Body ("Body", Float) = .5 _Line ("Line", Float) = 1 _Ghost ("Through walls", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" } ZWrite Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Color; float _Body, _Line, _Ghost;
        struct a { float4 v:POSITION; float3 n:NORMAL; };
        struct v2f { float4 p:SV_POSITION; float3 n:TEXCOORD0; float3 w:TEXCOORD1; };
        v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.n = UnityObjectToWorldNormal(i.n); o.w = mul(unity_ObjectToWorld, i.v).xyz; return o; }
        ENDCG
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" } ZTest Greater Blend SrcAlpha One Cull Back Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i):SV_Target { float3 e = normalize(_WorldSpaceCameraPos - i.w); half f = pow(1 - saturate(dot(normalize(i.n), e)), 2); half s = step(.5, frac(i.p.y * .25)); return half4(_Color.rgb * (.2 + f * .8) * (.35 + .65 * s), .5 * _Line * _Ghost); }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZTest LEqual Offset -1, -1 Blend SrcAlpha One Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i):SV_Target { float3 n = normalize(i.n), e = normalize(_WorldSpaceCameraPos - i.w); half f = pow(1 - saturate(dot(n, e)), 2.5); return half4(_Color.rgb * (_Body * (.2 + .8 * saturate(n.y * .55 + n.x * .25 + .4)) + f * .8), 1); }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" } ZTest LEqual Blend One Zero Cull Front
            CGPROGRAM
            #pragma vertex vo
            #pragma fragment frag
            v2f vo(a i) { v2f o = vert(i); float3 n = mul((float3x3)UNITY_MATRIX_VP, o.n); float l = max(length(n.xy), 1e-4); o.p.xy += n.xy / l * 2 * 2.6 * _Line / _ScreenParams.xy * _ScreenParams.y / 1080 * o.p.w; return o; }
            half4 frag(v2f i):SV_Target { return half4(_Color.rgb * 2.6, 1); }
            ENDCG
        }
    }
}
