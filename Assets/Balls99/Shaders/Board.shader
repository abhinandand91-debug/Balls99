// Dark glass play-field with glowing cell grid lines (world-space, anti-aliased with fwidth),
// a global pulse on row shift and a red danger glow near the launch line.
Shader "Balls99/Board"
{
    Properties
    {
        _NearColor ("Near Color", Color) = (0.02,0.0,0.06,1)
        _FarColor ("Far Color", Color) = (0.08,0.02,0.2,1)
        _GridColor ("Grid Color", Color) = (0.55,0.25,1,1)
        _GridOrigin ("Grid Origin (x, z)", Vector) = (0.5,1.6,0,0)
        _CellSize ("Cell Size", Float) = 1
        _LineWidth ("Line Width", Range(0.002,0.1)) = 0.018
        _GridMinZ ("Grid Start Z", Float) = 1.6
        _DangerZ ("Danger Z", Float) = 2.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _NearColor;
                half4 _FarColor;
                half4 _GridColor;
                float4 _GridOrigin;
                float _CellSize;
                float _LineWidth;
                float _GridMinZ;
                float _DangerZ;
            CBUFFER_END

            // set from code: 0..1 flash when rows move, 0..1 when blocks threaten the line
            half _Balls99GridPulse;
            half _Balls99Danger;
            half _Balls99Beat;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 col = lerp(_NearColor.rgb, _FarColor.rgb, smoothstep(0.0, 1.0, i.uv.y));

                float2 g = (i.positionWS.xz - _GridOrigin.xy) / _CellSize;
                float2 w = fwidth(g);
                float2 dist = abs(frac(g + 0.5) - 0.5);
                float2 lines = 1.0 - smoothstep(_LineWidth - w * 0.5, _LineWidth + w, dist);
                float grid = max(lines.x, lines.y) * step(_GridMinZ, i.positionWS.z);
                half glow = 0.28 + 0.5 * _Balls99GridPulse + 0.22 * _Balls99Beat;
                col += _GridColor.rgb * grid * glow;

                // soft side vignette
                half edge = abs(i.uv.x - 0.5h) * 2.0h;
                col *= 1.0h - 0.4h * edge * edge * edge;

                // danger: red glow creeping up from the launch line
                half danger = _Balls99Danger * saturate(1.0 - abs(i.positionWS.z - _DangerZ * 0.5) / _DangerZ);
                half beat = 0.6h + 0.4h * sin(_Time.y * 8.0);
                col += half3(1.0h, 0.05h, 0.2h) * danger * beat * 0.35h;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
