Shader "Highline/Course Mist"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Output vert(appdata_base v){Output o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 uv){float2 p=floor(uv),f=frac(uv);f=f*f*(3-2*f);return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);}
            float4 frag(Output i):SV_Target
            {
                float2 uv=i.uv;
                float2 p=uv*float2(3,4)-_Time.y*float2(.14,.45);
                float n=.65*noise(p)+.35*noise(p*2.7);
                float2 drift=(uv-.5)*2;
                drift.y+=.24*(noise(float2(uv.x*3,_Time.y*.13))-.5);
                float edge=saturate(1-dot(drift,drift));
                return float4(.76,.85,.87,smoothstep(.18,.78,n)*edge*edge*.43);
            }
            ENDHLSL
        }
    }
}
