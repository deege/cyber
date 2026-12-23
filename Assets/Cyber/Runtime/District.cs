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
        internal readonly BattleFx Effects;
        readonly Kit kit;
        readonly Dictionary<string, Transform> actors = new();
        readonly Dictionary<string, MutantMotion> mutants = new();
        Transform root;
        string area, accent;
        bool city, gate, archive;
        bool Ruins => area=="mile";
        bool Vault => area=="vault";
        Vector3 destination;
        Quaternion facing;
        float Span => city ? 5f : 3.6f;

        /// <summary>Display range using the rendered map scale. Rules still count grid steps.</summary>
        internal float Metres(int steps) => Mathf.Round(steps*Span*10)/10f;
        internal Vector2 Look;
        internal float TargetYaw;
        internal bool Moving => Distance(camera.transform.position, destination) > .03f;
        Vector3 Cell(int cell) => new Vector3(cell % 10, 0, cell / 10) * Span;

        internal District(Camera cam, Kit art)
        {
            kit = art;
            camera = cam;
            Effects=new BattleFx(camera,kit);
            camera.fieldOfView = 66;
            camera.nearClipPlane = .04f;
            camera.farClipPlane = 46;
            camera.clearFlags = CameraClearFlags.SolidColor;
        }

        internal void SetView(float fraction)
        {
            if (camera.rect.width!=fraction) camera.rect=new Rect(0,0,fraction,1);
        }

        internal void Release()
        {
            Effects.Release();
            lighting.Release();
            if (residue) Object.Destroy(residue);
        }

        /// <summary>Recreate localized signs even when the active map has not changed.</summary>
        internal void RefreshLanguage(Game game)
        {
            area=null;
            Sync(game);
        }

        internal void Sync(Game game)
        {
            var s = game.S;
            bool rebuild = s.area != area || gate != game.Has("open") || archive != game.Has("unseal");
            if (rebuild) Build(game);
            destination = Cell(s.cell) + up * 1.56f;
            facing = Quaternion.Euler(0, s.facing * 90, 0);
            if (rebuild) camera.transform.SetPositionAndRotation(destination, facing);
            SyncWarnings(game);
            foreach (var e in s.enemies.Where(e => game.Data.Spawns[e.id].area == area))
            {
                if (!actors.TryGetValue(e.id, out var actor))
                {
                    actors[e.id] = actor = kit.Person(root, game.Type(e).model, Cell(e.cell), 180, 2.14f);
                    if (game.Type(e).model=="Surgeon")
                    {
                        kit.Attach(actor,"Sewer/SM_Wep_Surgical_Tool_01",new(.64f,1.34f,.38f),new(.32f,1.1f,.36f));
                        kit.Attach(actor,"Sewer/SM_Prop_Sign_Medical_01",new(0,1.42f,.42f),new(.55f,.55f,.14f));
                    }
                    mutants.Add(e.id,actor.gameObject.AddComponent<MutantMotion>());
                    Soundscape.Source(actor,"Breath",.42f,10).pitch = e.cell%2==0 ? .85f : 1;
                }
                mutants[e.id].Sync(CombatPosition(game,e),e,game.Strikes.Contains(e.id),game.WindingUp(e),rebuild);
            }
            foreach (var site in game.Data.Sites.Values.Where(x => x.area == area && !string.IsNullOrEmpty(x.model)))
                if (actors.TryGetValue(site.id,out var npc)) npc.gameObject.SetActive(game.Has(site.requires) && !s.party.Any(m => m.id == site.Person));
        }

        /// <summary>Stagger collinear opponents inside their squares so the front model cannot hide the rear target.</summary>
        Vector3 CombatPosition(Game game,Mutant enemy)
        {
            var center=Cell(enemy.cell);
            if (game.Foes.Count<2 || !game.Foes.Contains(enemy)) return center;
            var origin=Cell(game.S.cell);
            var ray=(center-origin).normalized;
            int nearer=0, farther=0;
            foreach (var other in game.Foes)
            {
                if (other==enemy || Dot(ray,(Cell(other.cell)-origin).normalized)<.999f) continue;
                if (Game.Distance(other.cell,game.S.cell)<Game.Distance(enemy.cell,game.S.cell)) nearer++;
                else farther++;
            }
            return center+Cross(up,ray)*(.74f*(nearer-farther)/Mathf.Max(1,nearer+farther));
        }

        internal void Track(string id) =>
            Effects.Selected=id!=null && mutants.TryGetValue(id,out var actor)?actor:null;

        internal void Feedback(Game game)
        {
            Effects.Clear();
            foreach (var hit in game.Impacts)
            {
                var victim=game.S.enemies.FirstOrDefault(e=>e.cell==hit.cell && game.Data.Spawns[e.id].area==area
                    && actors.TryGetValue(e.id,out var model) && model.gameObject.activeSelf);
                var point=victim==null?Cell(hit.cell):actors[victim.id].position;
                Effects.Add(point+up*1.34f,hit.source,hit.amount,hit.critical,hit.victim);
            }
        }

        internal void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            var t = camera.transform;
            t.position = MoveTowards(t.position, destination, dt * 16);
            var rot = facing * Quaternion.Euler(-Look.y, TargetYaw+Look.x, 0);
            t.rotation = Quaternion.RotateTowards(t.rotation, rot, dt * 430);
            foreach (var fan in fans) fan.Rotate(forward,dt*66,Space.World);
            foreach (var mutant in mutants.Values) mutant.Tick(t.position, dt);
            Effects.Tick();
        }

        void Build(Game g)
        {
            if (root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            actors.Clear();
            mutants.Clear();
            fans.Clear();
            area = g.S.area;
            gate = g.Has("open");
            archive = g.Has("unseal");
            root = new GameObject(area).transform;
            var map = g.Data.Areas[area];
            accent = map.color;
            city = area == "city" || Ruins;
            Soundscape.Source(root,city ? "Traffic" : "Pumps",.26f);
            if (city) PrepareStreet();
            else if (Vault) PrepareVault();
            else PrepareSewer(map);
            var sky = ColorOf(Ruins?"#A4604A":Vault?"#102944":city ? "#383B82" : FogColor);
            camera.backgroundColor = sky;
            sky = sky.linear;
            sky.a = city ? .024f : .045f;
            Shader.SetGlobalFloat("_Street", city ? 1 : 0);
            Shader.SetGlobalColor("_Sector", ColorOf(city ? "#27DDE5" : accent).linear);
            Shader.SetGlobalVector("_Haze", sky);
            foreach (int cell in Enumerable.Range(0, map.rows.Length * 10).Where(map.Walk))
            {
                if (city) Pavement(Cell(cell));
                else if (Vault) ArchiveTile(cell);
                else Catwalk(map,cell);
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
                    else if (Ruins) Foreclosure(cell,dir,p,n);
                    else if (Vault) ArchiveWall(cell,dir,p,n);
                    else if (city) Frontage(cell, dir, p, n);
                    else GuardRail(g,cell,dir,p,n);
                }
            }
            if (Ruins) Auction();
            else if (Vault) ArchiveDetails();
            else if (city) { Skyline(); StreetLife(); }
            else SewerDetails();
            foreach (var site in g.Data.Sites.Values.Where(s => s.area == area)) Landmark(site, g);
            lighting.Finish();
        }

        void Landmark(Site s, Game g)
        {
            var p = Cell(s.cell);
            if (s.id=="SolCity" && !g.Has("rescued")) return;
            if (s.kind == "hazard") { Warning(s,p); return; }
            int dir = Enumerable.Range(0,4).FirstOrDefault(d => !g.Open(s.cell, s.cell + Catalog.Steps[d]));
            var n = Quaternion.Euler(0, 90 * dir, 0) * forward;
            var edge = p + n * (city ? 1.62f : 1.17f);
            if (s.id == "Sol") edge = p + n*1.58f;
            if (s.id=="relay") { dir=1; n=right; edge=p+n*1.56f; }
            if (!city && s.kind=="cache") edge=p+n*1.27f;
            if (s.id=="lock" && gate) { dir=1; n=right; edge=p+n*1.16f; }
            if (s.id == "bill") { dir=1; n=right; edge=p+right*1.95f; }
            if (s.id == "escrow") { dir=0; n=forward; edge=p+forward*1.1f; }
            if (!string.IsNullOrEmpty(s.model))
            {
                actors[s.id] = kit.Person(root, s.model, edge, 180 + dir * 90, 1.84f);
                if (s.id == "Sol") RescueCage(edge,dir*90);
                if (city)
                {
                    crowd.Idle(actors[s.id]);
                    lighting.Shade(edge, .83f);
                    lighting.Lamp(edge - n*.74f, 3.48f, "#73ffec", .85f);
                }
            }
            else if (s.kind=="rail" || s.kind=="gate")
                kit.Prop(root,"Prop_Vending_Machine",edge+up*1.15f,new(1.12f,2.3f,.76f),dir*90+180);
            else if (!string.IsNullOrEmpty(s.to))
            {
                kit.Prop(root, "Bld_Metal_Pipe_Frame", edge + up * 1.73f, new(2.16f,3.48f,.26f), dir * 90);
                kit.Prop(root, "Prop_Ladder", edge + up * 1.72f - n * .16f, new(.96f,3.46f,.26f), dir * 90);
            }
            else if (s.kind == "cache")
            {
                kit.Panel(root,edge+down*.14f,new(1.28f,.28f,1), "#465055",0,dir*90);
                kit.Prop(root, "Prop_Crate", edge + up * .45f, new(1.12f,.9f,.9f), dir * 90);
            }
            else if (s.id != "lock")
                kit.Prop(root, "Prop_Street_Console", edge + up * .76f, new(.8f,1.52f,.62f), dir * 90 + 180);
            string hue = s.kind == "ladder" ? "#ffae42" : "#68F9E4";
            foreach (int sign in new[]{-1,1})
            {
                kit.Panel(root, p + right * sign * .81f + up * .015f, new(.04f,.02f,1.64f), hue, 1);
                kit.Panel(root, p + forward * sign * .81f + up * .015f, new(1.64f,.02f,.04f), hue, 1);
            }
            if (s.kind == "shop" && !Ruins || s.id == "bill") return;
            if (s.kind=="cache" && !city)
            {
                var plate = edge+up*.71f-n*.47f;
                kit.Panel(root,plate,new(1.13f,.28f,.04f),"#081324",.15f,dir*90);
                kit.Sign(root,s.name,plate-n*.03f,dir*90,.99f,hue,true,.26f);
                return;
            }
            var panel = edge + up * 2.19f - n * .34f;
            kit.Panel(root, panel, new(2.35f,.48f,.08f), "#081324", city ? 0 : .15f, dir * 90);
            kit.Sign(root, s.name, panel - n * .05f, dir * 90, Mathf.Min(2.14f, s.name.Length * .2f), hue,true,.46f);
        }
    }
}
