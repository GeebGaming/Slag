Shader "SlagBowl/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (.2,.4,.7,1) _Mid ("Horizon", Color) = (.9,.7,.5,1) _Bot ("Ground", Color) = (.3,.25,.2,1)
        _SunDir ("Sun Dir", Vector) = (0,.3,1,0) _SunCol ("Sun Color", Color) = (1,.8,.5,1) _Stars ("Stars", Float) = 0 _Cloud ("Cloud cover", Range(0,1)) = .4 _Haze ("Horizon haze", Range(0,1)) = .4
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Top, _Mid, _Bot, _SunCol; float4 _SunDir; float _Stars, _Cloud, _Haze;
            struct v2f { float4 p:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert(float4 v:POSITION) { v2f o; o.p = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float h3(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) { float3 i = floor(x), f = frac(x); f = f*f*(3-2*f);
                return lerp(lerp(lerp(h3(i),h3(i+float3(1,0,0)),f.x),lerp(h3(i+float3(0,1,0)),h3(i+float3(1,1,0)),f.x),f.y),
                            lerp(lerp(h3(i+float3(0,0,1)),h3(i+float3(1,0,1)),f.x),lerp(h3(i+float3(0,1,1)),h3(i+float3(1,1,1)),f.x),f.y),f.z); }
            float fbm(float3 p) { float a = .5, v = 0; for (int k = 0; k < 5; k++) { v += a * n3(p); p = p * 2.13 + float3(3.1, 1.7, 5.3); a *= .5; } return v; }
            half4 frag(v2f i):SV_Target
            {
                float3 d = normalize(i.d), S = normalize(_SunDir.xyz); float y = d.y, s = saturate(dot(d, S));
                // thin air overhead, thick air at the horizon
                float air = exp(-max(y, 0) * lerp(6.5, 3, _Haze)); half3 c = lerp(_Top.rgb * lerp(1, .78, saturate(y)), _Mid.rgb, air); if (y < 0) c = lerp(_Mid.rgb, _Bot.rgb, saturate(-y * 6));
                // light scattered around the sun, then the disc itself
                half3 glow = _SunCol.rgb * (pow(s, 5) * .10 + pow(s, 40) * .22 + pow(s, 350) * .6) * lerp(1, .8, air); c += glow; float disc = smoothstep(.99965, .99985, s);
                if (y > .015)
                {
                    float2 uv = d.xz / (y + .16) + _Time.y * float2(.0045, .0026); /* the clouds drift */ float3 q = float3(uv * 1.15, 1.3); float w = fbm(q * .7 + 9) * 1.4; float n = fbm(q + w * .55); float cover = lerp(.66, .36, _Cloud); float cl = smoothstep(cover, cover + .26, n) * smoothstep(.015, .16, y);
                    if (cl > .001)
                    {
                        float shade = fbm(q + w * .55 + float3(S.xz * .16, 0)); float lit = saturate(.62 + (n - shade) * 3.2); half3 dark = lerp(_Top.rgb, _Mid.rgb, .55) * .72, bright = _Mid.rgb * .8 + _SunCol.rgb * (.34 + .9 * pow(s, 8));
                        half3 cc = lerp(dark, bright, lit * (1 - cl * .35)); cc = lerp(cc, _Mid.rgb, air * .55); c = lerp(c, cc, cl * .9); disc *= 1 - cl;
                    }
                    float3 g = d * 260; float st = h3(floor(g)); float3 f = frac(g) - .5; c += _Stars * smoothstep(.9988, 1, st) * smoothstep(.45, .05, length(f)) * saturate(y * 4) * (1 - cl) * 1.5;
                }
                c += _SunCol.rgb * disc * 9 * step(0, y); return half4(c, 1);
            }
            ENDCG
        }
    }
}
