Shader "Echo/Sign ink"
{
    Properties { _MainTex ("Glyphs", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZTest LEqual
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            Varying vert(float3 pos:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                Varying o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=uv;
                o.color=color;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                i.color.a *= SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
                return i.color;
            }
            ENDHLSL
        }
    }
}
