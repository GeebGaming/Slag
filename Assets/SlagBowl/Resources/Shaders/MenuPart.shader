// The 3D parts that hang in the menus. Brings its own lamps, so a part looks the same in every arena and at any time of day.
Shader "SlagBowl/MenuPart"
{
    Properties { _Lit ("Lit", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off ZWrite On ZTest LEqual Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Lit; float4 _Eye;
            struct a { float4 v:POSITION; float3 n:NORMAL; float4 c:COLOR; float4 d:TEXCOORD0; };
            struct v2f { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; float4 d:TEXCOORD2; float3 o:TEXCOORD3; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.w = mul(unity_ObjectToWorld, float4(i.v.xyz, 1)).xyz; o.n = mul((float3x3)unity_ObjectToWorld, i.n); o.c = i.c; o.d = i.d; o.o = i.v.xyz; return o; }
            float hash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y), lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z); }
            float3 lamp(float3 n, float3 v, float3 l, float3 c, float3 col, float3 spec, float power) { float d = saturate(dot(n, l)); float3 h = normalize(l + v); return c * d * (col + spec * pow(saturate(dot(n, h)), power) * (power + 8) * .04); }
            half4 frag(v2f i):SV_Target
            {
                float shine = i.c.a, metal = i.d.x, glow = i.d.y, edge = i.d.z, ao = i.d.w; float3 n = normalize(i.n), v = normalize(_Eye.xyz - i.w); if (dot(n, v) < 0) n = -n;
                float3 q = i.o * 4.2 + 7; float g = noise(q) * .5 + noise(q * 2.3) * .28 + noise(q * 5.1) * .15 + noise(q * 11) * .07, fine = noise(q * 7);
                float3 col = GammaToLinearSpace(i.c.rgb); float solid = 1 - saturate(glow * 4), dull = saturate((dot(i.c.rgb, .333) - .07) * 8); /* rubber and black plastic don't rust */
                col *= .78 + .44 * g; float wear = smoothstep(.35, .8, edge + (fine - .5) * .7) * solid * .6 * dull; col = lerp(col, float3(.42, .40, .37), wear);
                float rust = smoothstep(.60, .69, g + (1 - ao) * .10 + edge * .03) * solid * dull * .8; col = lerp(col, lerp(float3(.10, .03, .012), float3(.28, .095, .03), fine), rust); shine = lerp(shine, .12, rust); metal = lerp(metal, .1, rust);
                float3 spec = lerp(.04, col * .9 + .06, metal); float3 body = col * (1 - metal * .55); float power = exp2(2 + shine * 7);
                float3 o = lamp(n, v, normalize(float3(-.55, .8, -.75)), float3(2.5, 2.2, 1.8), body, spec, power) + lamp(n, v, normalize(float3(.85, .35, .45)), float3(.7, 1.1, 1.9), body, spec, power) + lamp(n, v, normalize(float3(-.85, -.15, .4)), float3(1.5, .62, .22), body, spec, power);
                float3 r = reflect(-v, n); float3 sky = lerp(float3(.05, .045, .045), float3(.42, .46, .56), smoothstep(-.25, .55, r.y)) + float3(1.5, 1.25, .95) * smoothstep(.80, .95, dot(r, normalize(float3(-.4, .75, -.5)))); float f = pow(1 - saturate(dot(n, v)), 4);
                o += body * lerp(float3(.11, .09, .08), float3(.24, .27, .34), n.y * .5 + .5) + sky * (spec + f * .25 * shine) * lerp(.25, 1, shine); o *= lerp(.32, 1, ao) * _Lit;
                o = lerp(o, col * (1.5 + .9 * glow) * lerp(1, _Lit, .35), saturate(glow * 1.6)); o = o / (1 + o * .22); return half4(o, 1);
            }
            ENDCG
        }
    }
}
