// Arrears Row occupies x = 0..30, z = -2.5..37.5. Leave a dark border around the map.
sampler2D _StreetLightMap;
float2 StreetUV(float2 xz) { return (xz + 5.0) * float2(.025, .02); }

float Grain(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031, .1030, .0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float3 WetStreet(float3 p, float3 view)
{
    // Intersect the reflected view with two lamp heights. Break the streaks up along the paving.
    float2 slope = -view.xz / max(.14, view.y);
    float ripple = Grain(floor(p.xz * float2(10, 121))) - .5;
    float sheen = smoothstep(.08,.78,Grain(floor(p.xz*float2(14,117))));
    float2 wobble = ripple * float2(.34,.43);
    float3 low = tex2D(_StreetLightMap,StreetUV(p.xz + slope*(2.4+ripple) + wobble)).rgb;
    float3 high = tex2D(_StreetLightMap,StreetUV(p.xz + slope*(4.9+ripple*2) - wobble)).rgb;
    float grazing = 1.0 - saturate(view.y);
    return (low*.85 + high*.52) * grazing*grazing * (.145+.36*sheen+ripple*.12);
}

float3 StreetColor(float3 p, float3 n, float3 view, float3 base, float3 emit, float d)
{
    float4 field = tex2D(_StreetLightMap,StreetUV(p.xz+n.xz*.58));
    float3 light = field.rgb * (1-smoothstep(2.5,9,p.y));
    float facing = saturate(dot(n,view));
    float rim = (1-facing)*(1-facing);
    float3 sky = lerp(float3(.055,.046,.12),float3(.33,.32,.57),saturate(n.y));
    sky += float3(.16,.013,.035)*saturate(-n.y);
    float occlusion = lerp(.37,1,smoothstep(0,1.45,p.y));
    float3 col = base * (sky*.72 + light * 1.44 + float3(.13,.075,.09)*facing) * occlusion;
    col += rim*(light*.06 + float3(.012,.009,.034));
    // A weak ballast briefly sags at a different time on each shopfront.
    float phase = _Time.y * .17 + Grain(floor(p.xz * .2));
    float dip = max(0, 1 - 24*abs(frac(phase) - .5));
    col += (emit * 1.88 + base*_Glow) * (1 - .24*dip);
    if (_Glass > .5)
    {
        float2 cell = float2(floor((p.x+p.z)*.8),floor(p.y/3));
        float tenant = Grain(cell);
        float shade = .44 + .56*smoothstep(.06,.19,frac(p.y*5));
        float3 window = tenant > .69 ? float3(.78,.29,.071) : float3(.025,.27,.53);
        col = window*shade*(tenant>.38?.84:.038) + rim*.12;
    }
    if (_Wet > 0)
    {
        col += WetStreet(p,view) + field.rgb*.029;
        col *= (1.0-.86*field.a);
    }
    float mist = saturate((d-2.4)*_Haze.a);
    float3 haze = _Haze.rgb + light*.08 + float3(.045,.01,.065)*saturate(p.y*.2);
    return lerp(col,haze,mist*mist*(3-2*mist));
}
