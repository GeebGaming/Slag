Shader "CrashCrew/FxPuff"
{
    Properties { _Glow ("Glow", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Back ZWrite Off
        Pass
        {   // a sphere drawn as a soft cloud: thick where you look through its middle, torn up by noise at the rim
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Glow; float4 _SceneLight, _MainLightPosition, _BlastPos[3], _BlastCol[3];
            struct a { float4 v:POSITION; float3 n:NORMAL; fixed4 c:COLOR; };
            struct v2f { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; fixed4 c:COLOR; };
            v2f vert(a i) { v2f o; o.p = UnityObjectToClipPos(i.v); o.w = mul(unity_ObjectToWorld, i.v).xyz; o.n = UnityObjectToWorldNormal(i.n); o.c = i.c; return o; }
            float h3(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) { float3 i = floor(x), f = frac(x); f = f*f*(3-2*f);
                return lerp(lerp(lerp(h3(i),h3(i+float3(1,0,0)),f.x),lerp(h3(i+float3(0,1,0)),h3(i+float3(1,1,0)),f.x),f.y),
                            lerp(lerp(h3(i+float3(0,0,1)),h3(i+float3(1,0,1)),f.x),lerp(h3(i+float3(0,1,1)),h3(i+float3(1,1,1)),f.x),f.y),f.z); }
            half4 frag(v2f i):SV_Target
            {
                float3 N = normalize(i.n), V = _WorldSpaceCameraPos - i.w; float dist = length(V); V /= dist; float face = saturate(dot(N, V)); float3 q = i.w * 1.15 - float3(0, _Time.y * .9, 0);
                float t = n3(q) * .55 + n3(q * 2.3 + 5) * .3 + n3(q * 5.1 + 11) * .15; float body = smoothstep(.12, .85, face * .95 + (t - .5) * .9); float alpha = body * i.c.a * saturate(dist * .5 - .4);
                half3 c;
                if (_Glow > 0)
                {   // hot core, orange body, sooty edge
                    float heat = saturate(face * .75 + (t - .42) * 1.5); half3 fire = lerp(half3(.16, .05, .03), half3(1, .12, .012), smoothstep(.08, .5, heat)); fire = lerp(fire, half3(1, .27, .035), smoothstep(.5, .95, heat)); float a = i.c.a, burn = smoothstep(.22, .82, a);
                    // brighter than white when it is young, so the bloom catches it; then it chokes into soot with the fire still showing through the cracks
                    half3 hot = fire * (1 + _Glow * heat * heat * (.5 + .6 * pow(a, 10))); float crack = smoothstep(.56, .34, t) * smoothstep(.15, .7, a);
                    half3 soot = half3(.055, .05, .048) * _SceneLight.rgb * (.8 + N.y * .5) + half3(1, .26, .05) * crack * _Glow * .7; c = lerp(soot, hot, saturate(burn * 1.7 - (1 - heat) * .9)) * i.c.rgb; alpha = body * saturate(a * 1.5) * saturate(dist * .5 - .4) * .95;
                }
                else { float3 L = normalize(_MainLightPosition.xyz); float lit = saturate(dot(N, L) * .5 + .5) * .75 + N.y * .12 + .16; half3 glow = 0; for (int k = 0; k < 3; k++) { float3 d = _BlastPos[k].xyz - i.w; float l = dot(d, d); glow += _BlastCol[k].rgb * saturate(dot(N, d) / sqrt(l + .01) * .5 + .5) / (1 + l * _BlastPos[k].w); }
                    c = i.c.rgb * (_SceneLight.rgb * lit + glow * .8) * (.72 + .56 * t); alpha *= .74; }
                return half4(c, alpha);
            }
            ENDCG
        }
    }
}
