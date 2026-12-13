Shader "HoverHere/URPRotorBlur"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [Header(Reflections and Shading)]
        _SpecColor("Specular Color", Color) = (1, 1, 1, 1)
        _SpecIntensity("Specular Intensity", Range(0, 5000)) = 2500.0
        _SpecSharpness("Specular Sharpness", Range(1, 50000)) = 25000.0
        _SpecThreshold("Specular Cutoff Threshold", Range(0, 100)) = 50.0
        _Smoothness("Reflection Smoothness", Range(0.05, 2.0)) = 1.0
        _DiffuseStrength("Diffuse Strength", Range(0, 10)) = 5
        _AmbientStrength("Ambient Strength", Range(0, 1)) = 0.4
        _EnvReflectionIntensity("Environment Reflection", Range(0, 0.1)) = 0.00
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SpecColor;
                half _SpecIntensity;
                half _SpecSharpness;
                half _SpecThreshold;
                half _Smoothness;
                half _DiffuseStrength;
                half _AmbientStrength;
                half _EnvReflectionIntensity;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 texSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 baseAlbedo = texSample.rgb * _BaseColor.rgb;
                float3 N = normalize(input.normalWS);
                if (!IS_FRONT_VFACE(face, true, false))
                    N = -N;
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                half shadow = mainLight.shadowAttenuation;
                // Diffuse lighting
                half NdotL = saturate(dot(N, L));
                half3 diffuse = baseAlbedo * mainLight.color * (NdotL * shadow * _DiffuseStrength);
                // Ambient lighting
                half3 ambient = baseAlbedo * SampleSH(N) * _AmbientStrength;
                // Direct specular
                float3 H = normalize(L + V);
                half NdotH = saturate(dot(N, H));
                float exponent = max(_SpecSharpness, 1.0);
                half specPower = pow(max(NdotH, 1e-4), exponent);
                half3 directSpec = _SpecColor.rgb * mainLight.color * specPower * _SpecIntensity * shadow;
                half directSpecIntensity = max(directSpec.r, max(directSpec.g, directSpec.b));
                if (directSpecIntensity < _SpecThreshold)
                    directSpec = 0;
                // Environment reflections
                float3 R = reflect(-V, N);
                half perceptualRoughness = 1.0h - saturate(_Smoothness);
                half3 environment = GlossyEnvironmentReflection(R, input.positionWS, perceptualRoughness, 1.0h);
                half3 environmentSpec = environment * _SpecColor.rgb * _EnvReflectionIntensity * shadow;
                half environmentSpecIntensity = max(environmentSpec.r, max(environmentSpec.g, environmentSpec.b));
                if (environmentSpecIntensity < _SpecThreshold)
                    environmentSpec = 0;
                // Final color
                half3 color = diffuse + ambient + directSpec + environmentSpec;
                half alpha = saturate(texSample.a * _BaseColor.a);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
