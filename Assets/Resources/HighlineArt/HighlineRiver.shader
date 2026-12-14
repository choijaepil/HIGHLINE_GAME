Shader "Highline/Canal Surface"
{
    Properties
    {
        _RiverSky ("Sky colour", Color) = (.4,.55,.66,1)
        _RiverNight ("Night", Range(0,1)) = 0
        _RiverRain ("Rain", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _RiverSky;
            float _RiverNight, _RiverRain;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(positionOS.xyz);
                output.position = position.positionCS;
                output.world = position.positionWS;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 waterPosition = input.world.xz;
                float time = _Time.y;
                float swell = sin(waterPosition.y * .99 + waterPosition.x * .28 + time * 1.9);
                float ripple = sin(waterPosition.x * 1.24 - waterPosition.y * .53 - time * 1.55);
                float fine = sin(waterPosition.y * 3.1 + waterPosition.x * .68 + time * 3.2);
                float3 normal = normalize(float3((ripple + fine * .25) * .16, 1,
                    (swell + fine * .23) * lerp(.23, .39, _RiverRain)));
                float3 viewDirection = normalize(_WorldSpaceCameraPos.xyz - input.world);
                float fresnel = pow(1 - saturate(dot(normal, viewDirection)), 3);
                float3 water = lerp(float3(.075, .22, .27), float3(.026, .066, .102), _RiverNight);
                water = lerp(water, _RiverSky.rgb, .21 + fresnel * .61);

                float shore = exp(-max(0, input.world.x - 8) * .39);
                float shimmer = smoothstep(.45, .95, ripple * swell * .5 + .5);
                water += float3(.98, .59, .24) * shore * shimmer * _RiverNight * .24;
                water += _RiverSky.rgb * smoothstep(.77, .99, swell * .37 + ripple * .37 + fine * .26) * .16;
                return half4(MixFog(water, input.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
