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
        internal const string Ink = "#09131E", Card = "#142634", White = "#F1F6F3", Muted = "#ABC4CC",
            Gold = "#FFBE50", Mint = "#53E5C7", Red = "#FF736D", Blue = "#82B7FF";
        internal string Accent = Gold;
        readonly RectTransform root;
        readonly List<Graphic> pool = new();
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
            scale = Mathf.Min(safe.width / 960, safe.height / 720);
            W = Mathf.Min(1550, safe.width / scale);
            root.anchoredPosition = new(safe.center.x - W * scale / 2, safe.center.y + 360 * scale - Screen.height);
            root.localScale = Vector3.one * scale;
            used = 0;
            if (reset) focus = 0;
            buttons.Clear();
        }

        internal void End()
        {
            foreach (var g in pool.Skip(used)) g.gameObject.SetActive(false);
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
            g.gameObject.SetActive(true);
            g.color = Kit.ColorOf(color);
            var t = g.rectTransform;
            t.anchorMin = t.anchorMax = t.pivot = new(0, 1);
            t.anchoredPosition = new(x,-y);
            t.sizeDelta = new(width,height);
            return g;
        }

        internal void Box(float x, float y, float w, float h, string color = Card) => Part<Image>(x,y,w,h,color);

        internal void Barcode(float x, float y)
        {
            foreach (int width in new[]{6,3,2,7,4,8,2,2,6,3})
            {
                Box(x,y,width,26,Accent);
                x += width+3;
            }
        }

        internal void Portrait(float x, float y, float size, Texture texture) =>
            Part<RawImage>(x,y,size,size,White).texture = texture;

        internal void Text(float x, float y, float w, float h, string content, int size = 24,
            string color = White, bool bold = false, bool center = false)
        {
            var t = Part<Text>(x,y,w,h,color);
            t.font = Kit.Face;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 15;
            t.resizeTextMaxSize = size;
            t.text = content;
        }

        internal void Button(float x, float y, float w, float h, string label, Action click, bool primary = false)
        {
            bool on = click != null;
            var border = Part<Image>(x,y,w,h,"#365361");
            string bg = primary && on ? Accent : on ? "#142D3E" : "#10202A";
            Box(x+3,y+3,w-6,h-6,bg);
            if (on)
            {
                Box(x+5,y+5,Mathf.Min(26,w*.24f),3,primary ? Ink : Mint);
                Box(x+w-13,y+h-8,8,3,primary ? Ink : "#548292");
            }
            Text(x+7,y+4,w-14,h-8,label,24,!on ? "#8399A6" : primary ? Ink : White,true,true);
            if (on) buttons.Add((label, new Rect(x,y,w,h),border,click));
        }

        void Highlight()
        {
            foreach (var b in buttons) b.image.color = Kit.ColorOf("#365361");
            if (usingKeys && buttons.Count > 0) buttons[focus].image.color = Kit.ColorOf(Mint);
        }

        internal bool Click(Vector2 position)
        {
            var point = new Vector2((position.x - safe.center.x) / scale + M, (safe.center.y-position.y) / scale + 360);
            int i = buttons.FindLastIndex(b => b.box.Contains(point));
            if (i < 0) return false;
            usingKeys = false;
            focus = i;
            Highlight();
            Submit();
            return true;
        }

        internal void Submit()
        {
            if (buttons.Count > 0) buttons[focus].click();
        }

        internal void Cycle()
        {
            if (buttons.Count == 0) return;
            usingKeys = true;
            focus = (focus+1) % buttons.Count;
            Highlight();
        }

#if CYBER_SMOKE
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
