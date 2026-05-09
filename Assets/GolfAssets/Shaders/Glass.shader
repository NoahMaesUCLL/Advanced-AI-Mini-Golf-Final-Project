Shader "SimpleLit/Glass"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor][HDR] _Color ("Color", Color) = (1, 1, 1, 0.5)
        _BlurStrength("Blur Strength", Range(0, 1)) = 1
        _Gloss("Gloss", Range(0, 1)) = 1
        _Thickness("Thickness", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 PositionOS : POSITION;
                float3 NormalOS : NORMAL;
                float2 UV : TEXCOORD0;
            };

            struct VertexToFragment
            {
                float4 PositionHCS : SV_POSITION;
                float3 NormalWS : TEXCOORD0;
                float2 UV : TEXCOORD1;
                float3 PositionWS : TEXCOORD2;
                float4 PositionSS : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Color;
                float _BlurStrength;
                float _Gloss;
                float _Thickness;
            CBUFFER_END

            float4 ComputeGlassScreenPos(float4 positionHCS)
            {
                float4 output = positionHCS * 0.5;
                output.xy = float2(output.x, output.y * _ProjectionParams.x) + output.w;
                output.zw = positionHCS.zw;
                return output;
            }

            float4 GetBaseColor(float2 uv)
            {
                float2 baseUV = TRANSFORM_TEX(uv, _BaseMap);
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, baseUV);
                return tex * _Color;
            }

            float GetDirectLightFalloff(float3 normalWS, float3 lightDirection)
            {
                return saturate(dot(normalWS, lightDirection));
            }

            float GetSpecularFalloff(float3 normalWS, float3 positionWS, float3 lightDirection)
            {
                float3 viewDir = normalize(GetCameraPositionWS() - positionWS);
                float3 halfDir = normalize(viewDir + lightDirection);

                float specular = saturate(dot(normalWS, halfDir));
                specular = pow(specular, lerp(8.0, 512.0, _Gloss));

                return specular;
            }

            float3 BlurSample(float2 uv, float kernel, float weight)
            {
                float2 offsetX = float2(_CameraOpaqueTexture_TexelSize.x * kernel * _BlurStrength, 0);
                float2 offsetY = float2(0, _CameraOpaqueTexture_TexelSize.y * kernel * _BlurStrength);

                float3 sum = 0;

                sum += SampleSceneColor(uv + offsetY) * weight * 0.125;
                sum += SampleSceneColor(uv - offsetY) * weight * 0.125;
                sum += SampleSceneColor(uv + offsetX) * weight * 0.125;
                sum += SampleSceneColor(uv - offsetX) * weight * 0.125;

                sum += SampleSceneColor(uv + offsetX + offsetY) * weight * 0.125;
                sum += SampleSceneColor(uv + offsetX - offsetY) * weight * 0.125;
                sum += SampleSceneColor(uv - offsetX - offsetY) * weight * 0.125;
                sum += SampleSceneColor(uv - offsetX + offsetY) * weight * 0.125;

                return sum;
            }

            float3 GetBlurredScreenColor(float2 uv)
            {
                float3 sum = 0;

                sum += BlurSample(uv, 10.0, 0.02);
                sum += BlurSample(uv, 9.0, 0.02);

                sum += BlurSample(uv, 8.5, 0.06);
                sum += BlurSample(uv, 8.0, 0.06);
                sum += BlurSample(uv, 7.5, 0.06);

                sum += BlurSample(uv, 7.0, 0.05);
                sum += BlurSample(uv, 6.5, 0.05);
                sum += BlurSample(uv, 6.0, 0.05);
                sum += BlurSample(uv, 5.5, 0.05);

                sum += BlurSample(uv, 4.5, 0.065);
                sum += BlurSample(uv, 4.0, 0.065);
                sum += BlurSample(uv, 3.5, 0.065);
                sum += BlurSample(uv, 3.0, 0.065);

                sum += BlurSample(uv, 2.0, 0.28);
                sum += SampleSceneColor(uv) * 0.04;

                return sum;
            }

            float3 BlendWithBackground(float4 color, float2 screenUV)
            {
                float3 blurredBackground = GetBlurredScreenColor(screenUV);

                // This makes the glass visible even when it is very transparent.
                float3 tintedBackground = blurredBackground * color.rgb;

                // _Color.a controls how much glass tint is visible.
                return lerp(tintedBackground, color.rgb, color.a);
            }

            VertexToFragment Vert(Attributes input)
            {
                VertexToFragment output;

                float4 positionHCS = TransformObjectToHClip(input.PositionOS.xyz);

                output.PositionHCS = positionHCS;
                output.NormalWS = TransformObjectToWorldNormal(input.NormalOS);
                output.UV = input.UV;
                output.PositionWS = TransformObjectToWorld(input.PositionOS.xyz);

                float3 refractionAdjustedPositionOS =
                    input.PositionOS.xyz - input.NormalOS * _Thickness;

                float4 refractionAdjustedPositionHCS =
                    TransformObjectToHClip(refractionAdjustedPositionOS);

                output.PositionSS = ComputeGlassScreenPos(refractionAdjustedPositionHCS);

                return output;
            }

            float4 Frag(VertexToFragment input) : SV_Target
            {
                float3 normalWS = normalize(input.NormalWS);
                float4 baseColor = GetBaseColor(input.UV);

                Light mainLight = GetMainLight();

                float directLight = GetDirectLightFalloff(normalWS, mainLight.direction);
                float specular = GetSpecularFalloff(normalWS, input.PositionWS, mainLight.direction);

                baseColor.rgb += directLight * mainLight.color.rgb * 0.25;
                baseColor.rgb += specular;

                float2 screenUV = input.PositionSS.xy / input.PositionSS.w;

                float3 finalColor = BlendWithBackground(baseColor, screenUV);

                // Important:
                // Keep final alpha at 1 so the glass does not become invisible.
                return float4(finalColor, 1.0);
            }

            ENDHLSL
        }
    }

    FallBack Off
}