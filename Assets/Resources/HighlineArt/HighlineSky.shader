Shader "Highline/City Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (.11,.27,.48,1)
        _Horizon ("Horizon", Color) = (.73,.53,.38,1)
        _LowHaze ("Low haze", Color) = (.34,.38,.43,1)
        _LightColor ("Light color", Color) = (1,.72,.47,1)
        _LightDirection ("Light direction", Vector) = (-.22,.13,.96,0)
        _Orbit ("Orbit", Float) = 0
        _Night ("Night", Range(0,1)) = 0
        _Overcast ("Overcast", Range(0,1)) = 0
        _CloudOffset ("Cloud offset", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _Zenith, _Horizon, _LowHaze, _LightColor, _LightDirection;
            float _Orbit, _Night, _Overcast, _CloudOffset;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 weight = frac(p);
                weight = weight * weight * (3 - 2 * weight);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), weight.x), weight.y);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                if (_Orbit > .5)
                {
                    // Ray intersection gives the limb, oceans and cloud belts the same curvature.
                    float3 center = normalize(float3(.28,-.70,1.0))*1.65;
                    float projection = dot(ray,center);
                    float disc = 1.0 - dot(center,center) + projection*projection;
                    float2 sphereUv = float2(atan2(ray.x,ray.z),asin(ray.y));
                    float2 grid = sphereUv * 185;
                    float stars = step(.973,Hash(floor(grid))) * (1-smoothstep(.035,.22,length(frac(grid)-.5)));
                    float3 space = float3(.004,.009,.025) + stars*float3(.72,.85,1);
                    if(projection<0) return float4(space,1);
                    float glow = exp(-abs(disc)*45);
                    if(disc<0) return float4(space+float3(.06,.34,.85)*glow,1);
                    float3 normal = normalize(ray*(projection-sqrt(disc))-center);
                    float2 uv = float2(atan2(normal.x,normal.z),asin(normal.y))*3.5;
                    uv.x += _CloudOffset*.045;
                    float land = Noise(uv)*.50+Noise(uv*2.6)*.31+Noise(uv*7.1)*.19;
                    float3 ground = lerp(float3(.014,.09,.24),float3(.17,.33,.23),smoothstep(.52,.60,land));
                    float2 bands=uv*float2(1.5,3)+float2(Noise(uv*2),Noise(uv+8));
                    float cloud=smoothstep(.47,.68,Noise(bands)*.62+Noise(bands*5)*.27+Noise(bands*13)*.11);
                    float light=.18+.82*saturate(dot(normal,normalize(float3(-.7,.65,-.35))));
                    return float4(lerp(ground,float3(.82,.90,.95),cloud)*light + float3(.07,.37,.80)*glow,1);
                }
                float elevation = saturate(ray.y);
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(elevation, .46));
                sky = lerp(sky, _LowHaze.rgb, smoothstep(0, .43, -ray.y));

                float alignment = saturate(dot(ray, normalize(_LightDirection.xyz)));
                float disk = smoothstep(.99925, .99965, alignment);
                float halo = pow(alignment, 36) * .17 + pow(alignment, 280) * .18;
                sky += _LightColor.rgb * (halo + disk * lerp(1.5, .60, _Night)) * (1 - _Overcast * .96);

                float2 cloudUv = ray.xz / max(.13, ray.y + .30);
                cloudUv += float2(_CloudOffset, _CloudOffset * .28);
                float clouds = Noise(cloudUv * 2.2) * .55 + Noise(cloudUv * 5.1) * .29 +
                               Noise(cloudUv * 11.8) * .16;
                float coverage = smoothstep(lerp(.51, .33, _Overcast), .77, clouds) *
                                 smoothstep(.02, .22, ray.y);
                float3 cloudLight = lerp(_Horizon.rgb * .74, _LightColor.rgb, pow(alignment, 5) * .40);
                cloudLight *= lerp(.81, .43, _Night);
                sky = lerp(sky, cloudLight, coverage * lerp(.56, .91, _Overcast));

                float2 starGrid = float2(atan2(ray.x, ray.z), asin(ray.y)) * 135;
                float starSeed = Hash(floor(starGrid));
                float star = step(.989, starSeed) * (1 - smoothstep(.035, .16, length(frac(starGrid) - .5)));
                sky += star * float3(.61, .77, 1) * _Night * (1 - _Overcast) * smoothstep(.05, .30, elevation);
                return float4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
