using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Vector3;
using static Cyber.Phrase;

namespace Cyber
{
    /// <summary>Project resolved impacts into the current camera viewport. No timing gates or game RNG.</summary>
    internal sealed class BattleFx
    {
        readonly Camera camera;
        readonly Kit kit;
        readonly Canvas canvas;
        internal bool OverlayVisible { get => canvas.enabled; set => canvas.enabled=value; }
        readonly Material glow=new(Resources.Load<Shader>("Trace"));
        readonly Mesh streaks=new() { name="Impact trails" };
        readonly List<Vector3> vertices=new();
        readonly List<Color32> colors=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();
        readonly List<Text> labels=new();
        readonly Dictionary<string,Transform> models=new();
        readonly List<(Vector3 point,string source,Phrase label,Color tone,bool incoming,bool hit)> bursts=new();
        float start, incomingDelay;
        string support;
        internal static float ContactTime(string source) => source=="bar" || source=="strike" ? .15f :
            source=="gun" || source=="rifle" ? .09f : .04f;

        internal void Support(string effect)
        {
            support=effect;
            if (effect!=null) incomingDelay=.4f;
            start=Time.unscaledTime;
        }
        Transform weapon;
        readonly Image marker;
        internal MutantMotion Selected;
        internal bool HoldAim;

        internal BattleFx(Camera camera,Kit kit)
        {
            this.camera=camera;
            this.kit=kit;
            streaks.MarkDynamic();
            var trails=new GameObject("Streaks",typeof(MeshFilter),typeof(MeshRenderer));
            trails.GetComponent<MeshFilter>().sharedMesh=streaks;
            var renderer=trails.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=glow;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            canvas=new GameObject("Impacts",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=2;
            marker=new GameObject("Target marker",typeof(RectTransform)).AddComponent<Image>();
            marker.transform.SetParent(canvas.transform,false);
            marker.sprite=Resources.Load<Sprite>("LocalArt/Portal/ArrowDown");
            marker.color=Kit.ColorOf(Portal.Mint);
            marker.raycastTarget=false;
            marker.enabled=false;
            marker.gameObject.AddComponent<Outline>().effectDistance=new(1.5f,-1.5f);
        }

        internal void Release()
        {
            Object.Destroy(glow);
            Object.Destroy(streaks);
            if (canvas) Object.Destroy(canvas.gameObject);
        }

        internal void Clear()
        {
            support=null;
            incomingDelay=.15f;
            bursts.Clear();
            HoldAim=false;
            streaks.Clear();
            foreach (var label in labels) label.enabled=false;
            if (weapon) weapon.gameObject.SetActive(false);
            weapon=null;
        }

        internal void Add(Vector3 point,string source,int damage,bool critical,string victim)
        {
            bool incoming=victim!=null;
            if (!incoming) incomingDelay=.38f;
            Phrase label=incoming ? damage==0 ? F("{0}  DODGE",victim) : F("{0}  -{1} HP",victim,damage) :
                damage==0 ? "MISS" : F(critical?"CRIT  -{0}":"-{0}",damage);
            string color=damage==0?Portal.White:incoming?Portal.Red:critical?Portal.Gold:
                source=="spark" || source=="spark3"?"#FF8030":source=="nano"?"#C88AFF":source=="override"||source=="bar"?Portal.Mint:Portal.Gold;
            bursts.Add((point,source,label,Kit.ColorOf(color),incoming,damage>0));
            start=Time.unscaledTime;
            if (!Preferences.ReducedMotion && !incoming && (source=="bar" || source=="gun" || source=="rifle")) Equip(source);
        }

        void Equip(string source)
        {
            if (!models.TryGetValue(source,out weapon))
            {
                weapon=new GameObject(source).transform;
                bool rifle=source=="rifle";
                string id=source=="bar"?"Shock_Stick":rifle?"Rifle":"Pistol";
                Vector3 size=source=="bar"?new(.061f,.88f,.061f):rifle?new(.09f,.19f,.64f):new(.085f,.155f,.32f);
                kit.Prop(weapon,"Wep_"+id,zero,size);
                weapon.SetParent(camera.transform,false);
                models.Add(source,weapon);
            }
            weapon.gameObject.SetActive(true);
        }

        /// <summary>Follow the animated actor and clip to the world camera, including during free look.</summary>
        void TrackMarker()
        {
            if (!Selected || !Selected.gameObject.activeInHierarchy)
            {
                marker.enabled=false;
                return;
            }
            Vector3 point=camera.WorldToScreenPoint(Selected.MarkerPoint);
            float size=Screen.height*.043f;
            var view=camera.pixelRect;
            marker.enabled=point.z>0 && view.Contains(point-left*size*.5f+up*size)
                && view.Contains(point+left*size*.5f);
            if (!marker.enabled) return;
            marker.rectTransform.sizeDelta=Vector2.one*size;
            marker.rectTransform.position=new Vector3(point.x,point.y+size*.5f,0);
        }

        internal void Tick()
        {
            TrackMarker();
            if (bursts.Count==0 && support==null) return;
            float age=Time.unscaledTime-start;
            if (age>.64f) HoldAim=false;
            if (age>1.36f) { Clear(); return; }
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            uv.Clear();
            if (weapon) Swing(age);
            if (support!=null && age<.62f) Shield(Preferences.ReducedMotion?.35f:age/.62f);
            int row=0;
            foreach (var burst in bursts)
            {
                var (point,source,label,tone,incoming,hit)=burst;
                float t=age-(incoming?incomingDelay:0);
                if (t<0) continue;
                if (!incoming)
                {
                    if (!Preferences.ReducedMotion && t<.52f) Trace(point,source,tone,t,hit);
                    t-=ContactTime(source);
                    if (t<0) continue;
                }
                if (!Preferences.ReducedMotion && t<.31f && incoming && hit) Incoming(point,tone,t);
                Number(point,label,tone,row++,incoming,t);
            }
            streaks.Clear();
            if (vertices.Count==0) return;
            streaks.SetVertices(vertices);
            streaks.SetUVs(0,uv);
            streaks.SetColors(colors);
            streaks.SetTriangles(triangles,0);
        }

        void Swing(float age)
        {
            float t=Mathf.Clamp01(age/.42f);
            float arc=Mathf.Sin(Mathf.PI*t);
            if (weapon.name=="bar")
            {
                weapon.localPosition=new(.41f-.56f*t,-.7f+.58f*arc,.59f+.23f*arc);
                weapon.localRotation=Quaternion.Euler(36,0,115*t-16);
            }
            else
            {
                bool rifle=weapon.name=="rifle";
                float lift=Mathf.SmoothStep(0,1,Mathf.Min(age/.09f,(.42f-age)/.18f));
                float kick=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.09f,.28f,age));
                weapon.localPosition=new(.16f,-.58f+.42f*lift,(rifle?.61f:.48f)-.1f*kick);
                weapon.localRotation=Quaternion.Euler(-7-(rifle?17:11)*kick,-8,-6);
            }
            weapon.gameObject.SetActive(t<1);
        }

        void Trace(Vector3 point,string source,Color color,float age,bool hit)
        {
            var eye=camera.transform;
            var end=point+(eye.position-point).normalized*.44f+(hit?zero:eye.right*.91f);
            float t=age-ContactTime(source);
            if (source=="bar" || source=="strike") Slash(end,color,age);
            if (t<0) return;
            if (source=="gun" || source=="rifle") Shot(end,source=="rifle",t);
            else if (source=="spark" || source=="spark3") Burn(end,source=="spark3",t);
            else if (source=="nano" || source=="override" || source=="vent") Arc(end,source,color,t);
            if (hit) Sparks(end,color,t,source=="rifle"?24:14);
        }

        void Slash(Vector3 end,Color color,float age)
        {
            var eye=camera.transform;
            Vector3 Stroke(float u) => end+eye.right*(1.18f-2.36f*u)+eye.up*(.34f-1.64f*u*u);
            float tip=Mathf.Clamp01((age-.06f)/.2f);
            for (int i=0;i<12;i++)
            {
                float u=tip-i*.065f;
                if (u<=0 || age>=.36f) break;
                Line(Stroke(u),Stroke(u-.065f),color,(.36f-age)*(12-i)*.062f);
            }
        }

        void Shot(Vector3 end,bool rifle,float t)
        {
            if (t>=.105f) return;
            float flash=1-t/.105f;
            var muzzle=weapon.TransformPoint(0,.047f,rifle?.32f:.16f);
            var gold=Kit.ColorOf(Portal.Gold);
            Line(muzzle,end,gold,.046f*flash);
            for (int i=0;i<8;i++)
            {
                var ray=Quaternion.AngleAxis(45*i,weapon.forward)*weapon.up;
                var spike=ray*(i%2==0?.12f:.06f)+weapon.forward*.14f;
                Line(muzzle,muzzle+spike*flash*(rifle?1.5f:1),gold,.07f*flash);
            }
        }

        void Sparks(Vector3 center,Color color,float t,int count)
        {
            var eye=camera.transform;
            for (int i=0;i<count;i++)
            {
                float fade=1-t/(.21f+i%6*.05f);
                if (fade<=0) continue;
                var dir=Quaternion.AngleAxis(i*137,eye.forward)*eye.up;
                var speed=dir*(1.45f+i%5*.75f)-eye.forward*.7f+up*.66f;
                var p=center+t*speed+down*4.9f*t*t;
                Line(p,p-(speed+down*9.8f*t)*(.032f*fade),color,.062f*fade);
            }
        }

        void Arc(Vector3 end,string source,Color color,float t)
        {
            if (t>.34f) return;
            var eye=camera.transform;
            var begin=source=="vent"?end+up*1.45f:eye.TransformPoint(.16f,-.12f,.62f);
            var previous=begin;
            for (int i=1;i<=16;i++)
            {
                var p=Lerp(begin,end,i/16f);
                if (i<16) p+=eye.right*(.085f*Mathf.Sin(i*7+t*38))+up*(.064f*Mathf.Cos(i*3+t*27));
                Line(previous,p,color,(1-t/.34f)*.15f);
                previous=p;
            }
        }

        void Burn(Vector3 end,bool reduced,float t)
        {
            float power=reduced?.8f:1;
            for (int i=0;i<3;i++)
            {
                float pulse=Mathf.Clamp01((t-.055f*i)/.36f);
                if (pulse<=0 || pulse>=1) continue;
                var center=end+up*(.92f*pulse-.54f);
                Ring(center,power*(.24f+.8f*pulse),20,Kit.ColorOf(i==1?"#FF5416":Portal.Gold),.16f*(1-pulse),true);
            }
        }

        void Shield(float t)
        {
            var eye=camera.transform;
            var center=eye.TransformPoint(0,-.09f,.65f);
            bool medic=support=="medic";
            var tint=Kit.ColorOf(medic?Portal.Mint:Portal.Blue);
            float size=.11f+.26f*t;
            Ring(center,size,medic?28:6,tint,.04f*(1-t),false);
            if (!medic) Ring(center,size*.78f,6,tint,.024f*(1-t),false);
            else
            {
                Line(center-eye.up*.065f,center+eye.up*.065f,tint,.043f*(1-t));
                Line(center-eye.right*.065f,center+eye.right*.065f,tint,.043f*(1-t));
            }
        }

        void Ring(Vector3 center,float radius,int sides,Color tint,float width,bool horizontal)
        {
            var eye=camera.transform;
            var axis=horizontal?eye.forward*.8f+up*.23f:eye.up;
            var last=center+eye.right*radius;
            for (int i=1;i<=sides;i++)
            {
                float angle=i*Mathf.PI*2/sides;
                var p=center+radius*(eye.right*Mathf.Cos(angle)+axis*Mathf.Sin(angle));
                Line(last,p,tint,width);
                last=p;
            }
        }

        void Incoming(Vector3 point,Color tone,float t)
        {
            var eye=camera.transform;
            var side=eye.InverseTransformPoint(point).x<0?-1:1;
            for (int i=0;i<3;i++)
            {
                float x=side*(.14f+i*.023f);
                Line(eye.TransformPoint(x,.07f,.4f),eye.TransformPoint(x-side*.1f,-.1f,.4f),tone,.025f*(1-t/.31f));
            }
        }

        /// <summary>Batch the camera-facing trail segments and sparks into one reusable mesh.</summary>
        void Line(Vector3 a,Vector3 b,Color color,float width)
        {
            int i=vertices.Count;
            var offset=Cross(b-a,camera.transform.position-a).normalized*(width*.5f);
            vertices.Add(a-offset);
            vertices.Add(a+offset);
            vertices.Add(b+offset*.7f);
            vertices.Add(b-offset*.7f);
            uv.Add(Vector2.zero);
            uv.Add(Vector2.up);
            uv.Add(Vector2.one);
            uv.Add(Vector2.right);
            for (int v=0;v<4;v++) colors.Add(color);
            triangles.Add(i);
            triangles.Add(i+1);
            triangles.Add(i+2);
            triangles.Add(i+2);
            triangles.Add(i+3);
            triangles.Add(i);
        }

        void Number(Vector3 point,Phrase label,Color tone,int index,bool incoming,float t)
        {
            if (index==labels.Count)
            {
                var text=new GameObject("Hit",typeof(RectTransform)).AddComponent<Text>();
                text.transform.SetParent(canvas.transform,false);
                text.font=Kit.Face;
                text.fontStyle=FontStyle.Bold;
                text.alignment=TextAnchor.MiddleCenter;
                text.raycastTarget=false;
                text.gameObject.AddComponent<Outline>().effectDistance=new(2,-2);
                labels.Add(text);
            }
            var number=labels[index];
            var pos=camera.WorldToViewportPoint(point);
            if (pos.z<=0) pos.x=.5f;
            float x=Mathf.Clamp(pos.x,.25f,.75f);
            float y=(incoming?.37f:.68f)+(Preferences.ReducedMotion?0:t*.12f)-index*.067f;
            number.enabled=true;
            number.rectTransform.position=camera.ViewportToScreenPoint(new(x,y,1));
            number.rectTransform.sizeDelta=new(Screen.height*.46f,Screen.height*.115f);
            number.fontSize=Mathf.RoundToInt(Screen.height*(incoming || pos.z<=0 ? .042f : .067f));
            tone.a=Mathf.Clamp01((.94f-t)*4);
            number.color=tone;
            number.text=Language.Show(pos.z<=0?F("{0}  ·  REAR",label):label);
        }
    }
}
