using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Cyber
{
    /// <summary>Safe-area canvas in 720-unit coordinates. All hit targets also participate in focus navigation.</summary>
    internal sealed class Portal
    {
        internal const string Ink = "#030D0A", Card = "#09241B", White = "#E5FFF2", Muted = "#A2BFB4",
            Gold = "#FFBE50", Mint = "#41FF9E", Red = "#FF6467", Blue = "#57DAFF";
        internal string Accent => Preferences.Accent;
        const string Rim = "#29825E";
        readonly Font display = Resources.Load<Font>("LocalArt/Portal/Orbitron-Bold");
        readonly Texture2D logo = Resources.Load<Texture2D>("TermsOfSurvival");
        readonly Dictionary<string,Sprite> sprites = new();
        readonly RectTransform root;
        readonly Dictionary<string,Texture2D> icons = new();
        internal float WorldFraction(float width) => (safe.center.x + (M-width)*scale)/Screen.width;
        readonly List<Graphic> pool = new();
        readonly List<Rect> panels = new();
        readonly List<(string label, Rect box, Image image, Action click)> buttons = new();
        int used, focus;
        bool usingKeys;
        Rect safe;
        float scale;
        internal float W { get; private set; }
        internal float M => W * .5f;
        internal bool Resized => Screen.safeArea != safe;
        internal int FocusIndex => focus;
        internal string Focused => buttons.Count > 0 ? buttons[focus].label : "";
        internal IEnumerable<string> Labels => buttons.Select(b => b.label);

        internal Portal()
        {
            var canvas = new GameObject("Vestige", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new(0, 1);
        }

        internal void Begin(bool reset)
        {
            safe = Screen.safeArea;
            // The same inset drives rendering, viewport width and pointer hit testing.
            const float margin=18;
            scale = Mathf.Min(safe.width / (960+2*margin), safe.height / (720+2*margin));
            W = Mathf.Min(1550, safe.width / scale-2*margin);
            root.anchoredPosition = new(safe.center.x - W * scale / 2, safe.center.y + 360 * scale - Screen.height);
            root.localScale = Vector3.one * scale;
            portraits.Clear();
            used = 0;
            if (reset) focus = 0;
            buttons.Clear();
            panels.Clear();
        }

        internal void End()
        {
            for (int i=used;i<pool.Count;i++)
                if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
            if (focus >= buttons.Count) focus = 0;
            Highlight();
        }

        T Part<T>(float x, float y, float width, float height, string color) where T : Graphic
        {
            if (used < pool.Count && pool[used] is not T)
            {
                int reusable = pool.FindIndex(used, g => g is T);
                if (reusable >= 0)
                {
                    var match = pool[reusable];
                    pool.RemoveAt(reusable);
                    pool.Insert(used, match);
                    match.transform.SetSiblingIndex(used);
                }
            }
            if (used >= pool.Count || pool[used] is not T)
            {
                var node = new GameObject(typeof(T).Name, typeof(RectTransform));
                var element = node.AddComponent<T>();
                element.raycastTarget = false;
                node.transform.SetParent(root, false);
                node.transform.SetSiblingIndex(used);
                pool.Insert(used, element);
            }
            var g = (T)pool[used++];
            if (!g.gameObject.activeSelf) g.gameObject.SetActive(true);
            g.color = Kit.ColorOf(color);
            if (g is Image image)
            {
                image.sprite=null;
                image.type=Image.Type.Simple;
                image.pixelsPerUnitMultiplier=1;
            }
            if (g is RawImage raw) raw.uvRect=new Rect(0,0,1,1);
            var t = g.rectTransform;
            t.anchorMin = t.anchorMax = t.pivot = new(0, 1);
            t.localRotation = Quaternion.identity;
            t.anchoredPosition = new(x,-y);
            t.sizeDelta = new(width,height);
            return g;
        }

        internal void Box(float x, float y, float w, float h, string color = Card) => Part<Image>(x,y,w,h,color);

        /// <summary>Reveal the wordmark without stretching it or leaking the crop into pooled portraits.</summary>
        internal void Logo(float x,float y,float width,float reveal=1)
        {
            float height=width*logo.height/logo.width;
            var image=Part<RawImage>(x,y,width,height*reveal,"#FFFFFF");
            image.texture=logo;
            image.uvRect=new Rect(0,1-reveal,1,reveal);
            if (reveal<1) Box(x-8,y+height*reveal,width+16,3,White);
        }

        /// <summary>Use the original HONETi slice borders and keep the tint independent of the source files.</summary>
        internal Image Plate(string id,float x,float y,float w,float h,string tone,float density=1)
        {
            if (!sprites.TryGetValue(id,out var sprite))
            {
                sprites[id]=sprite=Resources.Load<Sprite>("LocalArt/Portal/"+id);
                if (!sprite) throw new InvalidOperationException("Missing UI art. Run Tools/import-art.py for "+id);
            }
            var image=Part<Image>(x,y,w,h,tone);
            image.sprite=sprite;
            if (sprite.border!=Vector4.zero)
            {
                image.type=Image.Type.Sliced;
                image.pixelsPerUnitMultiplier=density;
            }
            return image;
        }

        internal void Panel(float x,float y,float w,float h,string tone=Card,string edge=Rim)
        {
            panels.Add(new Rect(x,y,w,h));
            if (Preferences.Contrast)
            {
                if (tone==Card || tone.Length==9) tone="#000000";
                if (edge==Rim) edge="#68DBAD";
            }
            Plate("Panel2",x,y,w,h,tone,1.3f);
            Plate("Panel2Stroke",x,y,w,h,edge,2.7f);
        }

        internal void Window(float x,float y,float w,float h,bool small)
        {
            string art=small?"WindowSmall":"Window";
            // Keep the top ornament outside the header text on the wider in-game screens.
            float density=small?3.6f:5.8f;
            if (Preferences.Contrast) Box(x+14,y+14,w-28,h-28,"#000000");
            Plate(art+"Bg",x,y,w,h,Preferences.Contrast?"#000000":"#04140FF9",density);
            Plate(art+"Frame",x,y,w,h,Mint,density);
        }

        internal void Barcode(float x, float y)
        {
            foreach (int width in new[]{6,3,2,7,4,8,2,2,6,3})
            {
                Box(x,y,width,26,Accent);
                x += width+3;
            }
        }

        readonly List<(RawImage image,Texture2D[] frames)> portraits=new();

        internal void Portrait(float x,float y,float size,Texture2D[] frames,bool subdued=false)
        {
            var image=Part<RawImage>(x,y,size,size,White);
            image.texture=frames[subdued?5:0];
            if (!subdued) portraits.Add((image,frames));
        }

        /// <summary>Offset glance timing per character without redrawing the interface.</summary>
        internal void AnimateFaces(float time)
        {
            if (Preferences.ReducedMotion) return;
            foreach (var (image,frames) in portraits)
            {
                float t=Mathf.Repeat(time+image.rectTransform.anchoredPosition.x*.008f+image.rectTransform.anchoredPosition.y*.013f,5.7f);
                int pose=Mathf.RoundToInt(Mathf.Clamp01(Mathf.Min(t,2.5f-t)*1.55f)*4);
                if (image.texture!=frames[pose]) image.texture=frames[pose];
            }
        }

        internal void Portrait(float x, float y, float size, Texture texture) =>
            Part<RawImage>(x,y,size,size,White).texture = texture;

        internal void Text(float x, float y, float w, float h, Phrase content, int size = 24,
            string color = White, bool bold = false, bool center = false)
        {
            if (Preferences.Contrast)
                color=color switch { Ink=>"#000000", White or Muted=>"#FFFFFF", "#8BA89C"=>"#B9CFC6", _=>color };
            var t = Part<Text>(x,y,w,h,color);
            bool heading=bold && size>=25;
            t.font = heading && !Language.Font ? display : Kit.Face;
            size=Mathf.RoundToInt(size*Preferences.TextSize*.01f);
            t.fontSize = size;
            t.fontStyle = bold && !heading ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 15;
            t.resizeTextMaxSize = size;
            t.supportRichText=false;
            t.text = Language.Show(content);
        }

        internal void Icon(float x,float y,float size,string id,string tone)
        {
            if (!icons.TryGetValue(id,out var image))
            {
                string file = id.StartsWith("Wep_") ? "SM_"+id+"_01_SciFiCyberCity_Clean" : "SciFiSoldier_"+id+"_01";
                icons[id] = image = Resources.Load<Texture2D>("LocalArt/HUD/ICON_"+file);
            }
            if (image) Part<RawImage>(x,y,size,size,tone).texture=image;
        }

        static readonly string[] arrows={"ArrowUp02","ArrowRight02","ArrowDown02","ArrowLeft02"};
        internal static string HeadingIcon(int direction) => arrows[direction];

        internal void Arrow(float x,float y,int direction,bool bent,bool available)
        {
            string id=bent ? direction==1 ? "ArrowCurvedRight" : "ArrowCurvedLeft" : HeadingIcon(direction);
            float size=bent?46:38;
            Plate(id,x-size/2,y-size/2,size,size,available?Mint:"#507566");
        }

        internal void Button(float x, float y, float w, float h, Phrase label, Action click, bool primary = false,
            string icon = null, string caption = null, int size = 24)
        {
            bool on = click != null;
            bool lit=primary && on;
            Plate("Panel1",x,y,w,h,lit?Accent:Preferences.Contrast?"#000000":on?"#092A20":"#0A1915",2);
            if (on && !Preferences.Contrast) Plate("Panel1Glow",x,y,w,h,lit?"#ECFFF888":"#28EF8B4A",2);
            var border=Plate("Panel1Stroke",x,y,w,h,on?Rim:"#244136",2);
            string tone = !on ? "#8BA89C" : primary ? Ink : White;
            float inset = icon==null ? 0 : Mathf.Min(46,h-14);
            if (icon!=null) Icon(x+9,y+(h-inset)/2,inset,icon,primary&&on?Ink:on?Mint:tone);
            float start=icon==null?7:inset+14;
            if (caption!="") Text(x+start,y+4,w-7-start,h-8,caption==null?label:(Phrase)caption,size,tone,true,true);
            if (on) buttons.Add((label.Render(), new Rect(x,y,w,h),border,click));
        }

        void Highlight()
        {
            var rim=Kit.ColorOf(Preferences.Contrast?"#68DBAD":Rim);
            var selected=usingKeys && buttons.Count>0 ? buttons[focus].image : null;
            foreach (var b in buttons)
            {
                bool active=b.image==selected;
                b.image.color=active?Kit.ColorOf(Preferences.Contrast?"#FFFF00":"#D2FF60"):rim;
                b.image.pixelsPerUnitMultiplier=active?1:2;
            }
        }

        Vector2 CanvasPoint(Vector2 position) =>
            new((position.x-safe.center.x)/scale+M,(safe.center.y-position.y)/scale+360);

        /// <summary>Prevent picking enemies through passive overlays without blocking swipe gestures.</summary>
        internal bool OverPanel(Vector2 position)
        {
            var point=CanvasPoint(position);
            foreach (var panel in panels)
                if (panel.Contains(point)) return true;
            return false;
        }

        internal bool Click(Vector2 position)
        {
            var point=CanvasPoint(position);
            int i = buttons.FindLastIndex(b => b.box.Contains(point));
            if (i < 0) return false;
            usingKeys = false;
            focus = i;
            Highlight();
            Submit();
            return true;
        }

        internal Action Clicked;

        internal void Submit(bool silent=false)
        {
            if (buttons.Count==0) return;
            if (!silent) Clicked?.Invoke();
            buttons[focus].click();
        }

        /// <summary>Restore keyboard or controller focus when the control is still available.</summary>
        internal void Focus(string label)
        {
            int index=buttons.FindIndex(b=>b.label==label);
            if (index<0) return;
            focus=index;
            Highlight();
        }

        internal void Cycle(bool reverse=false)
        {
            if (buttons.Count == 0) return;
            usingKeys = true;
            focus = (focus+(reverse ? buttons.Count-1:1)) % buttons.Count;
            Highlight();
        }

#if CYBER_SMOKE
        internal bool HasGraphics => used>0;

        internal Vector2 ButtonCenter(string label, int occurrence)
        {
            var center = buttons.Where(b => b.label==label).ElementAt(occurrence).box.center;
            return safe.center + new Vector2(center.x-M,360-center.y)*scale;
        }
#endif
        internal void Navigate(Vector2 delta)
        {
            if (buttons.Count == 0) return;
            usingKeys = true;
            var axis = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? new Vector2(Mathf.Sign(delta.x),0) :
                new Vector2(0,-Mathf.Sign(delta.y));
            var start = buttons[focus].box.center;
            float Score(int i)
            {
                var d = buttons[i].box.center - start;
                var along = Vector2.Dot(axis, d);
                return along <= 5 ? float.MaxValue : along + (d-axis*along).magnitude * 2;
            }
            int next = Enumerable.Range(0,buttons.Count).OrderBy(Score).First();
            focus = Score(next) < float.MaxValue ? next :
                (focus + (int)(axis.x + axis.y) + buttons.Count) % buttons.Count;
            Highlight();
        }
    }
}
