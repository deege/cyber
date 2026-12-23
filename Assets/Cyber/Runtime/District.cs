using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Cyber.Kit;
using static UnityEngine.Vector3;

namespace Cyber
{
    /// <summary>Renders authored cells, boundaries and set dressing. No physics drives traversal.</summary>
    internal sealed partial class District
    {
        readonly Camera camera;
        readonly Kit kit;
        readonly Dictionary<string, Transform> actors = new();
        readonly Dictionary<Transform, Vector3> destinations = new();
        Transform root;
        string area, accent;
        bool city, gate;
        Vector3 destination;
        Quaternion facing;
        float Span => city ? 5f : 3.6f;
        internal Vector2 Look;
        internal bool Moving => Distance(camera.transform.position, destination) > .03f;
        Vector3 Cell(int cell) => new Vector3(cell % 10, 0, cell / 10) * Span;

        internal District(Camera cam, Kit art)
        {
            kit = art;
            camera = cam;
            camera.fieldOfView = 66;
            camera.nearClipPlane = .04f;
            camera.farClipPlane = 46;
            camera.clearFlags = CameraClearFlags.SolidColor;
        }

        internal void Release() => lighting.Release();

        internal void Sync(Game game)
        {
            var s = game.S;
            bool rebuild = s.area != area || gate != game.Has("open");
            if (rebuild) Build(game);
            destination = Cell(s.cell) + up * 1.56f;
            facing = Quaternion.Euler(0, s.facing * 90, 0);
            if (rebuild) camera.transform.SetPositionAndRotation(destination, facing);
            destinations.Clear();
            foreach (var e in s.enemies.Where(e => game.Data.Spawns[e.id].area == area))
            {
                if (!actors.TryGetValue(e.id, out var actor))
                {
                    actors[e.id] = actor = kit.Person(root, game.Type(e).model, Cell(e.cell), 180, 2.14f);
                    Soundscape.Source(actor,"Breath",.42f,10).pitch = e.cell%2==0 ? .85f : 1;
                }
                actor.gameObject.SetActive(e.hp > 0 && e.revealed);
                destinations[actor] = Cell(e.cell);
            }
            foreach (var site in game.Data.Sites.Values.Where(x => x.area == area && !string.IsNullOrEmpty(x.model)))
                actors[site.id].gameObject.SetActive(!s.party.Any(m => m.id == site.id));
        }

        internal void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            var t = camera.transform;
            t.position = MoveTowards(t.position, destination, dt * 16);
            var rot = facing * Quaternion.Euler(-Look.y, Look.x, 0);
            t.rotation = Quaternion.RotateTowards(t.rotation, rot, dt * 430);
            foreach (var pair in destinations)
            {
                var actor = pair.Key;
                actor.position = MoveTowards(actor.position, pair.Value, dt * 6);
                var dir = t.position - actor.position;
                dir.y = 0;
                if (dir.sqrMagnitude > .01f) actor.rotation = Quaternion.LookRotation(dir);
            }
        }

        void Build(Game g)
        {
            if (root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            actors.Clear();
            area = g.S.area;
            gate = g.Has("open");
            root = new GameObject(area).transform;
            var map = g.Data.Areas[area];
            accent = map.color;
            city = area == "city";
            Soundscape.Source(root,city ? "Traffic" : "Pumps",.26f);
            if (city) PrepareStreet();
            var sky = ColorOf(city ? "#383B82" : "#14252E");
            camera.backgroundColor = sky;
            sky = sky.linear;
            sky.a = city ? .024f : .051f;
            Shader.SetGlobalFloat("_Street", city ? 1 : 0);
            Shader.SetGlobalColor("_Sector", ColorOf(city ? "#27DDE5" : accent).linear);
            Shader.SetGlobalVector("_Haze", sky);
            foreach (int cell in Enumerable.Range(0, map.rows.Length * 10).Where(map.Walk))
            {
                Ground(cell);
                for (int dir = 0; dir < 4; dir++)
                {
                    int neighbor = cell + Catalog.Steps[dir];
                    if (g.Open(cell, neighbor)) continue;
                    var p = Cell(cell);
                    var n = Quaternion.Euler(0, dir * 90, 0) * forward;
                    if (map.Walk(neighbor))
                    {
                        if (cell < neighbor && !city)
                            kit.Prop(root, "Bld_Door_Double", p + n * (Span/2) + up * 1.8f, new(Span,3.6f,.32f), dir * 90);
                    }
                    else if (city) Frontage(cell, dir, p, n);
                    else Wall(cell, dir * 90, p, n);
                }
            }
            if (city) { Skyline(); StreetLife(); }
            else SewerDetails();
            foreach (var site in g.Data.Sites.Values.Where(s => s.area == area)) Landmark(site, g);
            if (city) lighting.Finish();
        }

        void Ground(int cell)
        {
            var p = Cell(cell);
            if (city) { Pavement(p); return; }
            kit.Panel(root, p - up * .11f, new(3.61f,.20f,3.61f), "#192630", -1);
            kit.Panel(root, p + up * 3.94f, new(3.61f,.16f,3.61f), "#27333e");
            kit.Prop(root, "Bld_Floor_Grating", p - up * .025f, new(2.36f,.06f,3.58f));
            kit.Panel(root, p + up * 3.83f, new(1.68f,.05f,.13f), accent, 2);
            kit.Panel(root, p + up * 3.78f + forward * 1.72f, new(3.61f,.19f,.16f), "#475263");
            foreach (int side in new[] { -1, 1 })
            {
                kit.Panel(root, p + right * (side*1.26f), new(.065f,.012f,3.47f), accent, .35f);
                kit.Panel(root, p + forward * (side*1.79f), new(3.58f,.012f,.022f), "#080d15");
            }
        }

        void Wall(int cell, float yaw, Vector3 p, Vector3 n)
        {
            var end = p + n * 1.8f;
            var side = Cross(up, n);
            int style = (cell * 7 + (int)yaw / 90) % 5;
            kit.Panel(root, end + n * .18f + up * 1.92f, new(3.61f,3.9f,.34f), "#303446", 0, yaw);
            kit.Panel(root, end + side * 1.68f + up * 1.92f, new(.24f,3.86f,.41f), "#4B5362", 0, yaw);
            kit.Prop(root, "Bld_Pipe_Large_Group", end + up * 2.85f - n * .3f, new(3.6f,1.04f,.62f), yaw);
            kit.Panel(root, end - n * .1f + up * .24f, new(3.6f,.5f,.27f), "#101B24", 0, yaw);
            kit.Panel(root, end - n * .26f + up * .48f, new(3.6f,.06f,.08f), accent, 1, yaw);
            if (style == 1 || style == 3)
                kit.Prop(root, "Bld_Pipe_Large_Hatch", end - n * .24f + up * 1.43f, new(.52f,1.64f,1.64f), yaw - 90);
            else
            {
                kit.Prop(root, "Prop_Greeble_Wall_02", end - n * .16f + up * 1.56f + side, new(.86f,1.56f,.34f), yaw);
                kit.Sign(root, area + "  /  VESTIGE", end - n * .16f + up * 1.53f - side * .52f, yaw, 1.82f, accent);
            }
        }

        void Leak(int cell, int side)
        {
            var p = Cell(cell) + right * (1.31f*side);
            kit.Air(root,p+up*1.24f,new(.19f,2.54f),"#A9EDF396",AirEffect.Leak);
            kit.Air(root,p+up*.85f,new(1.84f,1.92f),accent+"94");
        }

        void SewerDetails()
        {
            void Tank(int cell, float x, float z) => kit.Prop(root, "Prop_Propane_Tank",
                Cell(cell) + new Vector3(x,.76f,z), new(.64f,1.52f,.64f));
            void Bed(int cell, float x) => kit.Prop(root, "Prop_Hospital_Bed",
                Cell(cell) + new Vector3(x,.59f,0), new(1.12f,1.18f,2.42f));
            void Notice(int cell, string text, int side)
            {
                var p = Cell(cell) + right * side * 1.1f + up * 1.78f;
                kit.Panel(root, p, new(2.95f,.84f,.08f), "#081622", 0, 90*side);
                kit.Sign(root, text, p - right * side * .06f, 90*side, 2.7f, accent);
            }
            if (area=="1A")
            {
                Leak(22,1);
                Leak(44,1);
                Tank(22,-1.08f,.8f);
                Notice(32, "WASTE IN   /   LIFE OUT", -1);
            }
            if (area=="2A")
            {
                Bed(22,1.08f);
                Leak(32,-1);
                kit.Prop(root,"Prop_Hibernation_Pod",Cell(32)+right*1.08f+up*1.28f,new(1.21f,2.56f,1.18f),-90);
                kit.Prop(root,"Prop_Hibernation_Pod_Console",Cell(33)+forward+up*.58f,new(.92f,1.16f,.82f),180);
                Notice(22, "COLD   /   TRIAL  17", -1);
            }
            if (area=="3")
            {
                Leak(22,1);
                Leak(27,1);
                Module("Prop_Wires_04",Cell(32)+up*3.72f).localScale = new(5.2f,1.3f,1);
                kit.Prop(root,"Prop_Robot_Posed_Pile",Cell(32)+left*.94f+up*.44f,new(1.36f,.88f,2.28f));
                Tank(27,-1.1f,.86f);
                Bed(47,1.03f);
                Notice(32, "TRIAL 17   /   REJECTS", -1);
            }
            if (area=="2B")
            {
                Leak(37,-1);
                foreach (int c in new[]{27,37,55}) Tank(c,1.03f,.6f);
                Notice(27, "AIR   /   8 CR PER LITRE", -1);
            }
            if (area=="1B")
            {
                Leak(37,-1);
                Notice(37, "DISCHARGE   /   01", 1);
                kit.Prop(root,"Env_Junk_Pile_03",Cell(27)+left+up*.45f,new(1.15f,.92f,2.62f));
            }
        }

        void Landmark(Site s, Game g)
        {
            var p = Cell(s.cell);
            int dir = Enumerable.Range(0,4).FirstOrDefault(d => !g.Open(s.cell, s.cell + Catalog.Steps[d]));
            var n = Quaternion.Euler(0, 90 * dir, 0) * forward;
            var edge = p + n * (city ? 1.62f : 1.17f);
            if (s.id == "bill") { dir=1; n=right; edge=p+right*1.95f; }
            if (s.id == "escrow") { dir=0; n=forward; edge=p+forward*1.1f; }
            if (!string.IsNullOrEmpty(s.model))
            {
                actors[s.id] = kit.Person(root, s.model, edge, 180 + dir * 90, 1.84f);
                if (city)
                {
                    crowd.Idle(actors[s.id]);
                    lighting.Shade(edge, .83f);
                    lighting.Lamp(edge - n*.74f, 3.48f, "#73ffec", .85f);
                }
            }
            else if (!string.IsNullOrEmpty(s.to))
            {
                kit.Prop(root, "Bld_Metal_Pipe_Frame", edge + up * 1.73f, new(2.16f,3.48f,.26f), dir * 90);
                kit.Prop(root, "Prop_Ladder", edge + up * 1.72f - n * .16f, new(.96f,3.46f,.26f), dir * 90);
            }
            else if (s.kind == "cache")
                kit.Prop(root, "Prop_Crate", edge + up * .45f, new(1.12f,.9f,.9f), dir * 90);
            else if (s.id != "lock")
                kit.Prop(root, "Prop_Street_Console", edge + up * .76f, new(.8f,1.52f,.62f), dir * 90 + 180);
            string hue = s.kind == "ladder" ? "#ffae42" : "#68F9E4";
            foreach (int sign in new[]{-1,1})
            {
                kit.Panel(root, p + right * sign * .81f + up * .015f, new(.04f,.02f,1.64f), hue, 1);
                kit.Panel(root, p + forward * sign * .81f + up * .015f, new(1.64f,.02f,.04f), hue, 1);
            }
            if (s.kind == "shop" || s.id == "bill") return;
            var panel = edge + up * 2.19f - n * .34f;
            kit.Panel(root, panel, new(2.35f,.48f,.08f), "#081324", 0, dir * 90);
            kit.Sign(root, s.name.ToUpperInvariant(), panel - n * .05f, dir * 90, Mathf.Min(2.14f, s.name.Length * .2f), hue);
        }
    }
}
