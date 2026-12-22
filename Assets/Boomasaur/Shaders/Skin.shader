Shader "Boomasaur/Skin"
{
    Properties
    {
        [MainTexture] _MainTex ("Skin", 2D) = "white" {}
        _Scales ("Scales", 2D) = "gray" {}
        _Tile ("Scale tiling", Float) = 5
        _Bump ("Scale depth", Range(0, 2)) = 0.8
        _Gloss ("Gloss", Range(0, 1)) = 0.45
        _Char ("Charred", Range(0, 1)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
        _CrackTex ("Cracks", 2D) = "black" {}
        _Crack ("Crack amount", Range(0, 1)) = 0
        _Heat ("Heat", Range(0, 1.2)) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Light.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_Scales); SAMPLER(sampler_Scales);
        TEXTURE2D(_CrackTex); SAMPLER(sampler_CrackTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Tint;
            float _Tile, _Bump, _Gloss, _Char, _Flash, _Crack, _Heat;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float3 os : TEXCOORD3; float fog : TEXCOORD4; };
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            V Vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv; o.os = v.p.xyz;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Tint.rgb;
                float3 n = normalize(i.n);
                // bump straight from the height map: no tangents needed on generated meshes
                float2 duv = i.uv * _Tile;
                float h = SAMPLE_TEXTURE2D(_Scales, sampler_Scales, duv).r;
                // scales smaller than a couple of pixels only make noise
                float clear = saturate(1.7 - max(length(ddx(duv)), length(ddy(duv))) * 130);
                float3 px = ddx(i.ws), py = ddy(i.ws), r1 = cross(py, n), r2 = cross(n, px);
                float det = dot(px, r1);
                float3 g = sign(det) * (ddx(h) * r1 + ddy(h) * r2) * _Bump * clear * 0.014;
                n = normalize(abs(det) * n - g + n * 1e-7);
                c *= 1.16 * lerp(1, lerp(0.88, 1.04, h), clear);

                float2 cuv = float2(atan2(i.os.x, i.os.z) / 6.2832 + 0.5, saturate(i.os.y / 1.5));
                half order = SAMPLE_TEXTURE2D_GRAD(_CrackTex, sampler_CrackTex, cuv, float2(0.001, 0), float2(0, 0.001)).r;
                half open = order > 0.02 && order < _Crack ? 1 : 0;
                c = lerp(c, half3(0.10, 0.04, 0.05), open);
                half3 heat = lerp(half3(0.9, 0.35, 0.1), half3(1.0, 0.8, 0.35), saturate(_Heat));
                c = lerp(c, c * half3(1.12, 0.82, 0.66), saturate(_Heat) * 0.55);
                c = lerp(c, half3(0.05, 0.045, 0.06), _Char);
                half3 o = Shade(c, i.ws, n, _Gloss * (1 - _Char), 0, i.fog);
                o += heat * open * (0.4 + _Heat * 3.2) + _Flash * half3(1, 0.93, 0.8) * 0.55;
                return half4(o, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment Nothing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 ShadowVert(A v) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.p.xyz), TransformObjectToWorldNormal(v.n), _LightDirection));
                return ApplyShadowClamping(cs);
            }
            half4 Nothing() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(A v) : SV_POSITION { return TransformObjectToHClip(v.p.xyz); }
            half4 DepthFrag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex NormalVert
            #pragma fragment NormalFrag
            struct N { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            N NormalVert(A v) { N o; o.cs = TransformObjectToHClip(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 NormalFrag(N i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
