Shader "Boomasaur/Sky"
{
    Properties
    {
        _Low ("Horizon", Color) = (1, 0.8, 0.6, 1)
        _Mid ("Middle", Color) = (0.9, 0.5, 0.5, 1)
        _High ("Zenith", Color) = (0.2, 0.2, 0.5, 1)
        _Stars ("Stars", Range(0, 1)) = 0
        _Meteor ("Meteor on screen", Vector) = (0.6, 0.87, 0, 0)
        _Near ("How close it is", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Low, _Mid, _High; float4 _Meteor; float _Stars, _Near;
            CBUFFER_END
            float _BoomAsh;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; float4 screen : TEXCOORD1; };
            V Vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; o.screen = ComputeScreenPos(o.cs); return o; }
            float Hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

            half4 Frag(V i) : SV_Target
            {
                // the camera always looks down at the island, so the sky is painted by screen height
                float2 uv = i.screen.xy / i.screen.w;
                float aspect = _ScaledScreenParams.x / _ScaledScreenParams.y;
                half3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(0.42, 0.78, uv.y));
                c = lerp(c, _High.rgb, smoothstep(0.7, 1.02, uv.y));
                c = lerp(c, lerp(half3(0.75, 0.2, 0.08), half3(0.1, 0.05, 0.08), smoothstep(0.45, 0.95, uv.y)), saturate(_BoomAsh / 22));
                float3 d = normalize(i.d), cell = floor(d * 90), f = frac(d * 90) - 0.5;
                float s = step(0.985, Hash(cell)) * smoothstep(0.32, 0.0, length(f));
                c += s * _Stars * smoothstep(0.55, 0.8, uv.y) * (0.6 + 0.4 * sin(_Time.y * 2 + Hash(cell + 7) * 40));

                float2 q = (uv - _Meteor.xy) * float2(aspect, 1), up = normalize(float2(0.8, 0.6));
                float a = length(q), size = lerp(0.004, 0.045, _Near * _Near), along = dot(q, up), side = length(q - up * along);
                float tail = saturate(1 - along / (0.1 + _Near * 0.5)) * step(0, along) * exp(-side / (size * (0.7 + max(along, 0) * 3)));
                half3 bare = c;
                c += half3(1.0, 0.5, 0.2) * tail * (0.25 + _Near) + half3(1.0, 0.8, 0.5) * exp(-a / (size * 1.6)) * (0.35 + _Near * 1.6);
                c = lerp(c, half3(2.4, 2.1, 1.5), smoothstep(size, size * 0.7, a));
                c = lerp(c, bare, saturate(_BoomAsh));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
