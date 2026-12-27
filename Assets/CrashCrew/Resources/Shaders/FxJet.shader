Shader "CrashCrew/FxJet"
{
    Properties { _Power ("Power", Float) = 1 _Seed ("Seed", Float) = 0 _Gain ("Gain", Float) = 1 _Tint ("Flame color (alpha 0 = standard blue)", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend One OneMinusSrcAlpha Cull Back ZWrite Off
        Pass
        {   // a torch flame: real nested cones, so it stays lined up with its pipe from every side. uv.x: 0 sheath, 1 hot core. uv.y: pipe to tip
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Power, _Seed, _Gain; half4 _Tint;
            struct a { float4 v:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; float3 ax:TEXCOORD3; float ang:TEXCOORD4; };
            v2f vert(a i)
            {
                v2f o; float y = i.uv.y, t = _Time.y * 31 + _Seed * 9; i.v.xy += float2(sin(t + y * 7), cos(t * 1.27 + y * 6)) * .16 * y * y * (1 - i.uv.x * .7);
                o.w = mul(unity_ObjectToWorld, i.v).xyz; o.p = mul(UNITY_MATRIX_VP, float4(o.w, 1)); o.n = UnityObjectToWorldNormal(i.n); o.uv = i.uv; o.ax = normalize(unity_ObjectToWorld._m02_m12_m22); o.ang = i.v.x * 2 + i.v.y * 3; return o;
            }
            float h2(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f*f*(3-2*f); return lerp(lerp(h2(i), h2(i+float2(1,0)), f.x), lerp(h2(i+float2(0,1)), h2(i+float2(1,1)), f.x), f.y); }
            half4 frag(v2f i):SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.w), N = normalize(i.n); float y = i.uv.y, core = i.uv.x;
                // thick through the middle, nothing at the edge, whether seen from the side or from right behind
                float along = dot(V, i.ax), soft = saturate(abs(dot(N, V)) / max(sqrt(saturate(1 - along * along)), .25)); soft = soft * soft * (3 - 2 * soft);
                float n = n2(float2(i.ang * 1.3 + _Seed * 17, y * 5 - fmod(_Time.y, 50) * 14)), edge = saturate((1 - y) * 1.7 - (n - .3) * .9 * y);
                half3 sheath = lerp(half3(.05, .22, 1.0), half3(.1, .3, 1), smoothstep(.1, .5, y)); sheath = lerp(sheath, half3(1, .3, .04), smoothstep(.62, .84, y + (n - .5) * .25));
                half3 hot = lerp(half3(1, 1, 1), half3(.35, .7, 1), smoothstep(.15, .95, y)) * (1 + .45 * sin(y * 24 - _Seed * 3) * (1 - y));
                if (_Tint.a > .5) { half3 k = _Tint.rgb * _Tint.rgb; sheath = lerp(k, k * 1.15, y); hot = lerp(half3(1, 1, 1), lerp(_Tint.rgb, 1, .35), smoothstep(.05, .7, y)) * (1 + .45 * sin(y * 24 - _Seed * 3) * (1 - y)); }
                half3 c = lerp(sheath * 2.1, hot * 2.6, core); float al = soft * edge * lerp(.85 * smoothstep(-.02, .1, y), 1, core) * _Power; return half4(c * al * _Gain, al * lerp(.45, .8, core));
            }
            ENDCG
        }
    }
}
