Shader "Cyber/Sign"
{
    Properties { _MainTex ("Type", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Street;
            struct data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            data vert(appdata_full v)
            {
                data o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                o.color.a *= saturate((26-o.pos.w)/8);
                return o;
            }
            half4 frag(data i):SV_Target
            {
                float scan = .5 + .5*cos(i.pos.y*.81 - _Time.y*2);
                return half4(i.color.rgb * (1 + (1.65-.35*scan)*_Street), i.color.a*tex2D(_MainTex,i.uv).a);
            }
            ENDCG
        }
    }
}
