using System;
using System.Linq;

namespace Cyber
{
    internal sealed partial class Policy
    {
        readonly Audit audit;
        Trial Plan => audit.Plan;
        string Style => Plan.Style;
        State S => G.S;

        internal Policy(Catalog data,Audit audit)
        {
            this.audit=audit;
            scope=Plan.Target=="opening"?"encounter":Plan.Target;
            G=Game.Start(data,Plan.Seed,"Ash",Plan.Job,Plan.Points(data.Points));
        }

        // Itineraries follow the field guide. Optional puzzle solutions use the local signs.
        string Roster => Plan.Party switch
        {
            "solo" => "",
            "crew" => "Ivy Hex Sol",
            "reverse" => "Hex Ivy Sol",
            "early" => "Hex Ivy",
            "late" => "SolCity Rue Ada",
            "auto" => Style switch
            {
                "tank" => "Ivy Hex Sol",
                "nano" => "Hex Ivy Rue",
                "aggressive" => "Hex Sol Rue",
                "inexperienced" => "Ivy Sol",
                _ => Plan.Job switch
                {
                    "Fighter" => "Ivy Hex Rue",
                    "Medic" => "Hex Sol Rue",
                    "Tech" => "Ivy Sol Rue",
                    _ => "Ivy Hex Sol"
                }
            },
            _ => Plan.Party
        };

        void Tour()
        {
            Do("choose 0");
            Walk("NN");
            Do("choose 0");
            var crew=Roster.Split(' ');
            foreach (string recruit in crew)
            {
                if (recruit=="Ivy") { Walk("W"); Do("choose 0"); Walk("E"); }
                if (recruit=="Hex") { Walk("EEEN"); Do("choose 0"); Walk("SWWW"); }
            }
            if (scope!="encounter" && Style is "tank" or "nano" or "aggressive")
            {
                Walk("NNE");
                if (G.Best("Tech")>=3) Do("choose 0");
                if (G.Best("Strength")>=3) Do("choose 1");
                Walk("WSSE");
                if (S.bag.Contains("wage")) Do("sell wage");
                if (Style=="tank") Buy("vest");
                if (Style=="aggressive" && S.credits>=G.Data.Items["rifle"].cost-G.Data.Items["plate"].cost/2 &&
                    S.bag.Contains("plate"))
                {
                    Do("sell plate");
                    Buy("rifle");
                }
                Walk("W");
                if (Style=="nano") { Walk("WS"); Buy("jack"); Walk("NE"); }
            }
            Walk("NNN");
            Do("travel");
            if (Plan.Route=="rooms")
            {
                Walk("E");
                Do("choose 1");
                Walk("EE");
                Do("choose 0");
                Install("waiver",S.party.FirstOrDefault(m=>G.Weapon(m)?.ammo!=true));
                Walk("WWW");
            }
            Walk("NNNEENN");
            if (G.Over || scope=="encounter") return;
            Do("travel");
            if (Plan.Route=="east")
            {
                Walk("NNEE");
                Do(G.Best("Tech")>=4?"choose 1":G.Best("Strength")>=4?"choose 2":"choose 0");
                Walk("NNWWNN");
            }
            else WestWalk();
            Do("travel");
            Walk("NNNEE");
            Do(crew.Contains("Sol")?"choose 0":"choose 1");
            Walk("EEESSS");
            Do("travel");
            if (Plan.Route is "crew" or "rooms") CrewWalk();
            else
            {
                Walk("NNWW");
                if (Plan.Route=="release") Do("choose 0");
                Walk("NNEENN");
            }
            Do("travel");
            Walk("NNNWWNN");
            Do("travel");
            if (scope!="demo" || !G.RescueCheckpoint) return;
            Do("continue");
            if (crew.Contains("SolCity")) { Walk("W"); Do("choose 0"); Walk("E"); }
            Walk("SS");
            if (Style=="aggressive" && S.credits>=G.Data.Items["rail"].cost) Do("subscribe rail");
            if (!G.Has("rail"))
            {
                Walk("WWW");
                if (Style is "tank" or "cautious" or "balanced" or "nano") Refit();
                Walk("WNN");
            }
            Do("travel");
            Walk("N");
            if (S.cell==25) Walk("WWW");
            if (crew.Contains("Rue")) { Walk("W"); Do("choose 0"); Walk("E"); }
            if (crew.Contains("Ada")) { Walk("EEE"); Do("choose 0"); Walk("WWW"); }
            Walk("NNEEE");
            if (G.Over) return;
            Do(Ready("Tech")?"choose 1":Ready("Medic")?"choose 2":"choose 0");
            Walk("NW");
            if (G.Over) return;
            if (Style=="aggressive" && !S.party.Any(m=>m.gear.Contains("rifle"))) Buy("rifle");
            if (Style=="nano") Buy("cell");
            if (Style!="budget" && S.party.Any(m=>G.Weapon(m)?.ammo==true) && S.bag.Count(x=>x=="round")<6)
                Buy("round",true);
            Walk("NWW");
            Do("travel");
            Walk("NNW");
            if (G.Over) return;
            Do(Ready("Fighter")?"choose 1":Ready("Caster")?"choose 2":"choose 0");
            while (G.Fighting && !G.Over) Fight();
            if (Plan.Route=="rooms")
            {
                Walk("EEEEE");
                Do("choose 2");
                Walk("EE");
                Do("choose 0");
                Install("buffer",G.Lead);
                Walk("WWWNNWWN");
            }
            else Walk("NNEEN");
            Do("choose 0");
            Walk("SEESSSS");
            Do("travel");
            if (G.Over) return;
            Help();
            Do("choose 0");
        }

        bool Ready(string job) => S.party.Any(m=>m.job==job && m.hp>0);

        void Refit()
        {
            Walk("SSE");
            if (Style=="balanced" && S.party.Any(m=>G.Weapon(m)?.ammo==true)) Buy("round",true);
            Walk("WWS");
            if (Style=="cautious")
            {
                if (S.credits>=G.Data.Items["plus"].cost && S.party.Any(m=>m.hp>0 && m.hp<G.Sheet(m)["Health"]))
                    Do("subscribe plus");
                foreach (var m in S.party)
                    if (m.hp>0 && m.hp<G.Sheet(m)["Health"] && S.credits>=G.Deductible) Do("clinic "+m.id);
                Buy("shock");
            }
            if (Style=="tank") { Buy("lung"); Buy("mesh"); }
            if (Style=="nano") Buy("cell");
            Walk("NENN");
        }

        void Buy(string id,bool bulk=false)
        {
            var p=G.Data.Items[id];
            if (S.credits<(bulk?p.bulkCost:p.cost)) { audit.ShortFunds++; return; }
            var who=id switch
            {
                "rifle" => S.party.FirstOrDefault(m=>G.Weapon(m)?.ammo==true)??G.Lead,
                "vest" => S.party.FirstOrDefault(m=>!m.gear.Contains(id)),
                _ => G.Lead
            };
            if (who==null) return;
            Do((bulk?"bulk ":"buy ")+id);
            if (p.kind is "Gear" or "Implant") Install(id,who);
        }

        void Install(string id,Member m)
        {
            if (!G.Over && m!=null && S.bag.Contains(id) && !m.gear.Contains(id)) Do($"equip {m.id} {id}");
        }

        void Help()
        {
            if (Style is "budget" or "inexperienced") return;
            foreach (var m in S.party)
                if (m.hp>0 && G.AtErrand(m) && S.credits>=G.Data.Sites[m.id].fee) Do("favor "+m.id);
        }

        /// <summary>Take visible supplies, spend earned points and reset the requested rows between contacts.</summary>
        void Prepare()
        {
            if ((G.Here?.kind=="cache" && S.area!="city") || G.Here?.id is "vaultAid" or "cold")
            {
                foreach (var c in G.Here.choices.Select((choice,index)=>(choice,index)))
                {
                    if (G.Has(G.Here.id+"/"+c.index) || Style=="inexperienced" && c.index>0) continue;
                    if (!string.IsNullOrEmpty(c.choice.check) && G.Best(c.choice.check)<c.choice.threshold) continue;
                    Do("choose "+c.index);
                }
                Install("optic",G.Lead);
            }
            if (Style=="tank") Install("plate",S.party.FirstOrDefault(m=>!m.gear.Contains("plate")));
            if (Style=="cautious" && S.area=="2A")
            {
                if (!G.MapAvailable && S.credits>=G.Data.Items["where"].cost) Do("subscribe where");
                if (S.party.Count>1 && !G.Has("recall") && S.credits>=G.Data.Items["recall"].cost) Do("subscribe recall");
            }
            Help();
            foreach (var m in S.party)
            {
                Improve(m);
                if (m.hp==0 && S.bag.Contains("shock")) Do($"use {m.id} shock");
                if (m.hp==0) continue;
                if (m.hp<=G.Sheet(m)["Health"]-(Style=="cautious"?14:22) && S.bag.Contains("patch"))
                    Do($"use {m.id} patch");
                if (m.nano<4 && S.bag.Contains("cell") && Style!="inexperienced") Do($"use {m.id} cell");
            }
            var front=S.party.Where(m=>m.hp>0).OrderByDescending(m=>m.job=="Fighter")
                .ThenByDescending(m=>G.Weapon(m)?.ammo!=true).Take(Plan.Front).ToArray();
            foreach (var m in S.party)
                if (m.hp>0 && m.rear==front.Contains(m)) Do("row "+m.id);
        }

        void Improve(Member m)
        {
            if (m.points==0 && m.skills==0) return;
            bool gun=G.Weapon(m)?.ammo==true;
            string stat=Style switch
            {
                "tank" or "cautious" => "Vitality",
                "nano" => "Tech",
                "inexperienced" => "Strength",
                _ => gun?"Reflexes":m.job=="Caster"?"Tech":"Strength"
            };
            while (m.points>0) Do($"raise {m.id} {stat}");
            string order=Style switch
            {
                "tank" => "Brawl Bunker Triage Stamina Circuit Firewall Optics Quickdraw",
                "nano" => "Circuit Cache Triage Dodge Brawl Bunker Optics Quickdraw",
                "cautious" => "Triage Dodge Brawl Bunker Circuit Firewall Optics Refit",
                "inexperienced" => "Brawl Optics Circuit Triage",
                _ => gun?"Optics Refit Triage Dodge Circuit Cache Brawl Ram":
                    m.job=="Caster"?"Circuit Cache Brawl Ram Triage Stamina Optics Quickdraw":
                    "Brawl Ram Triage Stamina Circuit Firewall Optics Quickdraw"
            };
            foreach (string id in order.Split(' '))
                if (G.CanTrain(m,id)) Do($"train {m.id} {id}");
        }
    }
}
