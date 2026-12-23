Shader "CrashCrew/Screen"
{   // a stadium LED board: the feed broken into glowing dots, a rolling scan band, and a darker rim
    Properties { _MainTex ("Feed", 2D) = "black" {} _Glow ("Brightness", Float) = 1.25 _Grid ("LED grid", Vector) = (160, 90, 0, 0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST; float4 _Grid; half _Glow;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Unlit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 g = i.uv * _Grid.xy; float2 cell = frac(g) - .5; float2 at = (floor(g) + .5) / _Grid.xy;
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, at).rgb;
                half dot_ = smoothstep(.5, .28, length(cell)); half band = .9 + .1 * sin(i.uv.y * 9 - _Time.y * 3.1);
                float2 e = abs(i.uv - .5) * 2; half rim = 1 - smoothstep(.86, 1, max(e.x, e.y)) * .45;
                c = c * (.6 + .55 * dot_) * band * rim * _Glow + .012; return half4(min(c, 1.6), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); return o; }
            half frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
