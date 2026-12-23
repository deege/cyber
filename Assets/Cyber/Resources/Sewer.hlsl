// Continuous world coordinates keep the runoff and mineral deposits aligned across bays.
sampler2D _Residue;
float Dirt(float2 uv) { return tex2D(_Residue,uv/128).r; }

float3 Effluent(float3 p, float3 view)
{
    float2 drift = p.xz + float2(0,_Time.y*.46);
    float wave = Dirt(drift*float2(3,13)) + Dirt((p.xz-drift*.32)*float2(5,24))*.52;
    float2 wobble = float2(wave, Dirt(drift*5.8))-.7;
    float2 uv = p.xz-view.xz/max(.18,view.y)*2.8 + wobble*.73;
    float2 band = abs(frac(uv/3.6+.5)-.5);
    float highlight = (1-smoothstep(.025,.2,band.x)) * (.33+band.y);
    float grazing = saturate(1-view.y);
    float scum = smoothstep(1.16,1.44,wave+.12*Dirt(drift*27));
    float3 spill = tex2D(_StreetLightMap,StreetUV(uv)).rgb;
    float3 color = float3(.004,.017,.02) + _Sector.rgb*(.014+.027*wave);
    color += (.22*_Sector.rgb*highlight + .32*spill + float3(.14,.089,.04)*smoothstep(.94,1.24,wave))*grazing;
    return color + float3(.15,.21,.12)*scum;
}

float3 Weather(float3 p, float3 n, float3 base)
{
    float2 surface = abs(n.y)>.66 ? p.xz : float2(p.x+p.z,p.y);
    float streak = Dirt(surface*float2(8,1.4));
    float grain = Dirt(surface*48);
    float wet = saturate(.57-p.y*.18);
    float rust = smoothstep(.575,.94,Dirt(surface*1.7)*.48+streak*.33+grain*.19+wet*.19);
    float3 corrosion = float3(.22,.052,.01)*(.5+grain);
    return lerp(base,corrosion,rust*.85)*(.48+.42*grain+.28*streak)*(1-.62*wet);
}

float3 SewerColor(float3 p,float3 n,float3 view,float3 base,float3 emit,float dist)
{
    float3 fog = _Haze.rgb;
    float haze = smoothstep(2,21,dist);
    float3 spill = tex2D(_StreetLightMap,StreetUV(p.xz+n.xz*.38)).rgb;
    float2 offset = frac(p.xz/3.6+.5)-.5;
    float pool = saturate(1.1-dot(offset,offset)*3.6);
    float face = saturate(dot(n,view));
    float rim = (1-face)*(1-face);
    float key = saturate(dot(n,normalize(float3(-.42,.68,-.57))));
    float bounce = saturate(.8-p.y*.16);
    float shimmer = .5+.5*sin(p.y*6+sin((p.x+p.z)*4+_Time.y*1.47)*2+_Time.y);
    float amber = .5+.5*cos((p.z+p.x)*.87266);
    float3 overhead = lerp(_Sector.rgb,float3(1,.49,.18),amber*.86);
    float3 light = float3(.038,.056,.092)+float3(.52,.57,.64)*key;
    light += overhead*(.13+.59*pool)*(.22+key);
    light += spill*(.48+key)*(1-smoothstep(2.6,6,p.y));
    light += _Sector.rgb*bounce*(.115+.24*shimmer)*saturate(.68-n.y*.5);
    float occlusion = lerp(.37,1,smoothstep(-.4,1,p.y));
    if (_Wear>.5 && _Glow<.1) base = Weather(p,n,base);
    float3 col = base*light*occlusion;
    if (_Wear<.5) col += base*(.18+.19*face);
    col *= 1-.52*smoothstep(2.85,6.2,p.y);
    col += rim*(_Sector.rgb*.1+.04) + emit*.8 + base*_Glow;
    col += _Sector.rgb * (.016 + .035*bounce)*smoothstep(2,9,dist);
    if (_Wet>.5) col = Effluent(p,view);
    return lerp(col,fog,haze);
}
