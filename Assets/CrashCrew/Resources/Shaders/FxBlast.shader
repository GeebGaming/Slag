Shader "CrashCrew/FxBlast"
{
    Properties { _Glow ("Glow", Float) = 5 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {   // one billow of an explosion: a lumpy ball, bright on its bulges and dark in its creases, that burns out into thick smoke
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Glow; float4 _SceneLight, _MainLightPosition, _BlastPos[3], _BlastCol[3];
            // uv: card, two random numbers. c: tint, with life left in alpha. mid: middle, size. tip: height of the ground below / 50, 1 / blast radius, how fast it cools to smoke
            struct a { float4 v:POSITION; fixed4 c:COLOR; float4 uv:TEXCOORD0; float4 mid:TEXCOORD1; float3 tip:TEXCOORD2; };
            struct v2f { float4 p:SV_POSITION; fixed4 c:COLOR; float4 uv:TEXCOORD0; float4 mid:TEXCOORD1; float4 k:TEXCOORD2; float up:TEXCOORD3; };
            v2f vert(a i)
            {
                v2f o; float3 m = mul(unity_ObjectToWorld, float4(i.mid.xyz, 1)).xyz; float size = i.mid.w * length(unity_ObjectToWorld._m01_m11_m21); float3 V = _WorldSpaceCameraPos - m; float dist = length(V);
                float2 q = i.uv.xy * 2 - 1; float3 w = m + (UNITY_MATRIX_V[0].xyz * q.x + UNITY_MATRIX_V[1].xyz * q.y) * size * .5 + V / max(dist, .001) * min(size * .25, dist * .4);
                o.up = (w.y - i.tip.x * 50) / max(size, .01); o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.c = i.c; o.uv = i.uv; o.mid = float4(m, size); o.k = float4(i.tip.x, dist, i.tip.y, i.tip.z); return o;
            }
            float h3(float3 p) { p = frac(p * float3(.3183099, .3678794, .2756644) + float3(.1, .37, .71)); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) { float3 i = floor(x), f = frac(x); f = f*f*(3-2*f);
                return lerp(lerp(lerp(h3(i),h3(i+float3(1,0,0)),f.x),lerp(h3(i+float3(0,1,0)),h3(i+float3(1,1,0)),f.x),f.y),
                            lerp(lerp(h3(i+float3(0,0,1)),h3(i+float3(1,0,1)),f.x),lerp(h3(i+float3(0,1,1)),h3(i+float3(1,1,1)),f.x),f.y),f.z); }
            half4 frag(v2f i):SV_Target
            {
                float2 q = i.uv.xy * 2 - 1; float r = length(q), age = i.c.a, burnt = 1 - age; clip(1 - r); float3 X = UNITY_MATRIX_V[0].xyz, Y = UNITY_MATRIX_V[1].xyz, Z = UNITY_MATRIX_V[2].xyz;
                // the noise belongs to the ball, so the lumps travel and swell with it; it turns inside out slowly as it burns
                float3 N = X * q.x + Y * q.y + Z * sqrt(1 - r * r), p = N * 1.5 + i.uv.zwz * 43 + float3(0, age * .9, 0); float low = n3(p * 1.1 + 3); p += (low - .5) * .7;
                float b1 = abs(n3(p * 2) * 2 - 1), b2 = abs(n3(p * 4.7 + 7) * 2 - 1), b3 = abs(n3(p * 10.3 + 13) * 2 - 1), b = saturate(b1 * .75 + b2 * .55 + b3 * .4);
                // lumps push the outline in and out, so no two balls share an edge and none of them is round
                float rim = 1 - low * .52 - (1 - b) * .3, body = smoothstep(0, .13, rim - r), bulge = sqrt(saturate(1 - r * r / max(rim * rim, .01))); N = normalize(X * q.x + Y * q.y + Z * (bulge + .15) + (b - .5) * .5 * Y);
                // hot patches are shared by the whole fireball; each ball cools at its own pace, creases first
                float3 wp = i.mid.xyz + N * i.mid.w * .5; float patch = n3(wp * 2.6 * i.k.z + 31) * .65 + n3(wp * 6 * i.k.z + 5) * .35;
                float heat = (1.02 - burnt * i.k.w * 5 * (.75 + i.uv.z * .6)) + (b - .56) * .95 + (patch - .5) * 1.25 + (bulge - .6) * .3;
                float3 L = normalize(_MainLightPosition.xyz); float lit = saturate(dot(N, L) * .5 + .5) * .7 + N.y * .14 + .18; half3 glow = 0; float3 at = wp;
                for (int k = 0; k < 3; k++) { float3 d = _BlastPos[k].xyz - at; float l = dot(d, d); glow += _BlastCol[k].rgb * saturate(dot(N, d) / sqrt(l + .01) * .5 + .5) / (1 + l * _BlastPos[k].w); }
                half3 c = i.c.rgb * lerp(.05, .115, b) * (_SceneLight.rgb * lit * 1.5 + glow);
                half3 fire = lerp(half3(.2, .02, .006), half3(.9, .1, .008), smoothstep(.08, .4, heat)); fire = lerp(fire, half3(1, .25, .02), smoothstep(.38, .72, heat)); fire = lerp(fire, half3(1, .55, .13), smoothstep(.78, 1.25, heat));
                c = lerp(c, fire * (.75 + _Glow * pow(saturate(heat * .8), 3)), smoothstep(-.02, .26, heat));
                return half4(c, body * smoothstep(-.02, .16, i.up) * saturate(age * 2.6) * saturate(i.k.y * .5 - .4) * .97);
            }
            ENDCG
        }
    }
}
