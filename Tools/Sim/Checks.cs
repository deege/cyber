using System;
using System.Linq;
using System.Text.Json;

namespace Cyber
{
    internal static class Checks
    {
        static void Check(bool pass, string name)
        {
            if (!pass) throw new Exception(name);
        }

        static void CheckRoute(Catalog data)
        {
            var links = data.Sites.Values.Where(x => x.kind=="ladder" && x.area!="vault" && x.area!="mile").ToArray();
            Check(links.Length == 6,"one-way connections");
            var expected = new[] { "city", "1A", "2A", "3", "2B", "1B", "city" };
            for (int i = 1; i < expected.Length; i++)
                Check(links.Single(l => l.area == expected[i-1]).to == expected[i], "shaft topology");
            var g = Game.Start(data, 9, "Lee", "Caster", new[] {0,0,0,0,data.Points,0,0});
            g.S.cell = 62;
            Check(!g.Act("travel"), "flyer required");
            g.S.flags.Add("flyer");
            g.Lead.hp = 1;
            Check(g.Act("travel") && g.Lead.hp > 12 && !g.Act("travel"), "sealed safe landing");
            g.S.area = "3";
            g.S.cell = 17;
            Check(!g.Act("travel"), "rescue required");
        }

        static void CheckDefeat(Catalog data)
        {
            var g = Game.Start(data, 3, "Lee", "Fighter", new[] {0,0,0,0,data.Points,0,0});
            g.S.cell = 31;
            Check(g.Act("choose 0") && g.Act("row Ivy"), "rear medic");
            g.S.area = "1A";
            g.S.cell = 22;
            g.S.facing = 3;
            g.Lead.hp = 1;
            Check(g.Act("turn 1") && g.Fighting, "combat start");
            int attempts=100;
            while (!g.Over && --attempts>=0) Check(g.Act("defend"),"defend until defeat");
            Check(g.Over && g.S.party[1].hp > 0 && !g.Act("defend"), "lead death with living companion");
        }

        static void CheckSewer(Catalog data, JsonSerializerOptions json)
        {
            Game AtValve(int points)
            {
                var g = Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points-points,0,0,points,0});
                g.S.area="1A";
                g.S.cell=42;
                g.Local.Single(e=>e.id=="batch0").hp=0;
                return g;
            }
            var low = AtValve(0);
            Check(low.HazardLoss(low.Vent)==4 && Game.VentPower(low.Vent)==12,"steam vent preview");
            Check(low.Act("move 1") && low.S.taken==4,"first steam purge");
            var state = JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(low.S,json),json);
            var loaded = new Game(data,state);
            Check(loaded.Act("move 3") && loaded.Act("move 1") && loaded.S.taken==4,"valve stays vented");
            var scout = AtValve(data.Points);
            Check(scout.HazardLoss(scout.Vent)==null,"safe vent preview");
            Check(scout.Act("move 1") && scout.S.taken==0,"spot steam purge");
            var weak = AtValve(0);
            weak.Lead.hp=1;
            Check(weak.HazardLoss(weak.Vent)==0,"vent preview respects last HP");
            Check(weak.Act("move 1") && weak.Lead.hp==1,"nonlethal hazard");
            var battle = AtValve(0);
            battle.S.area="3";
            battle.S.cell=22;
            var husk = battle.Local.Single(e=>e.id=="batch3");
            husk.cell=32;
            husk.waypoint=1;
            Check(battle.Act("turn 1") && battle.Fighting,"husk contact");
            Check(!battle.Upcoming.Contains(battle.Actor.id),"current actor excluded from upcoming turns");
            if (!battle.WindingUp(husk)) Check(battle.Act("defend"),"approach");
            Check(battle.WindingUp(husk) && battle.S.taken==0,"warning before damage");
            Check(battle.Act("defend") && battle.Strikes.Contains(husk.id) && !battle.WindingUp(husk),"sweep resolves");
        }

        internal static void ValidateManifest(Pack pack, JsonSerializerOptions json)
        {
            void Reject(Action<Pack> mutation)
            {
                var copy = JsonSerializer.Deserialize<Pack>(JsonSerializer.Serialize(pack,json),json);
                mutation(copy);
                try { _ = new Catalog(copy); }
                catch (ArgumentException) { return; }
                throw new InvalidOperationException("Invalid manifest accepted");
            }
            Reject(p => p.beasts.Single(b=>b.id=="trustee").phaseAt=200);
            Reject(p => p.products.Single(i=>i.id=="patch").cost=1);
            Reject(p => p.products.Single(i=>i.id=="round").bulkCost=5);
            Reject(p => p.sites.Single(s=>s.id=="lift").charge=-1);
            Reject(p => p.sites.Single(s=>s.id=="Rue").experience=-1);
            Reject(p => p.sites.Single(s=>s.id=="manifold").choices[1].requires="missing");
            Reject(p => p.edges.Single(e=>e.blockedBy=="diverted").blockedBy="missing");
            Reject(p => p.jobs[1].id = p.jobs[0].id);
            Reject(p => p.jobs[0].kit[0] = "unlisted");
            Reject(p => p.areas.Single(x=>x.id=="3").rows[4] = "#...#...#");
            Reject(p => p.sites.Single(x=>x.id=="wash").trap=0);
            Reject(p => p.sites.Single(x=>x.id=="Ada").destination="bad");
            Reject(p => p.areas.Single(x=>x.id=="vault").rows[6]="#######");
        }

        internal static void Run(Catalog data, JsonSerializerOptions json)
        {
            Game Fresh() => Game.Start(data,42,"Test","Medic",new[]{0,0,0,0,0,data.Points,0});
            var g=Fresh();
            Check(g.S.credits==1 && g.S.party.Count==1,"start");
            Check(g.Here.fee>g.S.credits && g.Message.Contains(g.Here.fee+" cr"),"unaffordable invoice");
            g.S.guided=true;
            Check(!g.Act("travel") && g.Act("choose 0") && g.Has("refused"),"billing");
            var opening=JsonSerializer.Serialize(g.S,json);
            Check(JsonSerializer.Deserialize<State>(opening,json).guided,"saved guidance");
            var legacy=new Game(data,JsonSerializer.Deserialize<State>(opening.Replace(",\"guided\":true",""),json));
            Check(!legacy.S.guided && legacy.Has("refused") && legacy.S.journal.Count==1,"legacy opening");
            Check(g.Act("turn 1") && g.S.facing==1 && g.Act("move 3") && g.S.cell==22,"relative strafe");
            Check(g.Act("move 2") && !g.Act("buy patch"),"insufficient funds");
            Check(g.Act("sell patch") && g.Act("sell patch") && g.Act("buy patch"),"trade");
            Check(g.Act("move 3") && g.Act("choose 0") && g.Act("row Ivy"),"recruit");
            var ivy=g.S.party.Last();
            Check(g.Protected(ivy) && g.Act("dismiss Ivy") && g.Act("choose 0") && g.S.party.Last().rear,"reserve");
            g.S.bag.AddRange(new[]{"plate","rifle","optic"});
            int detection=g.Sheet(ivy)["Detection"];
            Check(g.Act("equip Ivy plate") && g.Act("equip Ivy rifle") && g.S.bag.Contains("plate"),"two hand");
            Check(g.Act("equip Ivy optic") && g.Sheet(ivy)["Detection"]==detection+4 &&
                g.Act("remove Ivy optic") && g.Sheet(ivy)["Detection"]==detection,"implant removal");
            g.S.area="1A";
            g.S.cell=22;
            g.S.facing=0;
            var enemy=g.Local.Single(e=>e.id=="batch0");
            enemy.cell=32;
            Check(g.Targets(enemy).SequenceEqual(new[]{g.Lead}),"protected");
            g.S.facing=2;
            Check(g.Targets(enemy).Count()==2,"flank");
            g.S.facing=0;
            Check(!g.Sight(12,33) && !g.Sight(12,62) && g.Sight(12,42),"sight");
            Check(g.Act("turn 1") && g.Fighting && g.Actor==g.Lead,"initiative");
            ivy.hp=0;
            Check(!g.Over && g.Act("medic Ivy") && ivy.hp>0,"revive");
            Check(g.Actor==ivy && !g.Act("move 0") && !g.Act("row lead") && g.Act("row Ivy"),"action owner");
            int ammo=g.S.bag.Count(i=>i=="round");
            Check(g.Act("attack batch0") && g.S.bag.Count(i=>i=="round")==ammo-1,"ammo");
            var state=JsonSerializer.Serialize(g.S,json);
            Check(JsonSerializer.Serialize(JsonSerializer.Deserialize<State>(state,json),json)==state,"round trip");
            g=Fresh();
            g.S.area="1A";
            g.S.cell=22;
            Check(g.Act("turn 1") && g.Fighting,"engage");
            if (Game.Distance(g.S.cell,g.Foes[0].cell)==1) Check(g.Act("move 1"),"withdraw");
            Check(g.Act("move 1") && !g.Fighting,"retreat");
            g=Fresh();
            g.S.area="2A";
            Check(!g.Open(34,44),"locked");
            g.S.cell=34;
            Check(g.Act("choose 0") && g.Open(34,44),"unlocked");
            var a=new Policy(data,15,"nano",false,"campaign");
            var b=new Policy(data,15,"nano",false,"campaign");
            a.Run();
            b.Run();
            Check(a.G.Events.SequenceEqual(b.G.Events) && a.Commands.SequenceEqual(b.Commands),"reproducible");
            Check(g.Act("choose 0"),"gate remains usable");
            DemoChecks.Run(data,json);
            AuditChecks.Run(data,json);
            CheckRoute(data);
            CheckDefeat(data);
            CheckSewer(data,json);
            Console.Error.WriteLine("Focused rules checks passed");
        }
    }
}
