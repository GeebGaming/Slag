Shader "CrashCrew/Terrain"
{
    Properties { _Low ("Lowland", Color) = (.4,.35,.25,1) _Rock ("Rock", Color) = (.35,.32,.3,1) _High ("Upper slope", Color) = (.4,.38,.36,1) _Snow ("Snow line", Float) = 900 _Bands ("Rock layers", Range(0,1)) = 0 _Thin ("Haze amount", Range(0,1)) = .4 _MaxHaze ("Most haze", Range(0,1)) = .8 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+50" }
        Pass
        {   // far scenery: one light, no shadows, its own gentler haze so peaks keep their shape
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Low, _Rock, _High; float _Snow, _Bands, _Thin, _MaxHaze;
            CBUFFER_END
            TEXTURE2D(_SurfMacro); SAMPLER(sampler_SurfMacro); half4 _HazeSun;
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                half3 N = normalize(i.n); float2 uv = i.w.xz / 170; half4 a = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv), b = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv * 4.3 + i.w.y / 90), g = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, float2(atan2(i.w.x, i.w.z) * 9, i.w.y / 60));
                half3 bump = normalize(N + half3(b.r - .5, (a.g - .5) * .4, b.g - .5) * .9); half steep = smoothstep(.86, .62, N.y + (b.b - .5) * .22); half h = saturate(i.w.y / max(_Snow, 1));
                half3 c = lerp(_Low.rgb * (.72 + .56 * a.r), lerp(_Rock.rgb, _High.rgb, h) * (.6 + .8 * b.g), steep); half layer = smoothstep(.2, .8, frac(i.w.y / 13 + a.b * .7)); c = lerp(c, c * lerp(.68, 1.22, layer), _Bands * steep); c *= lerp(1, .74 + .5 * g.a, steep);
                half snow = smoothstep(_Snow - 14, _Snow + 26, i.w.y + (b.b - .5) * 46 + (N.y - .7) * 44); c = lerp(c, half3(.82, .86, .92), snow * smoothstep(.3, .6, N.y)); c *= i.c.rgb * .72; float grey = dot(c, half3(.3, .59, .11)); c = lerp(half3(grey, grey, grey), c, .82);
                Light L = GetMainLight(); half3 lit = c * (L.color * saturate(dot(bump, L.direction)) + SampleSH(bump) * .95);
                float3 d = i.w - _WorldSpaceCameraPos; float dist = length(d); float k = unity_FogParams.x * dist * _Thin; half haze = min((1 - saturate(exp2(-k * k))) * lerp(1, .72, saturate(i.w.y / 260)), _MaxHaze); half sun = pow(saturate(dot(d / dist, L.direction)), 5);
                return half4(lerp(lit, unity_FogColor.rgb * 1.02 + _HazeSun.rgb * sun, haze), 1);
            }
            ENDHLSL
        }
    }
}
