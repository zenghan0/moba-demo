// 草叶：颜色存在网格顶点里，越靠近叶尖随风摆得越厉害
Shader "Lane/Grass"
{
    Properties
    {
        _Wind ("风力", Float) = 0.16
        _Inside ("玩家在里面", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Wind; float _Inside;
            CBUFFER_END

            struct Input { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Pixel { float4 clip : SV_POSITION; half4 color : COLOR; float3 world : TEXCOORD0; float tip : TEXCOORD1; float fog : TEXCOORD2; };

            Pixel Vertex(Input input)
            {
                Pixel output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.tip = input.uv.y;

                float sway = sin(_Time.y * 1.7 + output.world.x * 0.9 + output.world.z * 0.7);
                output.world.xz += float2(sway, sway * 0.5) * _Wind * input.uv.y * input.uv.y;

                output.clip = TransformWorldToHClip(output.world);
                output.color = input.color;
                output.fog = ComputeFogFactor(output.clip.z);
                return output;
            }

            half4 Fragment(Pixel input) : SV_Target
            {
                // 玩家躲进来时，草变稀一些，能看见自己
                float2 cell = floor(input.clip.xy);
                if (_Inside > 0.5 && fmod(cell.x + cell.y, 2) < 1) discard;

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world), input.world, half4(1, 1, 1, 1));
                half3 light = SampleSH(half3(0, 1, 0)) + sun.color * lerp(0.15, 0.75, sun.shadowAttenuation);
                half3 color = input.color.rgb * light * lerp(0.6, 1.45, input.tip);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
