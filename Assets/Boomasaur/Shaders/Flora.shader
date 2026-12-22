Shader "Boomasaur/Flora"
{
    Properties
    {
        _Sway ("Sway", Float) = 1
        _Gloss ("Gloss", Range(0, 1)) = 0.12
        _Glow ("Glow", Range(0, 4)) = 0
        _Char ("Charred", Range(0, 1)) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Light.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Sway, _Gloss, _Glow, _Char;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

        float3 Sway(float3 ws, float amount)
        {
            float t = _Time.y;
            float2 wind = float2(sin(t * 1.3 + ws.x * 0.35 + ws.z * 0.2), sin(t * 1.7 + ws.z * 0.4)) * 0.05;
            float2 away = ws.xz - _BoomBlast.xz;
            float dist = length(away) + 0.01, push = exp(-abs(dist - _BoomRing) * 0.8) * step(0.01, _BoomRing) * 0.6;
            ws.xz += (wind + away / dist * push) * amount * _Sway;
            return ws;
        }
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
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; float fog : TEXCOORD3; };

            V Vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.ws = Sway(TransformObjectToWorld(v.p.xyz), v.c.a);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c; o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n) * (front ? 1 : -1);
                half3 c = lerp(i.c.rgb * _Tint.rgb, half3(0.06, 0.05, 0.06), _Char);
                half hot = _Glow * saturate((i.c.r - i.c.b * 1.6 - 0.25) * 2.5);
                half3 ember;
                c = Ash(c, i.ws, ember);
                return half4(Shade(c, i.ws, n, _Gloss, hot, i.fog) + ember, 1);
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
                float3 ws = Sway(TransformObjectToWorld(v.p.xyz), v.c.a);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(v.n), _LightDirection)));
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
            float4 DepthVert(A v) : SV_POSITION { return TransformWorldToHClip(Sway(TransformObjectToWorld(v.p.xyz), v.c.a)); }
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
            N NormalVert(A v) { N o; o.cs = TransformWorldToHClip(Sway(TransformObjectToWorld(v.p.xyz), v.c.a)); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 NormalFrag(N i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
