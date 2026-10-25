// Neon puck for the built-in cylinder (radius 0.5, y in [-1,1]): dark glass cap with a bright rim ring,
// glowing sides brighter towards the top, fresnel edge. Bright values feed the bloom pass.
Shader "Balls99/NeonBlock"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.2,0.5,1)
        _CapDark ("Cap Darkness", Range(0,1)) = 0.1
        _Intensity ("Intensity", Range(0.5,2)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _CapDark;
            half _Intensity;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
                float capFlag : TEXCOORD3;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.positionOS = v.positionOS.xyz;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(ws);
                o.capFlag = v.normalOS.y;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 c = _Color.rgb * _Intensity;
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                half fres = pow(1.0h - saturate(dot(n, v)), 2.5h);

                if (i.capFlag > 0.5)
                {
                    float r = length(i.positionOS.xz) * 2.0; // 0 centre .. 1 edge
                    half ring = smoothstep(0.66, 0.76, r) * (1.0 - smoothstep(0.9, 1.0, r));
                    half inner = r * r * 0.15;
                    half3 col = c * (_CapDark + inner) + c * ring * 0.9;
                    return half4(col, 1);
                }
                if (i.capFlag < -0.5) return half4(c * 0.1, 1);

                half h = saturate(i.positionOS.y * 0.5 + 0.5);
                half3 side = c * lerp(0.3h, 0.85h, h) + fres * c * 0.35;
                return half4(side, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
