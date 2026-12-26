using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Object;

namespace Cyber
{
    internal enum AirEffect { Contact, Exhaust, Leak, Halo }

    /// <summary>Place licensed modules by their visible bounds, independent of vendor pivots.</summary>
    internal sealed partial class Kit
    {
        internal static Color ColorOf(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        static readonly Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        internal static Font Face => Language.Font ? Language.Font : fallback;
        internal readonly Dictionary<string, Texture2D[]> Portraits = new();
        readonly Dictionary<string, Material> surfaces = new();
        readonly Transform templates = new GameObject("Prop templates").transform;
        readonly Dictionary<string, (Transform model, Bounds bounds)> props = new();
        readonly Material metal = Resources.Load<Material>("LocalArt/PolygonCyberCity_01_A");
        readonly Material industrial = Resources.Load<Material>("LocalArt/PolygonSciFiHorror_01_A");
        readonly Material ladder = new(Resources.Load<Shader>("Spill"));
        readonly Material ink = new(Resources.Load<Shader>("Sign"));
        readonly Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        readonly Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        readonly Dictionary<string, string> heads = new()
        {
            ["Fighter"] = "Mercenary_Male", ["Medic"] = "Cyborg_Female", ["Tech"] = "Street_Male",
            ["Ivy"] = "Mercenary_Female", ["Hex"] = "Cyborg_Male", ["Sol"] = "Rich_Male",
            ["Rue"] = "Racer_Female", ["Ada"] = "Rich_Female", ["Surgeon"] = "Robot_Mercenary",
            ["Guard"] = "Male_Soldier", ["Racer"] = "Racer_Female", ["Porter"] = "Robot_Damaged",
            ["Caster"] = "Female_Soldier", ["Wretch"] = "ZombieBoss_Wretch", ["Brute"] = "ZombieBoss_Brute"
        };

        readonly List<(Camera camera, Transform model, Texture2D[] frames)> scans = new();
        readonly Material[] grate = new Material[3];

        internal Kit(Transform owner)
        {
            templates.SetParent(owner,false);
            templates.gameObject.SetActive(false);
            industrial.SetFloat("_Wear",1);
            ladder.SetTexture("_Albedo_Map", Resources.Load<Texture2D>("LocalArt/PolygonConstruction_Texture_01_A"));
            int i = 0;
            foreach (string surface in new[] { "Wall_21", "Floor_01", "Mesh_01" })
            {
                var material = new Material(Resources.Load<Shader>("Spill"));
                material.SetTexture("_Albedo_Map", Resources.Load<Texture2D>("LocalArt/" + surface));
                material.SetFloat("_Wear",1);
                material.SetColor("_Tint", ColorOf("#64717c"));
                grate[i++] = material;
            }
            foreach (var job in new[] { "Fighter","Medic","Tech","Caster","Ivy","Hex","Sol","Rue","Ada" }) Portrait(job);
        }

        /// <summary>Sample short head turns once, then release the cameras and rigs even on a four-person HUD.</summary>
        internal System.Collections.IEnumerator FinishPortraits()
        {
#if CYBER_SMOKE
            Color32[] initial=null;
#endif
            var end=new WaitForEndOfFrame();
            for (int frame=0;frame<6;frame++)
            {
                foreach (var (_,model,_) in scans)
                {
                    var head=model.GetComponentsInChildren<Transform>().FirstOrDefault(b=>b.name=="Head");
                    if (head) head.rotation=(frame==5?Quaternion.Euler(-17,-7,9):Quaternion.Euler(-1,4,0))*head.rotation;
                }
                yield return end;
                var previous=RenderTexture.active;
                foreach (var (camera,_,frames) in scans)
                {
                    RenderTexture.active=camera.targetTexture;
                    var image=frames[frame];
                    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
#if CYBER_SMOKE
                    if (frames==Portraits["Fighter"])
                    {
                        if (frame==0) initial=image.GetPixels32();
                        if (frame==4) FaceChanged=!initial.SequenceEqual(image.GetPixels32());
                    }
#endif
                    image.Apply(false,true);
                }
                RenderTexture.active=previous;
            }
            foreach (var (camera,model,_) in scans)
            {
                Destroy(camera.targetTexture);
                Destroy(camera.gameObject);
                Destroy(model.gameObject);
            }
            scans.Clear();
        }

#if CYBER_SMOKE
        internal bool FaceChanged { get; private set; }
#endif
        internal void Panel(Transform parent, Vector3 pos, Vector3 size, string tone, float glow = 0, float yaw = 0)
        {
            string key = tone + glow;
            if (!surfaces.TryGetValue(key, out var mat))
            {
                mat = new Material(Resources.Load<Shader>("Spill"));
                mat.SetColor("_Tint", ColorOf(tone));
                mat.SetFloat("_Wear",1);
                mat.SetFloat("_Glow", Mathf.Max(0, glow));
                mat.SetFloat("_Wet", glow < 0 ? 1 : 0);
                surfaces.Add(key, mat);
            }
            var node = new GameObject("Trim", typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(parent, false);
            node.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            node.transform.localScale = size;
            node.GetComponent<MeshFilter>().sharedMesh = cube;
            node.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        internal void Air(Transform parent, Vector3 position, Vector2 size, string color, AirEffect effect = AirEffect.Exhaust, float yaw = 0)
        {
            string key = "air"+color+effect;
            if (!surfaces.TryGetValue(key, out var mat))
            {
                mat = new Material(Resources.Load<Shader>("Air"));
                mat.SetColor("_Color", ColorOf(color));
                mat.SetFloat("_Effect", (float)effect);
                surfaces.Add(key, mat);
            }
            var node = new GameObject(effect.ToString(), typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(parent, true);
            node.transform.SetPositionAndRotation(position, Quaternion.Euler(effect==AirEffect.Contact ? 90 : 0,yaw,0));
            node.transform.localScale = new Vector3(size.x,size.y,1)/parent.lossyScale.x;
            node.GetComponent<MeshFilter>().sharedMesh = quad;
            node.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        internal Transform Prop(Transform parent, string id, Vector3 pos, Vector3 size, float yaw = 0)
        {
            if (!props.TryGetValue(id,out var prop)) props.Add(id,prop=PrepareProp(id));
            var t = Instantiate(prop.model, parent, false);
            var bounds = prop.bounds;
            var b = Vector3.Max(Vector3.one * .001f, bounds.size);
            var scale = new Vector3(size.x / b.x, size.y / b.y, size.z / b.z);
            t.localScale = Vector3.Scale(t.localScale, scale);
            t.rotation = Quaternion.Euler(0, yaw, 0);
            t.position = pos - t.rotation * Vector3.Scale(bounds.center, scale);
            return t;
        }

        /// <summary>Measure each vendor pivot at unit parent scale and reuse its material overrides across areas.</summary>
        (Transform,Bounds) PrepareProp(string id)
        {
            bool sewer = id.StartsWith("Sewer/");
            string file = sewer ? id : "SM_" + (id.Length>=3 && id[^3]=='_' && char.IsDigit(id[^2]) && char.IsDigit(id[^1]) ? id : id + "_01");
            var asset = Resources.Load<GameObject>("LocalArt/" + file);
            if (!asset) throw new System.InvalidOperationException("Missing local art: "+file);
            var t = Instantiate(asset).transform;
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderers = t.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                int count = r.sharedMaterials.Length;
                if (id == "Bld_Floor_Grating")
                    r.sharedMaterials = count == 1 ? new[] { grate[2] } : new[] { metal, grate[0], grate[1] };
                else
                    r.sharedMaterials = Enumerable.Repeat(sewer ? industrial : id == "Prop_Ladder" ? ladder : metal, count).ToArray();
            }
            if (sewer)
                foreach (var r in renderers)
                    if (r.name.Contains("_Glass")) r.enabled = false;
            var bounds = BoundsOf(renderers);
            t.SetParent(templates,false);
            return (t,bounds);
        }

        static Bounds BoundsOf(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        internal Transform Person(Transform parent, string role, Vector3 pos, float yaw, float height)
        {
            var asset = Resources.Load<GameObject>("LocalArt/SM_Chr_" + heads[role] + "_01");
            if (!asset) throw new System.InvalidOperationException("Missing portrait: "+role);
            var t = Instantiate(asset, parent).transform;
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var animator in t.GetComponentsInChildren<Animator>()) animator.enabled = false;
            var bones = t.GetComponentsInChildren<Transform>();
            foreach (var arm in bones.Where(b => b.name.StartsWith("Shoulder_")))
            {
                var hand = bones.FirstOrDefault(b => b.name == "Hand_" + arm.name.Last());
                if (hand == null) continue;
                var target = new Vector3(Mathf.Sign(hand.position.x) * .22f, -.94f, role == "Wretch" ? 1.4f : .24f);
                arm.rotation = Quaternion.FromToRotation(hand.position - arm.position, target) * arm.rotation;
            }
            var skull = bones.FirstOrDefault(b => b.name == "Head");
            float h = skull != null && skull.position.y > .1f ? skull.position.y + .18f :
                BoundsOf(t.GetComponentsInChildren<Renderer>()).size.y;
            t.localScale *= height / h;
            t.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (parent) Air(t,pos+Vector3.up*.032f,new Vector2(height*.79f,height*.51f),"#020311ED",AirEffect.Contact);
            return t;
        }

        internal string Role(Member member) => Portraits.ContainsKey(member.id) ? member.id : member.job;

        /// <summary>Dress the clinical robot and equipment scan with licensed prop meshes.</summary>
        internal void Attach(Transform body,string part,Vector3 offset,Vector3 size,float yaw=0)
        {
            var item=Prop(null,part,body.position + body.rotation*offset,size,body.eulerAngles.y+yaw);
            item.SetParent(body,true);
        }

        void Portrait(string job)
        {
            int i = Portraits.Count;
            var pos = new Vector3(i * 5, 0, -80);
            var model = Person(null, job, pos, 160, 1.92f);
            var camera = new GameObject("ID scan").AddComponent<Camera>();
            camera.transform.position = pos + new Vector3(0, 1.57f, -1.15f);
            camera.fieldOfView = 38;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 3;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ColorOf("#31545a");
            var rt = new RenderTexture(192, 192, 16);
            camera.targetTexture = rt;
            var portrait = Enumerable.Range(0,6).Select(_=>new Texture2D(192,192,TextureFormat.RGB24,false)).ToArray();
            Portraits[job] = portrait;
            scans.Add((camera, model, portrait));
        }

        internal void Sign(Transform parent, Phrase text, Vector3 p, float yaw, float width, string color, bool capitals=false, float maxHeight=1.65f)
        {
            var label = new GameObject("Sign").AddComponent<TextMesh>();
            label.transform.SetParent(parent);
            label.font = Face;
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 72;
            label.fontStyle = FontStyle.Bold;
            label.color = ColorOf(color);
            label.richText=false;
            string line=Language.Show(text);
            bool translated=line!=text.Render();
            label.text=capitals && !translated ? line.ToUpperInvariant() : line;
            ink.mainTexture=Face.material.mainTexture;
            label.GetComponent<MeshRenderer>().sharedMaterial = ink;
            var size=label.GetComponent<Renderer>().bounds.size;
            float scale=width/Mathf.Max(1,size.x);
            if (translated) scale=Mathf.Min(scale,maxHeight/Mathf.Max(1,size.y));
            label.transform.localScale=Vector3.one*scale;
            label.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        }
    }
}
