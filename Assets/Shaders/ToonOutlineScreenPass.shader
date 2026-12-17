Shader "Custom/ToonOutlineScreenPass"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.05, 0.05, 0.05, 1)
        _OutlineThickness ("Outline Thickness", Float) = 1.0
        _DepthThreshold ("Depth Threshold", Float) = 0.8
        _NormalThreshold ("Normal Threshold", Float) = 0.85
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "ToonOutlinePass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineThickness;
                float _DepthThreshold;
                float _NormalThreshold;
            CBUFFER_END

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 texel = _BlitTexture_TexelSize.xy * _OutlineThickness;

                float2 uv0 = uv + float2(-texel.x, -texel.y);
                float2 uv1 = uv + float2(texel.x, texel.y);
                float2 uv2 = uv + float2(texel.x, -texel.y);
                float2 uv3 = uv + float2(-texel.x, texel.y);

                float d0 = LinearEyeDepth(SampleSceneDepth(uv0), _ZBufferParams);
                float d1 = LinearEyeDepth(SampleSceneDepth(uv1), _ZBufferParams);
                float d2 = LinearEyeDepth(SampleSceneDepth(uv2), _ZBufferParams);
                float d3 = LinearEyeDepth(SampleSceneDepth(uv3), _ZBufferParams);

                float depthEdge = sqrt(pow(d0 - d1, 2.0) + pow(d2 - d3, 2.0));
                float depthMask = smoothstep(_DepthThreshold * d0 * 0.1, _DepthThreshold * d0 * 0.5, depthEdge);

                float3 n0 = SampleSceneNormals(uv0);
                float3 n1 = SampleSceneNormals(uv1);
                float3 n2 = SampleSceneNormals(uv2);
                float3 n3 = SampleSceneNormals(uv3);

                float3 nd0 = n0 - n1;
                float3 nd1 = n2 - n3;
                float normalEdge = sqrt(dot(nd0, nd0) + dot(nd1, nd1));
                float normalMask = smoothstep(_NormalThreshold, _NormalThreshold + 0.3, normalEdge);

                float edge = max(depthMask, normalMask);

                half4 sceneColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float lum = dot(sceneColor.rgb, half3(0.299, 0.587, 0.114));
                float celLum = floor(lum * 32.0 + 0.5) / 32.0;
                half3 saturated = lerp(half3(lum, lum, lum), sceneColor.rgb, 1.5);
                half3 celColor = saturated * (celLum / max(lum, 0.001));

                float steppedTime = floor(_Time.y * 2.0) * 0.5;
                float hatchOffset = frac(steppedTime * 0.37) * 10.0;
                float hatch1 = step(0.8, frac((input.positionCS.x + input.positionCS.y) * 0.14 + hatchOffset));
                float hatch2 = step(0.8, frac((input.positionCS.x - input.positionCS.y) * 0.14 - hatchOffset));
                float shadowStroke = step(lum, 0.22) * hatch1 * 0.45 + step(lum, 0.1) * hatch2 * 0.45;

                half3 Color = lerp(celColor, _OutlineColor.rgb, saturate(edge * _OutlineColor.a + shadowStroke));
                return half4(Color, 1.0);
            }
            ENDHLSL
        }
    }
}
