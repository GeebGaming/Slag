Shader "CrashCrew/FxFlame"
{
    Properties { _Glow ("Glow", Float) = 5 _Dim ("Brightness", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend One OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {   // one tongue of fire: thin curling sheets, bright along their folds and clear between them, licking up to points. The card turns to the camera but keeps pointing along its own tip direction
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Glow, _Dim; float4 _SceneLight;
            // uv: card, two random numbers. c: middle, size. tip: where it points; its length is how stretched it is. FX and Geo.Flames both fill these in
            struct a { float4 v:POSITION; fixed4 c:COLOR; float4 uv:TEXCOORD0; float4 mid:TEXCOORD1; float3 tip:TEXCOORD2; };
            struct v2f { float4 p:SV_POSITION; fixed4 c:COLOR; float4 uv:TEXCOORD0; float2 far:TEXCOORD1; };
            v2f vert(a i)
            {
                v2f o; float3 m = mul(unity_ObjectToWorld, float4(i.mid.xyz, 1)).xyz; float size = i.mid.w * length(unity_ObjectToWorld._m01_m11_m21);
                float3 V = _WorldSpaceCameraPos - m; float dist = length(V); V /= max(dist, .001);
                float3 tip = mul((float3x3)unity_ObjectToWorld, i.tip); float tall = max(length(i.tip), .01); tip /= max(length(tip), .001);
                // seen end on, a flame would shrink back to a dot, so the less of its length shows the more it leans up the screen instead
                float3 flat = tip - V * dot(tip, V); float shown = length(flat); float3 up = UNITY_MATRIX_V[1].xyz, right = UNITY_MATRIX_V[0].xyz;
                flat += (up + right * (i.uv.z - .5) * .9) * saturate(1 - shown) * .8; flat -= V * dot(flat, V); flat /= max(length(flat), .001);
                float3 side = cross(flat, V); float2 q = float2(i.uv.x - .5, i.uv.y - .16); float h = size * 1.35 * tall * lerp(.8, 1, shown);
                float3 w = m + side * q.x * size * 1.15 + flat * q.y * h;
                o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.c = i.c; o.uv = i.uv; o.far = float2(dist, size); return o;
            }
            float h2(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f*f*(3-2*f); return lerp(lerp(h2(i), h2(i+float2(1,0)), f.x), lerp(h2(i+float2(0,1)), h2(i+float2(1,1)), f.x), f.y); }
            half4 frag(v2f i):SV_Target
            {
                float x = i.uv.x * 2 - 1, y = i.uv.y, age = i.c.a, t = fmod(_Time.y, 60) * 1.7; float2 r = i.uv.zw * 61;
                // the air rolls the fire up: each layer of noise is bent by the one before it, which makes the curls
                float2 p = float2(x * 1.15, y * 1.75 - t) + r; float2 w1 = float2(n2(p * 1.25), n2(p * 1.25 + 19)) - .5; float2 p2 = p + w1 * float2(1.25, .7); float2 w2 = float2(n2(p2 * 2.6 + 7), n2(p2 * 2.6 + 31)) - .5; float2 p3 = p2 + w2 * float2(.5, .3);
                float sheet = n2(p3 * float2(2.2, 1.5)), fold = 1 - abs(n2(p3 * float2(3.4, 2.1) + 3) * 2 - 1), thin = (1 - abs(n2(p3 * float2(7.6, 4.2) + 11) * 2 - 1)) * saturate(1.6 - (fwidth(p.x) + fwidth(p.y)) * 9);
                // a tongue that ends in a few separate licks, torn open in the middle and more so near the top
                float xs = x + w1.x * 1.1 * y + (i.uv.z - .5) * .5 * y * y, top = .58 + .42 * n2(float2(xs * 2.4 + r.x, t * .55 + r.y)), wide = sqrt(saturate((y + .02) * 3.2)) * pow(saturate(1 - y / top), .7) * .8;
                float d = 1 - abs(xs) / max(wide, .002) + (sheet - .5) * (.9 + 1.7 * y) + w2.x * .9 - (1 - age) * (.35 + .8 * y), body = smoothstep(0, .34, d) * smoothstep(0, .1, y) * smoothstep(1, .86, abs(x)) * smoothstep(1, .92, y);
                // fire is brightest where a sheet folds over or ends, and nearly clear in between
                float rim = body * (1 - body) * 4, lines = pow(fold, 3.2) * .5 + pow(thin, 5) * .26, hot = saturate(lines * (1.15 - y * .5) + rim * .2 + (1 - y * .8) * .42 * sheet) * lerp(.55, 1, age), see = body * saturate(.34 + sheet * .5 + hot * .7);
                half3 fire = lerp(half3(.55, .045, .003), half3(1, .15, .006), smoothstep(.04, .4, hot)); fire = lerp(fire, half3(1, .37, .03), smoothstep(.4, .95, hot)); fire *= .85 + _Glow * hot * hot * .42;
                half blue = saturate((i.c.b - i.c.r) * 2); fire = lerp(fire * i.c.rgb, i.c.rgb * (.5 + _Glow * hot * hot), blue); see *= saturate(age * 2.5) * saturate(i.far.x * .5 - .4);
                return half4(fire * see * _Dim, see * lerp(.6, .85, _Dim));
            }
            ENDCG
        }
    }
}
