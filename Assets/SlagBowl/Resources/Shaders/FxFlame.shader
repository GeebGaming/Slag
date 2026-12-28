Shader "SlagBowl/FxFlame"
{
    Properties { _Glow ("Glow", Float) = 5 _Dim ("Brightness", Float) = 1 _Sheet ("Filmed fire", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend One OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {   // one patch of fire, played from a simulated sheet (Tools/Fire/make_fire.py) that stores heat; the colour is worked out here. The card turns to the camera but keeps pointing along its own tip direction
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
                float3 side = cross(flat, V); float2 q = float2(i.uv.x - .5, i.uv.y - .07); float h = size * 1.95 * tall * lerp(.8, 1, shown);
                float3 w = m + side * q.x * size * 1.75 + flat * q.y * h;
                o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.c = i.c; o.uv = i.uv; o.far = float2(dist, size); return o;
            }
            sampler2D _Sheet; float h2(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f*f*(3-2*f); return lerp(lerp(h2(i), h2(i+float2(1,0)), f.x), lerp(h2(i+float2(0,1)), h2(i+float2(1,1)), f.x), f.y); }
            // one of the 64 frames. Red and green hold the same fire seen from two sides
            float2 cell(float2 u, float k) { return (float2(fmod(k, 8), 7 - floor(k / 8)) + clamp(u, .004, .996)) / 8; }
            half4 frag(v2f i):SV_Target
            {
                float age = i.c.a; float2 u = i.uv.xy, r = i.uv.zw; if (frac(r.x * 7) > .5) u.x = 1 - u.x; float t = fmod(_Time.y * 30 + r.x * 64, 64), k = floor(t); float blend = t - k;
                // small eddies on top of the filmed ones keep it sharp close to the camera
                float2 q = float2(u.x * 5 + r.x * 40, u.y * 7 - _Time.y * 4.2 + r.y * 40); float2 roll = float2(n2(q), n2(q + 17)) - .5; float close = saturate(1.4 - i.far.x / 26), foot = i.uv.x * 2 - 1; foot = smoothstep(.01, .17, i.uv.y - foot * foot * .3 - roll.x * .06); /* no flat edge where it stands */ u += roll * float2(.035, .03) * close * saturate(u.y * 4);
                float2 two = lerp(tex2D(_Sheet, cell(u, k)).rg, tex2D(_Sheet, cell(u, fmod(k + 1, 64))).rg, blend); float h = r.y > .5 ? two.x : two.y; h *= 1 + (n2(q * 2.3 + 5) - .5) * .5 * close;
                // it flares up and burns out from the thin parts inward, instead of fading like a picture
                h = saturate(h * foot - .035 - (1 - age) * .42) * lerp(.55, 1.12, age);
                half3 fire = half3(min(1, h * 2.1), .56 * pow(h, 1.12), .26 * pow(h, 3.4)); fire *= .62 + _Glow * h * h * .62;
                half blue = saturate((i.c.b - i.c.r) * 2); fire = lerp(fire * i.c.rgb, i.c.rgb * h * (.6 + _Glow * h * h), blue); float near = saturate(i.far.x * .5 - .4), see = (1 - exp(-h * 2.4)) * near;
                return half4(fire * near * _Dim, see * lerp(.5, .8, _Dim));
            }
            ENDCG
        }
    }
}
