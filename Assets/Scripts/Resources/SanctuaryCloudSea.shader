Shader "Sanctuary/Cloud Sea"
{
    Properties
    {
        _Shadow ("Cloud shadow", Color) = (0.27, 0.43, 0.64, 1)
        _Mist ("Distant overcast", Color) = (0.66, 0.77, 0.88, 1)
        [HDR] _Sunlit ("Cloud highlights", Color) = (1.21, 1.17, 1.11, 1)
        _CloudNoise ("Cloud density", 3D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shadow;
                half4 _Mist;
                half4 _Sunlit;
            CBUFFER_END

            TEXTURE3D(_CloudNoise);
            SAMPLER(sampler_CloudNoise);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            float Density(float3 position, float3 wind)
            {
                float altitude = (position.y + 44.0) / 39.0;
                float3 uv = position * float3(0.008, 0.011, 0.008) + wind + float3(0.13, 0.42, 0.29);
                float4 field = SAMPLE_TEXTURE3D_LOD(_CloudNoise, sampler_CloudNoise, uv, 0);
                float billows = dot(field, float4(0.38, 0.33, 0.20, 0.09));
                float ceiling = smoothstep(0.23, 1.0, altitude) * 0.23;
                float banks = smoothstep(0.40 + ceiling, 0.52 + ceiling, billows);
                float softBase = 0.11 * (1.0 - smoothstep(0.14, 0.42, altitude));
                return (banks + softBase) * smoothstep(0.0, 0.21, altitude) *
                    (1.0 - smoothstep(0.74, 1.0, altitude));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float3 wind = float3(0.0042, 0.0006, -0.0026) * _Time.y;
                float4 overcast = SAMPLE_TEXTURE3D_LOD(_CloudNoise, sampler_CloudNoise,
                    direction * 1.08 + wind * 0.32 + 0.34, 0);
                half3 background = lerp(_Mist.rgb, _Sunlit.rgb,
                    smoothstep(0.23, 0.74, dot(overcast, float4(0.59, 0.26, 0.11, 0.04))) * 0.66);
                if (direction.y >= -0.01) return half4(background, 1);

                float cameraHeight = _WorldSpaceCameraPos.y;
                float start = max(0.0, (-5.0 - cameraHeight) / direction.y);
                float end = min(210.0, (-44.0 - cameraHeight) / direction.y);
                if (end <= start) return half4(background, 1);

                const int StepCount = 30;
                const float3 towardSun = float3(-0.57, 0.71, -0.42);
                float stride = (end - start) / StepCount;
                // Stagger the samples per pixel to soften visible bands at shallow angles.
                float jitter = frac(52.9829189 * frac(dot(floor(input.positionCS.xy), float2(0.06711056, 0.00583715))));
                float distance = start + stride * (0.25 + 0.5 * jitter);
                float3 ray = _WorldSpaceCameraPos + direction * distance;
                half3 light = 0;
                float visibility = 1.0;
                [loop]
                for (int i = 0; i < StepCount; i++)
                {
                    float density = Density(ray, wind);
                    if (density > 0.008)
                    {
                        float blocker = Density(ray + towardSun * 3.5, wind) * 0.58 +
                            Density(ray + towardSun * 10.0, wind) * 0.30 +
                            Density(ray + towardSun * 19.0, wind) * 0.12;
                        float sunshine = exp2(-blocker * 5.2);
                        float rise = saturate((ray.y + 42.0) / 36.0);
                        half3 shade = lerp(_Shadow.rgb, _Sunlit.rgb, saturate(sunshine * 0.92 + rise * 0.18));
                        float distanceMist = smoothstep(65.0, 210.0, distance);
                        shade = lerp(shade, background, distanceMist * 0.70);
                        float opacity = 1.0 - exp2(-density * stride * 0.62);
                        light += shade * (visibility * opacity);
                        visibility *= 1.0 - opacity;
                        if (visibility < 0.012) break;
                    }
                    ray += direction * stride;
                    distance += stride;
                }
                return half4(light + background * visibility, 1);
            }
            ENDHLSL
        }
    }
}
