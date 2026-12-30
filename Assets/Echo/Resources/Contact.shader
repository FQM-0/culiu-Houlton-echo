Shader "Echo/Contact"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varying vert(float3 pos:POSITION,float2 uv:TEXCOORD0)
            {
                Varying o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=abs(uv);
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                float2 d=abs(i.uv*2-1);
                float distanceToCenter=pow(dot(d*d,d*d),.25);
                return half4(.006,.012,.009,.71*(1-smoothstep(.12,1,distanceToCenter)));
            }
            ENDHLSL
        }
    }
}
