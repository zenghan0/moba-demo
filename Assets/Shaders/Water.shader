// 河水：两层会流动的波纹，靠岸的地方有白沫，边缘慢慢变透明
Shader "Lane/Water"
{
    Properties
    {
        _Shallow ("浅水颜色", Color) = (0.36, 0.72, 0.74, 0.55)
        _Deep ("深水颜色", Color) = (0.09, 0.36, 0.5, 0.86)
        _Speed ("流速", Float) = 0.5
        _Wave ("波纹晃动，0 就是冻住", Float) = 1
        _Ripple ("波纹颜色", Color) = (0.13, 0.13, 0.13, 1)
        _Foam ("岸边白沫", Color) = (0.94, 0.98, 0.98, 0.75)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Shallow; half4 _Deep; half4 _Ripple; half4 _Foam; float _Speed; float _Wave;
            CBUFFER_END

            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Pixel { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float fog : TEXCOORD2; };

            Pixel Vertex(Input input)
            {
                Pixel output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.clip = TransformWorldToHClip(output.world);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.clip.z);
                return output;
            }

            float2 Random2(float2 p)
            {
                return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5);
            }

            // 到最近一颗随机点的距离，画出来像水面的光斑
            float Cells(float2 p)
            {
                float2 cell = floor(p), inside = frac(p);
                float near1 = 8, near2 = 8;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 seed = Random2(cell + float2(x, y));
                    float2 away = float2(x, y) + 0.5 + 0.4 * sin(_Time.y * 0.8 * _Wave + 6.28 * seed) - inside;
                    float d = length(away);
                    if (d < near1) { near2 = near1; near1 = d; } else near2 = min(near2, d);
                }
                return near2 - near1;
            }

            half4 Fragment(Pixel input) : SV_Target
            {
                float2 flow = input.world.xz + float2(_Time.y * _Speed, 0);
                float side = abs(input.uv.y - 0.5) * 2;              // 河中间是 0，岸边是 1
                half4 color = lerp(_Deep, _Shallow, smoothstep(0.35, 0.95, side));

                // 两层大小不同的波纹，再用一片片明暗打散，看起来就不像格子
                float patches = 0.5 + 0.5 * sin(flow.x * 0.7 + sin(flow.y * 1.3) * 1.5 + _Time.y * 0.3 * _Wave);
                float ripple = (1 - smoothstep(0.0, 0.16, Cells(flow * float2(0.7, 1.3)))) * patches;
                ripple += (1 - smoothstep(0.0, 0.12, Cells(flow * float2(1.3, 2.3) + 7))) * (1 - patches) * 0.6;
                color.rgb += ripple * _Ripple.rgb;

                float wobble = sin(flow.x * 2.1) * 0.03 + sin(flow.x * 5.3 + _Time.y * _Wave) * 0.02;
                float foam = smoothstep(0.80, 0.87, side + wobble) * (1 - smoothstep(0.92, 0.99, side + wobble));
                color = lerp(color, half4(_Foam.rgb, 0.85), foam * _Foam.a);
                color.a *= 1 - smoothstep(0.94, 1.0, side);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                color.rgb *= lerp(0.6, 1.05, sun.shadowAttenuation);
                color.rgb = MixFog(color.rgb, input.fog);
                return color;
            }
            ENDHLSL
        }
    }
}
