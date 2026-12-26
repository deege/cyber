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
        bool city, gate;
        int unlocked;
        bool Ruins => area=="mile";
        bool Vault => area=="vault";
        Vector3 destination;
        Quaternion facing;
        float Span => city ? 5f : 3.6f;

        /// <summary>Display range using the rendered map scale. Rules still count grid steps.</summary>
        internal float Metres(int steps) => Mathf.Round(steps*Span*10)/10f;
        internal Vector2 Look;
        internal float TargetYaw;
        float impactYaw;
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
            Application.lowMemory+=DiscardMarket;
        }

        internal void SetView(float fraction)
        {
            if (camera.rect.width!=fraction) camera.rect=new Rect(0,0,fraction,1);
        }

        internal void Release()
        {
            Effects.Release();
            Application.lowMemory-=DiscardMarket;
            DiscardMarket();
            marketLighting?.Release();
            districtLighting.Release();
            if (residue) Object.Destroy(residue);
        }

        /// <summary>Recreate localized signs even when the active map has not changed.</summary>
        internal void RefreshLanguage(Game game)
        {
            DiscardMarket();
            area=null;
            Sync(game);
        }

        internal void Sync(Game game,bool restore=false)
        {
            var s = game.S;
            int doors=0;
            foreach (var edge in game.Data.Edges)
                if (edge.area==s.area && edge.Open(s.flags)) doors++;
            bool rebuild = restore || s.area != area || doors!=unlocked;
            if (rebuild) Build(game,doors);
            destination = Cell(s.cell) + up * 1.56f;
            facing = Quaternion.Euler(0, s.facing * 90, 0);
            if (rebuild) camera.transform.SetPositionAndRotation(destination, facing);
            if (Ruins)
            {
                bool power=game.Has("power");
                liveWard.SetActive(power);
                darkWard.SetActive(!power);
            }
            SyncWarnings(game);
            foreach (var e in s.enemies)
            {
                if (game.Data.Spawns[e.id].area!=area) continue;
                if (!actors.TryGetValue(e.id, out var actor))
                {
                    actors[e.id] = actor = kit.Person(root, game.Type(e).model, Cell(e.cell), 180, game.Type(e).id=="trustee"?2.46f:2.14f);
                    if (game.Type(e).id=="trustee")
                    {
                        kit.Attach(actor,"Prop_Shield",new(-.52f,1.17f,.51f),new(1.1f,1.85f,.2f));
                        var badge=new GameObject("Badge").transform;
                        badge.SetPositionAndRotation(actor.position+actor.rotation*new Vector3(-.52f,1.17f,.64f),Quaternion.identity);
                        badge.SetParent(actor,true);
                        kit.Panel(badge,badge.position,new(.56f,.29f,.024f),"#160A06");
                        kit.Sign(badge,"Seized",badge.position+back*.017f,0,.48f,Portal.Gold,true,.25f);
                        kit.Attach(actor,"Wep_Shock_Stick",new(.64f,1.47f,.36f),new(.15f,2.65f,.15f));
                    }
                    else if (game.Type(e).model=="Surgeon")
                    {
                        foreach (int side in new[]{-1,1})
                            kit.Attach(actor,"Sewer/SM_Wep_Surgical_Tool_01",new(side*.69f,1.54f,.38f),
                                new(.39f,1.64f,.38f),side*22);
                        kit.Attach(actor,"Sewer/SM_Prop_Sign_Medical_01",new(0,1.42f,.42f),new(.55f,.55f,.14f));
                    }
                    mutants.Add(e.id,actor.gameObject.AddComponent<MutantMotion>());
                    Soundscape.Source(actor,"Breath",.42f,10,effect:true).pitch = e.cell%2==0 ? .85f : 1;
                }
                var hit=game.Impacts.Find(h=>h.enemy==e.id && h.victim==null && h.amount>0);
                var motion=mutants[e.id];
                if (e.unclaimed && !motion.Case) RecoveryCase(motion);
                motion.Sync(CombatPosition(game,e),e,game.Strikes.Contains(e.id),game.WindingUp(e),rebuild,hit.source);
            }
            foreach (var site in game.Data.Sites.Values)
            {
                if (site.area!=area || string.IsNullOrEmpty(site.model) || !actors.TryGetValue(site.id,out var npc)) continue;
                bool visible=game.Has(site.requires);
                foreach (var member in s.party)
                    if (member.id==site.Person) { visible=false; break; }
                if (npc.gameObject.activeSelf!=visible) npc.gameObject.SetActive(visible);
            }
        }

        void RecoveryCase(MutantMotion motion)
        {
            var box=new GameObject("Salvage").transform;
            box.SetParent(root,false);
            kit.Prop(box,"Prop_Crate",up*.22f,new(.66f,.44f,.49f));
            foreach (int side in new[]{-1,1})
                kit.Panel(box,up*.22f+right*(side*.21f),new(.038f,.46f,.51f),Portal.Gold,1);
            motion.Case=box;
            motion.Tag=new GameObject("Label").transform;
            motion.Tag.SetParent(box,false);
            motion.Tag.localPosition=up*.76f;
            kit.Panel(motion.Tag,up*.76f,new(.94f,.26f,.03f),"#120E08");
            kit.Sign(motion.Tag,"Recovery",up*.76f-forward*.024f,0,.79f,Portal.Gold,true,.22f);
            kit.Air(box,up*.035f,new(1.25f,.98f),"#050406EB",AirEffect.Contact);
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
            // Leave a clear lane to the taller unit behind a Claims aide.
            float offset=game.Type(enemy).behavior=="ward"?1.02f:.74f;
            return center+Cross(up,ray)*(offset*(nearer-farther)/Mathf.Max(1,nearer+farther));
        }

        internal void Track(string id) =>
            Effects.Selected=id!=null && mutants.TryGetValue(id,out var actor)?actor:null;

#if CYBER_SMOKE
        internal Vector2 Torso(Mutant foe) =>
            camera.WorldToScreenPoint(mutants[foe.id].transform.position+up*1.2f);
#endif

        /// <summary>Use the live pose and the camera's actual viewport, including free look and staggered groups.</summary>
        bool ProjectEnemy(Game game,Mutant foe,out Vector3 feet,out Vector3 head)
        {
            feet=head=default;
            if (foe.hp<=0 || !foe.revealed || !game.Sight(game.S.cell,foe.cell) ||
                !mutants.TryGetValue(foe.id,out var model) || !model.isActiveAndEnabled) return false;
            feet=camera.WorldToScreenPoint(model.transform.position);
            head=camera.WorldToScreenPoint(model.HeadPoint);
            return feet.z>camera.nearClipPlane && head.z>camera.nearClipPlane;
        }

        internal bool InView(Vector2 point) => camera.pixelRect.Contains(point);

        /// <summary>Test a padded body capsule in screen space. A nearer opponent covers a farther one.</summary>
        internal Mutant PickEnemy(Game game,Vector2 point)
        {
            if (!InView(point)) return null;
            Mutant hit=null;
            float depth=float.PositiveInfinity;
            foreach (var foe in game.Foes)
            {
                if (!ProjectEnemy(game,foe,out var feet,out var head) || feet.z>=depth) continue;
                Vector2 axis=head-feet;
                float height=axis.magnitude;
                if (height<1) continue;
                float t=Mathf.Clamp(Vector2.Dot(point-(Vector2)feet,axis)/axis.sqrMagnitude,.18f,.93f);
                float radius=Mathf.Max(camera.pixelHeight*.04f,height*.22f);
                if (Vector2.Distance(point,(Vector2)feet+axis*t)>radius) continue;
                hit=foe;
                depth=feet.z;
            }
            return hit;
        }

        /// <summary>Prefer close, well-aligned opponents in the flick direction. Never wrap at the screen edge.</summary>
        internal Mutant DirectionalEnemy(Game game,Mutant current,Vector2 direction)
        {
            Vector2 origin=camera.pixelRect.center;
            if (ProjectEnemy(game,current,out var basePoint,out var top))
                origin=(basePoint+top)*.5f;
            Mutant best=null;
            float score=float.PositiveInfinity;
            foreach (var foe in game.Foes)
            {
                if (foe==current || !ProjectEnemy(game,foe,out var feet,out var head)) continue;
                Vector2 center=(feet+head)*.5f;
                if (!camera.pixelRect.Contains(center)) continue;
                Vector2 delta=center-origin;
                float along=Vector2.Dot(delta,direction);
                if (along<=delta.magnitude*.5f) continue;
                float cost=delta.sqrMagnitude/along;
                if (cost>=score) continue;
                score=cost;
                best=foe;
            }
            return best;
        }

        internal void Feedback(Game game)
        {
            Effects.Clear();
            impactYaw=TargetYaw;
            Effects.Support(game.SupportPulse);
            foreach (var hit in game.Impacts)
            {
                var point=actors[hit.enemy].position;
                Effects.Add(point+up*1.34f,hit.source,hit.amount,hit.critical,hit.victim);
                if (hit.victim==null && game.S.enemies.Find(e=>e.id==hit.enemy).unclaimed) Effects.HoldAim=true;
            }
        }

        bool atTitle;
        internal void Tick(bool title=false)
        {
            float dt = Time.unscaledDeltaTime;
            var t = camera.transform;
            if (atTitle && !title) t.SetPositionAndRotation(destination,facing);
            atTitle=title;
            if (title) TitleView(t);
            else
            {
                t.position = Preferences.ReducedMotion ? destination : MoveTowards(t.position, destination, dt * 16);
                var rot = facing * Quaternion.Euler(-Look.y, (Effects.HoldAim?impactYaw:TargetYaw)+Look.x, 0);
                t.rotation = Preferences.ReducedMotion ? rot : Quaternion.RotateTowards(t.rotation, rot, dt * 430);
            }
            if (!Preferences.ReducedMotion)
                foreach (var fan in fans) fan.Rotate(forward,dt*66,Space.World);
            foreach (var mutant in mutants.Values) mutant.Tick(t.position, dt);
            Effects.Tick();
        }

        /// <summary>Slowly track the market from the entry lane without moving the party.</summary>
        void TitleView(Transform view)
        {
            float phase=Preferences.ReducedMotion?0:Time.unscaledTime*.16f;
            float drift=Mathf.Sin(phase);
            var eye=new Vector3(10.35f+drift*.67f,1.56f+.12f*Mathf.Sin(phase*2),6.85f+Mathf.Cos(phase)*.7f);
            view.SetPositionAndRotation(eye,Quaternion.Euler(-5f,-11f-4*drift,0));
        }

        void Build(Game g,int doors)
        {
            LeaveArea(g.S.area);
            unlocked=doors;
            actors.Clear();
            mutants.Clear();
            fans.Clear();
            area = g.S.area;
            gate = g.Has("open");
            var map = g.Data.Areas[area];
            accent = map.color;
            city = area == "city" || Ruins;
            var sky = ColorOf(Ruins?"#A4604A":Vault?"#102944":city ? "#383B82" : FogColor);
            camera.backgroundColor = sky;
            sky = sky.linear;
            sky.a = city ? .024f : .045f;
            Shader.SetGlobalFloat("_Street", city ? 1 : 0);
            Shader.SetGlobalColor("_Sector", ColorOf(city ? "#27DDE5" : accent).linear);
            Shader.SetGlobalVector("_Haze", sky);
            if (area=="city" && ReturnToMarket(g)) return;
            root = new GameObject(area).transform;
            Soundscape.Source(root,city ? "Traffic" : "Pumps",.26f);
            if (city) PrepareStreet();
            else if (Vault) PrepareVault();
            else PrepareSewer(map);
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
            else SewerDetails(g);
            foreach (var site in g.Data.Sites.Values.Where(s => s.area == area)) Landmark(site, g);
            lighting.Finish();
        }

        void ServiceBay(Site site,Vector3 p)
        {
            bool panel=site.kind=="panel";
            if (panel)
            {
                Plant("Prop_Console_02",p+forward*1.07f+up*.58f,new(1.25f,1.16f,.76f),180);
                WorkLight(p+forward*1.07f+up*1.27f,0,Portal.Gold,1.08f);
                return;
            }
            var edge=p+right*1.19f;
            kit.Prop(root,"Prop_Crate",edge+up*.54f,new(1.28f,1.08f,.68f),90);
            kit.Panel(root,edge+up*1.54f,new(1.22f,.74f,.07f),"#061B16",0,90);
            kit.Sign(root,site.name,edge+left*.05f+up*1.72f,90,1.02f,accent,true,.22f);
            kit.Sign(root,site.area=="1A"?"Payroll":"Liquidation",edge+left*.05f+up*1.39f,90,.81f,Portal.Gold,true,.18f);
            WorkLight(edge+up*1.99f,90,accent,.9f);
            Plant("Prop_Body_Bag_01",p+forward*.9f+up*.22f,new(.64f,.44f,1.92f),90);
            Plant("Prop_Cable_Pile_07",p+back*.75f+up*.08f,new(1.43f,.16f,.71f));
        }

        void Landmark(Site s, Game g)
        {
            var p = Cell(s.cell);
            if (s.kind=="panel" || s.kind=="memo")
            {
                ServiceBay(s,p);
                return;
            }
            if (s.id=="SolCity" && !g.Has("rescued")) return;
            if (s.kind == "hazard") { Warning(s,p); return; }
            int dir = Enumerable.Range(0,4).FirstOrDefault(d => !g.Open(s.cell, s.cell + Catalog.Steps[d]));
            if (s.id is "manifold" or "sluice" or "nightshift") dir=3;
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
            else if (s.kind=="control")
                ControlPanel(s,p,n,dir*90);
            else if (s.kind=="rail" || s.kind=="gate")
                kit.Prop(root,"Prop_Vending_Machine",edge+up*1.15f,new(1.12f,2.3f,.76f),dir*90+180);
            else if (!string.IsNullOrEmpty(s.to))
            {
                kit.Prop(root, "Bld_Metal_Pipe_Frame", edge + up * 1.73f, new(2.16f,3.48f,.26f), dir * 90);
                kit.Prop(root, "Prop_Ladder", edge + up * 1.72f - n * .16f, new(.96f,3.46f,.26f), dir * 90);
            }
            else if (s.kind == "cache" || s.id=="nightshift")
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
            if (s.kind=="control" || s.kind == "shop" && !Ruins || s.id == "bill") return;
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
