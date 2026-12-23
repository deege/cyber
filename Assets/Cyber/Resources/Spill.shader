Shader "Cyber/Spill"
{
    Properties
    {
        _Albedo_Map ("Atlas", 2D) = "white" {}
        _Emission_Map ("Lamps", 2D) = "black" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Float) = 0
        _Wet ("Runoff", Float) = 0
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
            float _Glow, _Wet, _Glass;
            CBUFFER_END
            sampler2D _Albedo_Map, _Emission_Map;
            float4 _Sector, _Haze;
            float _Street;
            #include "Street.hlsl"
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
                float3 key = normalize(float3(-0.54,0.71,-0.46));
                float rim = pow(1-saturate(dot(n,view)), 3);
                float lamp = 0.5+0.5*cos((p.z+p.x)*0.87266);
                float3 light = float3(.20,.24,.36) + float3(.95,.77,.64)*saturate(dot(n,key));
                light += _Sector.rgb * (1.6*lamp + 0.35) * saturate(.65+n.x*.45);
                float2 local = frac(p.xz / 3.6 + .5) - .5;
                float pool = saturate(1.0 - length(local) * 1.68);
                float occlusion = lerp(.28, 1.05, smoothstep(0, .85, p.y));
                float3 col = albedo * light * (.31 + pool * 1.4) * occlusion;
                col += rim * _Sector.rgb * .032;
                col += emission*.62 + _Glow*albedo;
                if (_Wet > 0)
                {
                    float2 uv = p.xz + float2(0,_Time.y*.52);
                    float wave = sin(uv.y*18 + sin(uv.x*16+uv.y*4) + _Time.y);
                    float fleck = Grain(floor(uv*float2(62,47)));
                    float scum = smoothstep(.76,1, wave*.36+fleck*.68);
                    float band = cos(p.z*1.745+wave*.36+fleck*.31)*.5+.5;
                    float grazing = saturate(1-abs(view.y));
                    float sheen = grazing * sqrt(grazing);
                    col += _Sector.rgb * (.075 + band*band*.48 + .09*wave) * sheen;
                    col += float3(.21,.32,.22)*scum;
                }
                col *= lerp(.54,1.05,saturate(1.3-abs(view.y)));
                float fog = saturate((dist-3)*_Haze.w);
                col = lerp(col, _Haze.rgb, fog*fog*(3-2*fog));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
