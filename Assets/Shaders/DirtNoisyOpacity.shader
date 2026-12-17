Shader "Custom/DirtNoisyOpacity"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _CleanMap ("Clean Map", 2D) = "black" {}
        _DirtColor ("Dirt Color", Color) = (0.28, 0.2, 0.12, 1)
        _SecondaryColor ("Secondary Color", Color) = (0.16, 0.11, 0.06, 1)
        _ThirdColor ("Third Color", Color) = (0.36, 0.28, 0.18, 1)
        _FourthColor ("Fourth Color", Color) = (0.11, 0.08, 0.04, 1)
        _DroolColor ("Drool Color", Color) = (0.85, 0.95, 1.0, 1)
        _DroolOpacity ("Drool Opacity", Float) = 0.5
        _NoiseScale ("Noise Scale", Float) = 12.0
        _Opacity ("Opacity", Float) = 0.85
        _Cutoff ("Cutoff", Float) = 0.35
        _Softness ("Softness", Float) = 0.25
        _UseCleanVolume ("Use Clean Volume", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Offset -1, -1

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE3D(_CleanVolume);
            SAMPLER(sampler_CleanVolume);

            float3 _CleanVolumeMin;
            float3 _CleanVolumeSize;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _DirtColor;
                half4 _SecondaryColor;
                half4 _ThirdColor;
                half4 _FourthColor;
                half4 _DroolColor;
                float _DroolOpacity;
                float _NoiseScale;
                float _Opacity;
                float _Cutoff;
                float _Softness;
                float _UseCleanVolume;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float FbmNoise(float2 uv)
            {
                float value = 0.0;
                float amplitude = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    value += amplitude * ValueNoise(uv);
                    uv *= 2.0;
                    amplitude *= 0.5;
                }
                return value;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                float noise = FbmNoise(IN.uv * _NoiseScale);
                float detailNoise = FbmNoise(IN.uv * (_NoiseScale * 2.5) + 17.3);

                half3 dirt = _DirtColor.rgb;
                if (detailNoise < 0.25)
                {
                    dirt = _FourthColor.rgb;
                }
                else if (detailNoise < 0.5)
                {
                    dirt = _SecondaryColor.rgb;
                }
                else if (detailNoise > 0.75)
                {
                    dirt = _ThirdColor.rgb;
                }
                half3 finalColor = texColor.rgb * dirt;

                float alphaMask = step(_Cutoff, noise);
                float3 volumeUvw = (IN.positionWS - _CleanVolumeMin) / _CleanVolumeSize;
                half cleanValue = SAMPLE_TEXTURE3D(_CleanVolume, sampler_CleanVolume, volumeUvw).r * _UseCleanVolume;
                half dirtAlpha = saturate(alphaMask * _Opacity * texColor.a * (1.0 - cleanValue));

                float2 droolUv = float2(IN.uv.x * 6.0, IN.uv.y * 1.2) * _NoiseScale + float2(0.0, _Time.y * 0.08);
                float droolNoise = step(0.68, FbmNoise(droolUv));
                half droolMask = saturate(cleanValue * 2.0) * droolNoise * _DroolOpacity * _UseCleanVolume;

                half3 combinedColor = lerp(finalColor, _DroolColor.rgb, droolMask);
                half finalAlpha = saturate(max(dirtAlpha, droolMask));

                return half4(combinedColor, finalAlpha);
            }
            ENDHLSL
        }
    }
}
