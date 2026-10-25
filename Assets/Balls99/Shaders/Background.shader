// Synthwave sky drawn behind everything: deep gradient, twinkling stars, a striped retro sun sitting on the
// horizon (just above the board) and a scrolling perspective grid floor below it.
// The vertex shader writes clip space directly, so the quad covers the screen for any camera.
Shader "Balls99/Background"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.01,0.0,0.05,1)
        _HorizonColor ("Horizon", Color) = (0.42,0.03,0.42,1)
        _FloorColor ("Floor", Color) = (0.05,0.0,0.12,1)
        _GridColor ("Grid", Color) = (1.0,0.2,0.85,1)
        _SunTop ("Sun Top", Color) = (1.0,0.62,0.12,1)
        _SunBottom ("Sun Bottom", Color) = (0.95,0.08,0.5,1)
        _Horizon ("Horizon Height", Range(0,1)) = 0.74
        _SunRadius ("Sun Radius", Range(0.02,0.4)) = 0.1
        _StarDensity ("Star Density", Range(10,200)) = 70
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _FloorColor;
                half4 _GridColor;
                half4 _SunTop;
                half4 _SunBottom;
                half _Horizon;
                half _SunRadius;
                half _StarDensity;
            CBUFFER_END

            // set by CameraRig: viewport height of the board's far edge (0 = use _Horizon), 1 in the flat top-down view
            half _Balls99Horizon;
            half _Balls99Flat;
            half _Balls99Beat;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                #if UNITY_REVERSED_Z
                    float z = 0.00001;
                #else
                    float z = 0.99999;
                #endif
                o.positionCS = float4(v.positionOS.xy, z, 1);
                o.positionCS.y *= _ProjectionParams.x; // match URP's flip when rendering into a texture
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 uv = i.uv;
                float t = _Time.y;
                float _HorizonY = _Balls99Horizon > 0.01 ? _Balls99Horizon : _Horizon;
                half3 col;

                if (_Balls99Flat > 0.5)
                {
                    // top-down: deep space with stars, a magenta glow from below and a slow drifting square grid
                    col = lerp(_FloorColor.rgb, _TopColor.rgb, uv.y);
                    float2 c = float2((uv.x - 0.5) * aspect, uv.y + 0.15);
                    col += _HorizonColor.rgb * exp(-dot(c, c) * 3.0) * 0.55;
                    float2 sp = float2(uv.x * aspect, uv.y) * _StarDensity;
                    float2 cellF = floor(sp);
                    float rndF = Hash(cellF);
                    float2 starF = cellF + 0.5 + (float2(Hash(cellF + 7.1), Hash(cellF + 3.3)) - 0.5) * 0.7;
                    float twF = 0.55 + 0.45 * sin(t * (1.5 + rndF * 3.0) + rndF * 40.0);
                    col += step(0.85, rndF) * smoothstep(0.12, 0.0, length(sp - starF)) * twF * 0.8;
                    float2 g = float2(uv.x * aspect, uv.y - t * 0.02) * 9.0;
                    float2 gd = abs(frac(g) - 0.5);
                    col += _GridColor.rgb * smoothstep(0.04, 0.0, 0.5 - max(gd.x, gd.y)) * (0.12 + 0.1 * _Balls99Beat);
                    return half4(col, 1);
                }

                if (uv.y >= _HorizonY)
                {
                    // sky
                    float h = saturate((uv.y - _HorizonY) / (1.0 - _HorizonY));
                    col = lerp(_HorizonColor.rgb, _TopColor.rgb, sqrt(h));

                    // stars
                    float2 sp = float2(uv.x * aspect, uv.y) * _StarDensity;
                    float2 cell = floor(sp);
                    float rnd = Hash(cell);
                    float2 starPos = cell + 0.5 + (float2(Hash(cell + 7.1), Hash(cell + 3.3)) - 0.5) * 0.7;
                    float d = length(sp - starPos);
                    float twinkle = 0.55 + 0.45 * sin(t * (1.5 + rnd * 3.0) + rnd * 40.0);
                    col += step(0.82, rnd) * smoothstep(0.12, 0.0, d) * twinkle * h;

                    // retro sun with horizontal cut stripes on its lower half
                    float2 sc = float2((uv.x - 0.5) * aspect, uv.y - (_HorizonY + _SunRadius * 0.55));
                    float sd = length(sc);
                    float sunMask = smoothstep(_SunRadius, _SunRadius - 0.004, sd);
                    float sv = saturate(sc.y / _SunRadius * 0.5 + 0.5);
                    float stripeZone = saturate(1.0 - sv * 1.8);
                    float stripes = step(stripeZone * 0.55, frac(sv * 9.0 + t * 0.15));
                    half3 sun = lerp(_SunBottom.rgb, _SunTop.rgb, sv);
                    col = lerp(col, sun * (1.0 + 0.18 * _Balls99Beat), sunMask * stripes);
                    col += _SunBottom.rgb * exp(-max(sd - _SunRadius, 0.0) * 22.0) * 0.25;
                }
                else
                {
                    // perspective grid floor scrolling towards the viewer
                    float below = _HorizonY - uv.y;
                    float depth = 0.06 / max(below, 0.001);
                    float gz = frac(depth * 6.0 - t * 0.6);
                    float gx = frac((uv.x - 0.5) * aspect * depth * 12.0 + 0.5);
                    float lineZ = smoothstep(0.08 * (1.0 + depth), 0.0, min(gz, 1.0 - gz));
                    float lineX = smoothstep(0.06 * (1.0 + depth), 0.0, min(gx, 1.0 - gx));
                    float fade = saturate(below * 3.5);
                    col = lerp(_HorizonColor.rgb * 0.6, _FloorColor.rgb, saturate(below * 4.0));
                    col += _GridColor.rgb * max(lineX, lineZ) * fade * (0.55 + 0.35 * _Balls99Beat);
                }

                // horizon glow line
                col += _GridColor.rgb * exp(-abs(uv.y - _HorizonY) * 90.0) * 0.6;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
