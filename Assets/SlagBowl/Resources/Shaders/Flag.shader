Shader "SlagBowl/Flag"
{   // every flag in one mesh: a vertex knows how far along its cloth it is, and the wind does the rest here
    Properties { _Lamps ("Stand lighting", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Lamps;
        CBUFFER_END
        float4 _FlagWind; // direction x and z, strength 0-1. Set by Atmosphere.cs
        // p: top of the pole. k: metres along the cloth, metres below the top, seed, 0-1 along the cloth
        float3 Cloth(float3 p, float4 k, out float3 n)
        {
            float3 w = float3(_FlagWind.x, 0, _FlagWind.y), side = float3(-w.z, 0, w.x); float g = _FlagWind.z, t = _Time.y * 6.5 + k.z, u = k.x * 1.25;
            float amp = k.w * (.32 + .34 * g), wave = sin(u - t) + .4 * sin(u * 2.1 - t * 1.7 + k.y), slope = (cos(u - t) + .84 * cos(u * 2.1 - t * 1.7 + k.y)) * amp * 1.25;
            float droop = (1 - g) * (1 - g); p += w * k.x * (1 - .28 * droop) + side * wave * amp + float3(0, k.y - k.x * (.08 + .5 * droop) * k.w, 0); n = normalize(side - w * slope); return p;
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
            struct A { float4 p : POSITION; half4 c : COLOR; float4 k : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; half3 c : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 n; o.ws = Cloth(TransformObjectToWorld(i.p.xyz), i.k, n); o.cs = TransformWorldToHClip(o.ws); Light l = GetMainLight(); half d = dot(n, l.direction); d = max(d, -d * .6); // sun shines through thin cloth
                o.c = i.c.rgb * i.c.rgb * (l.color * d * .75 + SampleSH(float3(0, 1, 0)) * .8 + _Lamps) * (.8 + .2 * dot(n, float3(-_FlagWind.y, 0, _FlagWind.x))); return o;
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
            struct A { float4 p : POSITION; float4 k : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; };
            V vert(A i) { V o; float3 n; o.cs = TransformWorldToHClip(Cloth(TransformObjectToWorld(i.p.xyz), i.k, n)); return o; }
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
            struct A { float4 p : POSITION; float4 k : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformWorldToHClip(Cloth(TransformObjectToWorld(i.p.xyz), i.k, o.n)); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
