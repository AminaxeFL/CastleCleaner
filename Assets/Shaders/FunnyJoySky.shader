Shader "Custom/FunnyJoySky"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.25, 0.72, 1.0, 1)
        _HorizonColor ("Horizon Color", Color) = (1.0, 0.88, 0.55, 1)
        _BottomColor ("Bottom Color", Color) = (0.45, 0.85, 0.65, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.95, 0.4, 1)
        _CloudColor ("Cloud Color", Color) = (1.0, 0.96, 1.0, 1)
        _SunSize ("Sun Size", Float) = 0.12
        _CloudSpeed ("Cloud Speed", Float) = 0.15
        _CloudScale ("Cloud Scale", Float) = 4.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half4 _SunColor;
                half4 _CloudColor;
                float _SunSize;
                float _CloudSpeed;
                float _CloudScale;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1.0, 0.0)), f.x),
                    lerp(Hash21(i + float2(0.0, 1.0)), Hash21(i + float2(1.0, 1.0)), f.x),
                    f.y
                );
            }

            float Fbm(float2 uv)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * Noise(uv);
                    uv = uv * 2.15 + float2(13.7, 29.3);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float y = d.y;

                float bandY = floor(abs(y) * 5.0) / 5.0;
                half3 sky = y >= 0.0
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, bandY)
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, bandY);

                float3 sunDir = normalize(float3(0.4, 0.65, 0.5));
                float sunDist = distance(d, sunDir);
                float sunMask = step(sunDist, _SunSize);
                sky = lerp(sky, _SunColor.rgb, sunMask);

                if (y > 0.02)
                {
                    float2 cloudUv = d.xz / (y + 0.25) * _CloudScale;
                    cloudUv.x += _Time.y * _CloudSpeed;
                    float n = Fbm(cloudUv);
                    float detail = Fbm(cloudUv * 2.5 + float2(4.2, 8.1));
                    float cloudShape = n * 0.7 + detail * 0.3;
                    float cloudMask = step(0.54, cloudShape) * saturate(y * 4.0);
                    float cloudShade = step(0.64, cloudShape);
                    half3 cloudCol = lerp(_CloudColor.rgb * 0.85, _CloudColor.rgb, cloudShade);
                    sky = lerp(sky, cloudCol, cloudMask);
                }

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
