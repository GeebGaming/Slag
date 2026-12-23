Shader "CrashCrew/Crowd"
{   // thousands of fans in a few merged meshes: each vertex knows its fan's rhythm, so all the bouncing happens here and costs the CPU nothing
    Properties { _Boost ("Stand lighting", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Boost;
        CBUFFER_END
        float _CrowdWild, _CrowdTime; // set by Crowd.cs
        // p: position, k: x = height up the body in metres, y = rhythm 0-1, z = tempo, w = hop in metres, side: which way a fan sways
        float3 Cheer(float3 p, float4 k, float2 side)
        {
            float t = _CrowdTime * k.z + k.y * 40, beat = abs(sin(t * 2.6)), sway = sin(t * 1.3 + k.y * 9);
            float round_ = frac(atan2(p.x, p.z) / 6.2831853 - _Time.y * .045), wave = smoothstep(.0, .025, round_) * (1 - smoothstep(.035, .07, round_)); // a stadium wave runs round the ring
            p.y += beat * k.w * (.35 + 1.5 * _CrowdWild) + wave * 1.1; p.xz += side * sway * k.x * .11; return p;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 _HazeSun;
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 k : TEXCOORD0; float2 side : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; half3 c : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(Cheer(i.p.xyz, i.k, i.side)); o.cs = TransformWorldToHClip(o.ws); half3 n = normalize(TransformObjectToWorldNormal(i.n));
                Light l = GetMainLight(); half d = saturate(dot(n, l.direction) * .6 + .4); o.c = i.c.rgb * i.c.rgb * (l.color * d * d * .8 + SampleSH(n) + _Boost.rgb * (.65 + .35 * n.y)) * lerp(.55, 1, saturate(i.k.x * .8)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float dist = distance(i.ws, _WorldSpaceCameraPos), k = unity_FogParams.x * dist; half haze = (1 - saturate(exp2(-k * k))) * lerp(1, .62, saturate((i.ws.y - 12) / 110));
                half toward = pow(saturate(dot(normalize(i.ws - _WorldSpaceCameraPos), _MainLightPosition.xyz)), 6); return half4(lerp(i.c, unity_FogColor.rgb + _HazeSun.rgb * toward, haze), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float4 k : TEXCOORD0; float2 side : TEXCOORD1; }; struct V { float4 cs : SV_POSITION; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(Cheer(i.p.xyz, i.k, i.side)); return o; }
            half frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 k : TEXCOORD0; float2 side : TEXCOORD1; }; struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(Cheer(i.p.xyz, i.k, i.side)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
