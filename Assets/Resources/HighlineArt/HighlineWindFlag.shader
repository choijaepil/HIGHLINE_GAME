Shader "Highline/Wind Flag"
{
    Properties
    {
        _Wind ("Wind force", Range(0,1)) = .15
        _Clock ("Time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Wind, _Clock;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half shade : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                float3 hook = TransformObjectToWorld(float3(0, 0, 0));
                float phase = uv.x * 8.1 - _Clock * (4.5 + _Wind * 6.5) + hook.z * .19;
                float3 fabric = positionOS.xyz;
                fabric.x *= lerp(.66, 1.0, _Wind);
                fabric.y += uv.x * (sin(phase) * lerp(.055, .13, _Wind) - lerp(.35, .035, _Wind));
                fabric.z += uv.x * cos(phase) * lerp(.045, .22, _Wind);
                Varyings output;
                output.position = TransformObjectToHClip(fabric);
                output.uv = uv;
                output.shade = .84 + sin(phase) * uv.x * .16;
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float stripe = step(.70, input.uv.x) * (1 - step(.85, input.uv.x));
                float hem = step(input.uv.y, .055) + step(.945, input.uv.y);
                half3 fabric = lerp(half3(.91, .27, .05), half3(1.0,.84,.57), stripe);
                fabric *= input.shade * lerp(1.0, .54, saturate(hem));
                return half4(MixFog(fabric, input.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
