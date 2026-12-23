Shader "Cyber/Trace"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            data vert(appdata_full v)
            {
                data o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            half4 frag(data i):SV_Target
            {
                half d = abs(i.uv.y * 2 - 1);
                half core = saturate(1 - 6*d);
                return half4(i.color.rgb * 2 + core, i.color.a * (1-d) * (1-d));
            }
            ENDCG
        }
    }
}
