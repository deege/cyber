using System;
using System.Linq;
using System.Text.Json;

namespace Cyber
{
    /// <summary>Exercise the demo's permanent choices and the combat-only effects independently of the policies.</summary>
    internal static class DemoChecks
    {
        static void Check(bool pass,string name)
        {
            if (!pass) throw new Exception(name);
        }

        static Game Fresh(Catalog data,string job="Fighter") =>
            Game.Start(data,1,"Ash",job,new[]{0,0,data.Points,0,0,0,0});

        internal static void Run(Catalog data,JsonSerializerOptions json)
        {
            Benefits(data);
            Battle(data);
            Crew(data,json);
            var g=Fresh(data);
            g.S.cell=55;
            Check(!g.Act("travel"),"rail requires rescue");
            g.S.flags.Add("rescued");
            Check(!g.Act("travel"),"rail requires pass");
            g.S.credits=10;
            Check(g.Act("subscribe rail") && g.Act("travel") && g.S.area=="mile" && g.Act("travel"),"return ticket");
            g.S.cell=71;
            Check(g.S.credits==0 && g.Act("travel") && g.S.cell==12,"free crossing");
            g.S.cell=62;
            Check(!g.Act("travel"),"power lock");
            g.S.cell=45;
            Check(!g.Act("choose 1") && !g.Has("power") && g.Act("choose 0"),"job check");
            g.S.cell=62;
            Check(g.Act("travel") && !g.Open(31,41) && !g.Open(35,45),"archive locked");
            g.S.cell=15;
            Check(!g.Act("travel"),"proof required");
        }

        static void Benefits(Catalog data)
        {
            var g=Fresh(data);
            g.S.area="2A";
            Check(!g.MapAvailable && !g.Act("subscribe where"),"map trial");
            g.S.credits=13;
            Check(g.Act("subscribe where") && g.MapAvailable && !g.Act("subscribe where"),"map receipt");
            g.S.area="city";
            g.S.cell=21;
            g.Lead.hp=3;
            Check(!g.Act("clinic lead") && g.Act("subscribe plus") && g.Act("clinic lead") &&
                g.S.credits==0 && g.Lead.hp==g.Sheet(g.Lead)["Health"],"deductible");
            var v1=data.Items["spark"];
            var v3=data.Items["spark3"];
            Check(v1.cost==v3.cost && g.NanoDamage(g.Lead,v3)==g.NanoDamage(g.Lead,v1)*8/10,"shrinkflation");
            g.S.credits=8;
            g.S.cell=31;
            Check(g.Act("choose 0") && g.Act("subscribe recall"),"cover crew");
            g.S.party.Last().hp=1;
            g.S.area="1A";
            g.S.cell=22;
            g.Lead.rear=true;
            Check(g.Act("turn 1") && g.Act("turn -1"),"face north");
            while (g.S.turns<40 && g.Has("recall") && !g.Over) g.Act("defend");
            Check(!g.Has("recall") && g.S.party.Last().hp>0 && g.S.downs==1,"one claim");
        }

        static void Battle(Catalog data)
        {
            var g=Fresh(data,"Tech");
            g.S.area="1B";
            g.S.cell=27;
            Check(g.Act("turn 1") && g.Foes.Count==2,"paired encounter");
            var boss=g.Foes.Single(e=>e.id=="batch7");
            var aide=g.Foes.Single(e=>e.id=="sponsor");
            Check(g.Shielded(boss) && !g.Shielded(aide) && g.WindingUp(boss),"shield and windup");
            int hp=boss.hp;
            Check(g.Act("ability batch7") && hp-boss.hp==5 && !g.CanOverride(boss) &&
                !g.Act("ability batch7") && !g.Strikes.Contains(boss.id),"interrupt with lockout");
            g=Fresh(data);
            g.S.area="3";
            g.S.cell=22;
            Check(g.Act("turn 1") && g.Act("vent") && !g.Act("vent") && g.S.seen.Contains("3/45"),"single purge");
        }

        static void Crew(Catalog data,JsonSerializerOptions json)
        {
            var g=Fresh(data);
            g.Lead.skills=3;
            Check(!g.Act("train lead Ram") && g.Act("train lead Brawl") && g.Act("train lead Ram")
                && !g.Act("train lead Bunker") && g.Lead.skills==1,"branch exclusivity");
            foreach (var site in data.Sites.Values.Where(s=>!string.IsNullOrEmpty(s.destination)))
            {
                g.S.area=site.area;
                g.S.cell=site.cell;
                Check(g.Act("choose 0"),"join "+site.id);
                var m=g.S.party.Last();
                var end=data.Sites[site.destination];
                g.S.area=end.area;
                g.S.cell=end.cell;
                string cmd="favor "+site.id;
                Check(g.Act(cmd) && !g.Act(cmd) && m.learned.Contains(site.perk),"favor "+site.id);
                Check(g.Act("dismiss "+m.id),"dismiss");
                g=new Game(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(g.S,json),json));
                g.S.area=site.area;
                g.S.cell=site.cell;
                if (m.id=="Sol") {g.S.area="city"; g.S.cell=74;}
                Check(g.Act("choose 0") && !g.Pending(g.S.party.Last()) && g.Act("dismiss "+m.id),"saved favor");
            }
        }
    }
}
