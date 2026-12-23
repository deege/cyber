Shader "Cyber/Spill"
{
    Properties
    {
        _Albedo_Map ("Atlas", 2D) = "white" {}
        _Emission_Map ("Lamps", 2D) = "black" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Float) = 0
        _Wet ("Runoff", Float) = 0
        _Wear ("Corrosion", Float) = 0
        _Glass ("Apartment", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Glow, _Wet, _Glass, _Wear;
            CBUFFER_END
            sampler2D _Albedo_Map, _Emission_Map;
            float4 _Sector, _Haze;
            float _Street;
            #include "Street.hlsl"
            #include "Sewer.hlsl"
            struct Vertex { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct Pixel { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.world = TransformObjectToWorld(v.p.xyz);
                o.p = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                float3 p = i.world;
                float3 n = normalize(i.n);
                float3 v = _WorldSpaceCameraPos - p;
                float dist = length(v);
                float3 view = v / max(dist,0.01);
                float3 albedo = tex2D(_Albedo_Map, i.uv).rgb * _Tint.rgb;
                float3 emission = tex2D(_Emission_Map, i.uv).rgb;
                if (_Street > .5 && p.z > -35)
                    return half4(StreetColor(p,n,view,albedo,emission,dist),1);
                return half4(SewerColor(p,n,view,albedo,emission,dist),1);
            }
            ENDHLSL
        }
    }
}
