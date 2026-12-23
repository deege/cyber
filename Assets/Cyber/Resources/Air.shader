Shader "Cyber/Air"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _Effect ("Air effect", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Effect;
            CBUFFER_END
            struct Vert { float3 p:POSITION; float2 uv:TEXCOORD0; };
            struct Pixel { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float offset:TEXCOORD1; float fade:TEXCOORD2; };
            Pixel vert(Vert v)
            {
                Pixel o;
                o.uv = v.uv;
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                o.offset = origin.z + origin.x;
                o.fade = smoothstep(.16,1.35,distance(origin,_WorldSpaceCameraPos));
                o.p = TransformObjectToHClip(v.p);
                if (_Effect == 1 || _Effect == 2)
                {
                    float3 side = normalize(float3(UNITY_MATRIX_V[0].x,0,UNITY_MATRIX_V[0].z));
                    float3 p = origin + side*v.p.x*length(TransformObjectToWorldDir(float3(1,0,0),false));
                    p.y += v.p.y*length(TransformObjectToWorldDir(float3(0,1,0),false));
                    o.p = TransformWorldToHClip(p);
                }
                return o;
            }
            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 q=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),
                            lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
            }
            half4 frag(Pixel i):SV_Target
            {
                float2 q=i.uv*2-1;
                float a = saturate(1-dot(q,q));
                if (_Effect == 2)
                {
                    float t = i.uv.y + _Time.y*1.18;
                    float run = noise(float2(floor(i.uv.x*9),t*6+i.offset));
                    a = smoothstep(.36,.77,run) * (1 - q.x*q.x);
                }
                else if (_Effect == 1)
                {
                    float t=_Time.y*.64+i.offset;
                    float2 uv=i.uv*float2(3,4)-float2(0,t);
                    float w=noise(uv)*.65+noise(uv*2.1+float2(.34*t,0))*.35;
                    float u=(q.x + i.uv.y*.43*sin(q.y*3-t)) / (.17+i.uv.y*.8);
                    a = saturate(1-u*u) * (1-smoothstep(.05,1,i.uv.y)) * saturate(w*1.82-.26);
                    a *= smoothstep(0,.1,i.uv.y)*i.fade;
                }
                else if (_Effect == 3) a = a*a*a*i.fade;
                else a*=a;
                return half4(_Color.rgb,_Color.a*a);
            }
            ENDHLSL
        }
    }
}
