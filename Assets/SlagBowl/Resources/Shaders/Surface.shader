Shader "SlagBowl/Surface"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1) [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0,1)) = .2 _Metallic ("Metallic", Range(0,1)) = 0 _Grain ("Surface detail", Range(0,1)) = 1 _Paint ("Car paint", Float) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0) _EmissionMap ("Emission palette", 2D) = "white" {}
        _Wear ("Battle damage", Range(0,1)) = 0 _Flash ("Hit flash", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor, _EmissionColor, _Flash; half _Smoothness, _Metallic, _Grain, _Paint, _Wear;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_SurfRoad); SAMPLER(sampler_SurfRoad); TEXTURE2D(_SurfWall); SAMPLER(sampler_SurfWall); TEXTURE2D(_SurfMacro); SAMPLER(sampler_SurfMacro);
            half _Wet, _Dusty; half4 _DustCol, _HazeSun;

            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 look : COLOR; float4 place : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 os : TEXCOORD2; float3 on : TEXCOORD3; float2 uv : TEXCOORD4; half4 look : TEXCOORD5; float4 face : TEXCOORD6; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); float4x4 m = GetObjectToWorldMatrix();
                // object space scaled to metres: static scenery lines up with the world, moving things carry their own grain
                o.os = i.p.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)); o.on = i.n; o.uv = i.uv; o.look = i.look; o.face = i.place; if (_Paint > .5 && i.place.w > 6.5) o.os = i.place.xyz; return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 N = normalize(i.n); float dist = distance(i.ws, _WorldSpaceCameraPos); half4 pal = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv), em = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv);
                half3 col = _BaseColor.rgb * pal.rgb; half smooth = _Paint > .5 ? pal.a : _Smoothness, metal = _Paint > .5 ? em.a : _Metallic, occ = 1;

                float3 an = abs(i.on); float2 uv; float3 T, B;
                if (an.y > an.x && an.y > an.z) { uv = i.os.xz; T = float3(1,0,0); B = float3(0,0,1); } else if (an.x > an.z) { uv = i.os.zy; T = float3(0,0,1); B = float3(0,1,0); } else { uv = i.os.xy; T = float3(1,0,0); B = float3(0,1,0); }
                half ground = step(.9, N.y) * step(i.ws.y, .35) * (1 - _Paint), up = saturate(N.y); half near = saturate(1.15 - dist / 90);
                half4 macro = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv / 61), mid = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv.yx / 13.7 + .37);

                half4 s; half bump;
                if (ground > .5) { half4 a = SAMPLE_TEXTURE2D(_SurfRoad, sampler_SurfRoad, uv / 4.3), b = SAMPLE_TEXTURE2D(_SurfRoad, sampler_SurfRoad, float2(uv.x * .8 - uv.y * .6, uv.x * .6 + uv.y * .8) / 11.9); s = a * .62 + b * .38; bump = lerp(.55, 1.1, _Dusty); }
                else { s = SAMPLE_TEXTURE2D(_SurfWall, sampler_SurfWall, uv / (_Paint > .5 ? 1.7 : 3.1)); bump = _Paint > .5 ? (pal.a > .9 ? 0 : .035) : .45; }
                half g = _Grain;
                col *= lerp(1, s.r * 2, g * (ground > .5 ? .62 : _Paint > .5 ? .06 : .5)); col *= lerp(1, .72 + .56 * macro.r, g * (_Paint > .5 ? 0 : .9)); smooth = saturate(smooth + (s.g - .5) * .32 * g * (1 - metal));

                if (_Paint > .5)
                {
                    // years of use on the modelled cars. The points say what is an edge, what sits in a corner and what can rust at all; a mesh without that is all white and stays clean
                    half ao = i.look.r, edge = 1 - i.look.g, wears = 1 - i.look.b; half4 wa = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv * .43 + i.look.a), wb = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv * 2.7 + .4);
                    col *= lerp(.8, 1, i.look.a); col = lerp(col, dot(col, half3(.3, .5, .2)) * half3(1.1, 1.06, 1), wears * smoothstep(.4, .75, wa.r) * .22 * saturate(i.on.y + .3)); // sun-bleached on top
                    half low = saturate((1 - ao) * .7 + saturate((.8 - i.os.y) * .6)), blot = wa.g * .62 + wb.r * .38, chip = edge * .62 + (wb.g - .5) * .75 + (wa.r - .5) * .5 - .36;
                    half rust = max(smoothstep(-.12, .02, chip) * step(.02, edge) * .8, smoothstep(.0, .09, blot - lerp(.74, .56, low))) * wears, bare = smoothstep(.02, .07, chip) * step(.02, edge) * wears;
                    col = lerp(col, lerp(half3(.17, .075, .035), half3(.36, .17, .07), wb.b), rust * .88); smooth = lerp(smooth, .16, rust); metal *= 1 - rust; col = lerp(col, half3(.46, .45, .43), bare * .9); smooth = lerp(smooth, .5, bare); metal = lerp(metal, .8, bare);
                    col *= lerp(.3, 1, ao); occ *= ao;
                    // road dirt settles low on the body and dulls the clear coat
                    half grime = saturate((.95 - i.os.y) * 1.1) * smoothstep(.36, .72, mid.g) * .42 * step(.05, dot(pal.rgb, 1)) * step(pal.a, .9); col = lerp(col, _DustCol.rgb * .55, grime); smooth *= 1 - grime * .75;
                    if (_Wear > .01)
                    {   // battle damage: soot blooms in patches, bare-metal scratches, and the glass crazes over
                        half glass = step(.9, pal.a), w = _Wear;
                        half soot = smoothstep(1.02 - w * .75, 1.1 - w * .75, macro.g * .55 + mid.r * .65) * (1 - glass);
                        half4 sc = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, float2(uv.x * 2.3, uv.y * .21) + .61);
                        half scratch = smoothstep(.9 - w * .14, .93 - w * .14, sc.b) * (1 - soot) * (1 - glass) * saturate(w * 3);
                        half4 cr = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv * .9 + .23);
                        half crack = (1 - smoothstep(.0, .035, abs(cr.r - .5))) * glass * smoothstep(.3, .65, w);
                        col = lerp(col, half3(.05, .045, .04), soot * .92); smooth = lerp(smooth, .08, soot);
                        col = lerp(col, half3(.62, .62, .6), scratch * .8); smooth = lerp(smooth, .55, scratch); metal = lerp(metal, 1, scratch * .6);
                        col = lerp(col, half3(.85, .88, .9), crack * .85); smooth = lerp(smooth, .2, crack);
                    }
                }
                else if (ground > .5)
                {
                    half stain = smoothstep(.56, .8, mid.b) * (1 - _Dusty); col *= 1 - stain * .42; smooth += stain * .16;
                    half pud = smoothstep(.53, .68, macro.b * .74 + mid.r * .2 + s.r * .06) * _Wet; col *= lerp(1, .7, _Wet); col *= 1 - pud * .2; smooth = lerp(smooth, .46 + s.g * .2, _Wet); smooth = lerp(smooth, .91, pud); bump *= 1 - pud * .92;
                }
                else
                {
                    if (i.look.b < .7)
                    {   // arena pieces built from blocks: x y = where on its own face, z w = half the size of that face. Steel chips and rusts, concrete breaks at the edges, has joints and stains
                        float2 gap = i.face.zw - abs(i.face.xy); float e = min(gap.x, gap.y), px = max(fwidth(e), .001); half top = i.look.g, steel = step(i.look.b, .25); half4 wa = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv * .31 + i.look.a), wb = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, uv * 1.9 + .4);
                        half rim = 1 - smoothstep(0, min(.05 + .22 * wa.r, min(i.face.z, i.face.w) * .55), e); col *= .88 + .24 * i.look.a; float fromTop = i.face.w - i.face.y; half run = (1 - top) * smoothstep(.42, .7, SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, float2((uv.x + uv.y * .02) * .7, uv.y * .035) + i.look.a).r) * exp(-fromTop * .75) * step(.4, i.face.w);
                        half chip = rim * .55 + (wb.g - .5) * .8 + (wa.r - .5) * .6 - .3, rust = steel * saturate(smoothstep(-.08, .04, chip) * step(.03, rim) + smoothstep(.0, .1, wa.g * .6 + wb.r * .4 - .66) + run * .75); half bare = steel * smoothstep(.06, .12, chip) * step(.03, rim);
                        col = lerp(col, lerp(half3(.17, .08, .04), half3(.37, .18, .08), wb.b), rust * .85); smooth = lerp(smooth, .1, rust); col = lerp(col, half3(.31, .3, .29), bare * .6); metal = bare * .5;
                        half conc = 1 - steel, broke = conc * smoothstep(-.05, .03, chip) * step(.03, rim); col = lerp(col, col * lerp(.55, 1.45, wb.b), broke * .8); col *= 1 - conc * run * .5; col *= 1 - conc * smoothstep(.55, .75, wa.b) * .22;
                        float2 grid = abs(frac((i.face.xy + i.face.zw) / (i.face.zw * 2 / max(1, round(i.face.zw * 2 / 3.6))) + .5) - .5) * 3.6; float2 inner = step(1.9, i.face.zw) * step(.3, gap); half joint = max(inner.x * (1 - smoothstep(.02, .035 + px, grid.x)), inner.y * (1 - smoothstep(.02, .035 + px, grid.y))) * saturate(.05 / px); col *= 1 - conc * joint * .6;
                    }
                    half streak = SAMPLE_TEXTURE2D(_SurfMacro, sampler_SurfMacro, float2(uv.x / 19, uv.y / 90)).a; half side = 1 - up; col *= 1 - side * smoothstep(.5, .82, streak) * .24 * g;
                    half low = side * saturate(1 - i.ws.y / 2.2) * (.35 + .65 * mid.g) * g; col = lerp(col, _DustCol.rgb * .5, low * .5); occ = 1 - low * .3; smooth = lerp(smooth, max(smooth, .55), _Wet * up * .8 * g);
                }
                half2 nt = (s.ba * 2 - 1) * bump * near * g; N = normalize(N + TransformObjectToWorldDir(T) * nt.x + TransformObjectToWorldDir(B) * nt.y);

                InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = N; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws); d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.bakedGI = SampleSH(N); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = half4(1,1,1,1);
                SurfaceData f = (SurfaceData)0; f.albedo = col; f.metallic = metal; f.smoothness = saturate(smooth); f.occlusion = occ; f.alpha = 1; f.emission = _EmissionColor.rgb * em.rgb;
                {   // hit flash and heal glow: strongest at the silhouette, never more than a soft overexposure
                    half rim = pow(1 - saturate(dot(N, GetWorldSpaceNormalizeViewDir(i.ws))), 2); f.emission += min(_Flash.rgb, 2) * (.3 + .7 * rim) * _Flash.a;
                }
                half3 c = UniversalFragmentPBR(d, f).rgb;
                // distance haze that brightens toward the sun
                float k = unity_FogParams.x * dist; half haze = (1 - saturate(exp2(-k * k))) * lerp(1, .62, saturate((i.ws.y - 12) / 110)); half toward = pow(saturate(dot(-d.viewDirectionWS, _MainLightPosition.xyz)), 6); c = lerp(c, unity_FogColor.rgb + _HazeSun.rgb * toward, haze); return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition; struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - w);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, l)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p.xyz); return o; }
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
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
