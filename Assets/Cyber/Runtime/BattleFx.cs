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
        readonly Material glow=new(Resources.Load<Shader>("Trace"));
        readonly Mesh streaks=new() { name="Impact trails" };
        readonly List<Vector3> vertices=new();
        readonly List<Color32> colors=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();
        readonly List<Text> labels=new();
        readonly Dictionary<string,Transform> models=new();
        readonly List<(Vector3 point,string source,Phrase label,Color tone,bool incoming,bool hit)> bursts=new();
        float start;
        Transform weapon;
        readonly Image marker;
        internal MutantMotion Selected;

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
            bursts.Clear();
            streaks.Clear();
            foreach (var label in labels) label.enabled=false;
            if (weapon) weapon.gameObject.SetActive(false);
            weapon=null;
        }

        internal void Add(Vector3 point,string source,int damage,bool critical,string victim)
        {
            bool incoming=victim!=null;
            Phrase label=incoming ? damage==0 ? F("{0}  DODGE",victim) : F("{0}  -{1} HP",victim,damage) :
                damage==0 ? "MISS" : F(critical?"CRIT  -{0}":"-{0}",damage);
            string color=damage==0?Portal.White:incoming?Portal.Red:critical?Portal.Gold:
                source=="nano"?"#C88AFF":source=="override"||source=="bar"?Portal.Mint:Portal.Gold;
            bursts.Add((point,source,label,Kit.ColorOf(color),incoming,damage>0));
            start=Time.unscaledTime;
            if (!incoming && (source=="bar" || source=="gun" || source=="rifle")) Equip(source);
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
            if (bursts.Count==0) return;
            float age=Time.unscaledTime-start;
            if (age>1.1f) { Clear(); return; }
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            uv.Clear();
            if (weapon) Swing(age);
            int row=0;
            foreach (var burst in bursts)
            {
                var (point,source,label,tone,incoming,hit)=burst;
                float t=age-(incoming?.15f:0);
                if (t<0) continue;
                if (t<.38f && !incoming) Trace(point,source,tone,t,hit);
                if (t<.31f && incoming && hit) Incoming(point,tone,t);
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
                float kick=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.22f));
                weapon.localPosition=new(.155f,-.54f+.4f*arc,.52f-.09f*kick);
                weapon.localRotation=Quaternion.Euler(-6-12*kick,-5,-6);
            }
            weapon.gameObject.SetActive(t<1);
        }

        void Trace(Vector3 point,string source,Color color,float t,bool hit)
        {
            var eye=camera.transform;
            var end=point+(hit?zero:eye.right*.81f);
            var begin=eye.TransformPoint(.16f,-.12f,.62f);
            bool arc=source=="nano" || source=="override";
            if (source=="vent") begin=end+up*1.45f;
            if (source=="bar" || source=="strike")
            {
                begin=end+(eye.right+up)*.81f;
                end-=(eye.right+up)*.57f;
            }
            float fade=1-t/.38f;
            var previous=begin;
            int count=arc?15:1;
            for (int i=1;i<=count;i++)
            {
                var p=Lerp(begin,end,i/(float)count);
                if (i<count) p+=eye.right*(.085f*Mathf.Sin(i*7+t*38))+up*(.064f*Mathf.Cos(i*3+t*27));
                Line(previous,p,color,fade*(arc?.15f:.092f));
                previous=p;
            }
            if (!hit) return;
            var center=point+(eye.position-point).normalized*.44f;
            for (int i=0;i<16;i++)
            {
                var dir=Quaternion.AngleAxis(i*137,eye.forward)*eye.up;
                float r=t*(1.5f+i%5*.71f);
                Line(center+dir*r*.46f,center+dir*r,color,fade*.105f);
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
            float y=(incoming?.37f:.68f)+t*.12f-index*.067f;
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
