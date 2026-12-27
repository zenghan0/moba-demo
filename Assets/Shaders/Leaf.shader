// 树和长青苔的石头：在原来的颜色上加笔触、明暗和一点点色差，看起来像画出来的
Shader "Lane/Leaf"
{
    Properties
    {
        [MainTexture] _BaseMap ("颜色图", 2D) = "white" {}
        [MainColor] _BaseColor ("颜色", Color) = (1, 1, 1, 1)
        _Dabs ("笔触", 2D) = "gray" {}
        _Moss ("青苔", Range(0, 1)) = 0
        [HideInInspector] _Cutoff ("", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Dabs); SAMPLER(sampler_Dabs);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; float _Moss; float _Cutoff;
            CBUFFER_END

            struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Pixel { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float fog : TEXCOORD3; };

            Pixel Vertex(Input input)
            {
                Pixel output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.clip = TransformWorldToHClip(output.world);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.clip.z);
                return output;
            }

            // 从三个方向贴同一张笔触图，按朝向混合，斜面上也不会拉长
            half Paint(float3 world, half3 normal)
            {
                half3 weight = pow(abs(normal), 4);
                weight /= weight.x + weight.y + weight.z;
                float3 p = world * 0.42;
                return SAMPLE_TEXTURE2D(_Dabs, sampler_Dabs, p.zy).r * weight.x
                    + SAMPLE_TEXTURE2D(_Dabs, sampler_Dabs, p.xz).r * weight.y
                    + SAMPLE_TEXTURE2D(_Dabs, sampler_Dabs, p.xy).r * weight.z;
            }

            half4 Fragment(Pixel input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                half paint = Paint(input.world, normal);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                // 绿的部分是叶子：隔几米换一种绿，树顶偏黄，底下偏蓝绿
                half leaf = smoothstep(0.0, 0.06, color.g - color.r) * (1 - _Moss);
                half where1 = SAMPLE_TEXTURE2D(_Dabs, sampler_Dabs, input.world.xz * 0.021).r;
                half where2 = sin(input.world.x * 0.9 + sin(input.world.z * 0.7) * 2) * 0.5 + 0.5;
                half3 kind = lerp(half3(0.13, 0.42, 0.20), half3(0.62, 0.72, 0.12), saturate(where2 * 0.7 + (where1 - 0.4) * 1.5));
                half high = saturate(input.world.y / 4.5) * 0.5 + saturate(normal.y) * 0.5;
                // 只留原图的明暗，绿色换成自己调的
                half3 painted = kind * lerp(half3(0.55, 0.66, 0.85), half3(1.45, 1.30, 0.95), high) * (0.35 + color.g * 1.5);
                color = lerp(color, painted, leaf);

                // 青苔长在朝上的面，边缘跟着笔触走
                half moss = smoothstep(0.55, 0.75, normal.y + (paint - 0.5) * 0.9) * _Moss;
                color = lerp(color, half3(0.17, 0.29, 0.06), moss);
                color *= lerp(1, 0.45 + paint * 1.1, max(leaf, 0.7));

                half3 bent = normalize(normal + half3(paint - 0.5, 0, 0.5 - paint) * 0.8);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world), input.world, half4(1, 1, 1, 1));
                half facing = saturate(dot(bent, sun.direction) * 0.75 + 0.25 * leaf);
                half3 light = SampleSH(bent) + sun.color * facing * sun.shadowAttenuation;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                light *= SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(input.clip));
                #endif
                return half4(MixFog(color * light, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
