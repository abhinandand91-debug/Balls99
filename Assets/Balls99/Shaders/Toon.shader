// Cheap candy-look lighting for blocks, balls and rails: wrapped diffuse from a fixed direction,
// one specular lobe, rim and a top-face boost. No real lights, no shadows: one pass, mobile friendly.
Shader "Balls99/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _ShadowColor ("Shadow Tint", Color) = (0.55,0.42,0.78,1)
        _LightDir ("Light Direction", Vector) = (0.35,0.85,-0.45,0)
        _Spec ("Specular", Range(0,1)) = 0.45
        _Gloss ("Gloss", Range(2,128)) = 36
        _Rim ("Rim", Range(0,1)) = 0.2
        _TopBoost ("Top Boost", Range(0,1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _ShadowColor;
            float4 _LightDir;
            half _Spec;
            half _Gloss;
            half _Rim;
            half _TopBoost;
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float3 l = normalize(_LightDir.xyz);
                half wrap = saturate(dot(n, l) * 0.5h + 0.5h);
                half3 col = _Color.rgb * lerp(_ShadowColor.rgb, half3(1,1,1), wrap);
                col += _Color.rgb * saturate(n.y) * _TopBoost;
                float3 h = normalize(l + v);
                col += pow(saturate(dot(n, h)), _Gloss) * _Spec;
                col += pow(1.0h - saturate(dot(n, v)), 3.0h) * _Rim;
                return half4(col, 1);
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
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
