Shader "SlagBowl/FxAir"
{   // dust, mist, distant smoke and drifting scraps: lit by the arena's own sky and sun, so it belongs to whatever hour it is
    Properties { _MainTex ("Texture", 2D) = "white" {} _Fade ("Near start, near end, ground melt, no haze", Vector) = (2,6,0,0) _Soft ("Melt into solid things", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Fade; float _Soft;
            CBUFFER_END
            float4 _SceneLight; half4 _HazeSun; // set by LightRig
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : TEXCOORD1; float4 ws : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.ws.xyz = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws.xyz); o.ws.w = o.cs.w; o.uv = i.uv; float3 d = o.ws.xyz - _WorldSpaceCameraPos; float dist = length(d); half toward = pow(saturate(dot(d / max(dist, .01), _MainLightPosition.xyz)), 6);
                half3 lit = i.c.rgb * _SceneLight.rgb * .95 + _HazeSun.rgb * toward * .5; float k = unity_FogParams.x * dist; half haze = (1 - saturate(exp2(-k * k))) * lerp(1, .5, saturate((o.ws.y - 12) / 110)) * (1 - _Fade.w);
                o.c = half4(lerp(lit, unity_FogColor.rgb + _HazeSun.rgb * toward, haze), i.c.a * smoothstep(_Fade.x, _Fade.y + .01, dist) * lerp(1, .45, haze)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); half a = t.a * i.c.a;
                if (_Soft > 0) { float2 uv = i.cs.xy / _ScaledScreenParams.xy; float back = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); a *= saturate((back - i.ws.w) / _Fade.z); }
                else if (_Fade.z > 0) a *= saturate(i.ws.y / _Fade.z);
                return half4(i.c.rgb * lerp(1, t.rgb, .35), a);
            }
            ENDHLSL
        }
    }
}
