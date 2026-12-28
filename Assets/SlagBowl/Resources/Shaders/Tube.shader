Shader "SlagBowl/UI Tube"
{   // the trail tank on the fight display: a glass tube of bubbling green liquid, drawn on one square of the canvas
    Properties { _MainTex ("Unused", 2D) = "white" {} _Fill ("Fill", Range(0, 1)) = 1 _Mark ("Mark", Range(0, 1)) = .25 _Tilt ("Tilt", Float) = 0 _Stir ("Stir", Range(0, 1)) = 0 _Clock ("Clock", Float) = 0 _Ready ("Ready", Range(0, 1)) = 1 _Size ("Size", Vector) = (92, 184, 0, 0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" } Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha ZWrite Off Cull Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Fill, _Mark, _Tilt, _Stir, _Clock, _Ready; float4 _Size;
            struct a { float4 v:POSITION; float2 u:TEXCOORD0; fixed4 c:COLOR; }; struct v2f { float4 p:SV_POSITION; float2 u:TEXCOORD0; fixed4 c:COLOR; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.u = i.u; o.c = i.c; return o; }
            float3 S(float r, float g, float b)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return float3(r, g, b);
                #else
                return GammaToLinearSpace(float3(r, g, b));
                #endif
            }
            float H(float n) { return frac(sin(n * 127.1 + 3.7) * 43758.5453); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); float n = i.x + i.y * 57; return lerp(lerp(H(n), H(n + 1), f.x), lerp(H(n + 57), H(n + 58), f.x), f.y); }
            void Over(inout float4 d, float3 c, float k) { k = saturate(k); float o = k + d.a * (1 - k); d.rgb = (c * k + d.rgb * d.a * (1 - k)) / max(o, 1e-4); d.a = o; }
            float Box(float2 p, float2 h, float r) { float2 q = abs(p) - h + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
            half4 frag(v2f i):SV_Target
            {
                const float R = 21, L = 62; float2 p = (i.u - .5) * _Size.xy; float aa = max(fwidth(p.x), .5), t = _Clock; float4 d = 0;
                float x = p.x / R, nx = clamp(x, -1, 1), nz = sqrt(1 - nx * nx); float glass = Box(p, float2(R, L + 4), 6), inside = saturate(.5 - glass / aa);
                /* light it throws on the panel behind it */ float glow = exp(-max(glass, 0) * .16) * saturate((_Size.x * .5 - abs(p.x)) / 12) * saturate((_Size.y * .5 - abs(p.y)) / 12); Over(d, S(.35, 1, .15), glow * (.16 + .3 * _Stir) * _Ready * saturate((_Fill * 2 * L - L + 24 - p.y) / 40));
                Over(d, S(.02, .05, .05), inside * .72);
                // the liquid: its surface tilts and ripples, and shows its far edge because the tube is round
                float level = lerp(-L - 6, L - 3, _Fill), wave = _Tilt * p.x + (sin(p.x * .22 + t * 5.1) * 1.5 + sin(p.x * .41 - t * 7.3) * .8) * (.25 + _Stir), top = level + wave, frontY = top - nz * 3.4, backY = top + nz * 3.4;
                float body = saturate((frontY - p.y) / aa + .5) * inside, skin = saturate((backY - p.y) / aa + .5) * inside * (1 - body) * step(.004, _Fill);
                float depth = saturate((frontY - p.y) / (2 * L)), swirl = N(float2(p.x * .07 + sin(t * .9 + p.y * .05) * .8, p.y * .055 - t * .8)) * .6 + N(float2(p.x * .16 + 7, p.y * .13 - t * 1.5)) * .4;
                float3 deep = S(.02, .30, .03), mid = S(.16, .72, .07), hot = S(.62, 1, .18); float3 liquid = lerp(deep, mid, saturate(swirl * 1.35 - .1)); liquid = lerp(liquid, hot, saturate(swirl - .5) * 1.5 + exp(-(frontY - p.y) * .12) * .45); liquid *= (.42 + .72 * nz) * (1 - .35 * depth) * lerp(.55, 1.12, _Ready); liquid += hot * pow(1 - nz, 3) * .3;
                Over(d, liquid, body * .97); Over(d, lerp(mid, hot, .55 + .3 * swirl) * lerp(.6, 1.1, _Ready), skin * .95);
                // bubbles, each on its own clock
                for (int k = 0; k < 18; k++)
                {
                    float h = H(k), life = t * (.22 + .34 * H(k + 31)) + h; float turn = floor(life), g = life - turn, h2 = H(k * 3.1 + turn * 1.7); float r = lerp(1.3, 4.6, pow(H(k * 5.3 + turn), 2.2)) * (.65 + .35 * g); if (h2 > .45 + .55 * _Stir) continue;
                    float2 c = float2((H(k * 7.7 + turn * 2.3) * 2 - 1) * (R - r - 3) + sin(t * (3 + 3 * h) + h * 40) * 1.6, lerp(-L - 2, level - 1, g)); c.y = min(c.y, level + _Tilt * c.x - r * .4); c.x = clamp(c.x, r + 1 - R, R - r - 1);
                    float2 q = p - c; float e = length(q), disc = saturate((r - e) / aa + .5) * body; Over(d, hot * 1.05, disc * (.16 + .75 * smoothstep(r * .5, r, e))); Over(d, S(.95, 1, .85), saturate((r * .3 - length(q - float2(-.34, .36) * r)) / aa + .5) * body * .95);
                }
                // froth sitting on the surface
                for (int f = 0; f < 9; f++)
                {
                    float life = t * (.6 + .7 * H(f + 60)) + H(f + 70); float g = frac(life), n = floor(life), r = (1.6 + 3 * H(f * 2.3 + n)) * smoothstep(0, .35, g) * (1 - step(.93, g)) * (.45 + .55 * _Stir); if (_Fill < .03 || r < .4) continue;
                    float fx = (H(f * 9.1 + n * 1.3) * 2 - 1) * (R - 4); float2 q = p - float2(fx, level + _Tilt * fx + (H(f * 4.4 + n) - .5) * 4); float e = length(q); float disc = saturate((r - e) / aa + .5) * inside; Over(d, hot * 1.1, disc * (.3 + .65 * smoothstep(r * .45, r, e))); Over(d, S(1, 1, .9), saturate((r * .3 - length(q - float2(-.3, .35) * r)) / aa + .5) * inside * .9);
                }
                // etched marks; the longer one is how much it takes to start pouring
                float at = lerp(-L - 6, L - 3, _Mark); float line1 = saturate((.8 - abs(p.y - at)) / aa + .5) * step(p.x, 2); float ticks = 0; for (int m = 1; m < 4; m++) if (abs(m * .25 - _Mark) > .02) ticks = max(ticks, saturate((.6 - abs(p.y - lerp(-L - 6, L - 3, m * .25))) / aa + .5) * step(p.x, -10)); Over(d, S(1, 1, 1), (line1 * .7 + ticks * .45) * inside);
                // glass
                Over(d, S(.75, .95, 1), inside * (.05 + .5 * pow(abs(nx), 7))); Over(d, S(1, 1, 1), inside * smoothstep(.17, .02, abs(nx + .56)) * (.42 + .12 * sin(p.y * .05 + 1)) * smoothstep(L + 2, L - 8, abs(p.y))); Over(d, S(1, 1, 1), inside * smoothstep(.06, .01, abs(nx - .66)) * .3 * smoothstep(L - 6, L - 20, abs(p.y)));
                d.a *= i.c.a; return d;
            }
            ENDCG
        }
    }
}
