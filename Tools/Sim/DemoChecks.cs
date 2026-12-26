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
            var line=Phrase.F("{0} hit {1} for {2}.","Ash","Trial host",7);
            Check(line.Render(k=>k=="Trial host"?"Cible":k.Contains("{0}")?"{1} -{2} ({0})":k)=="Cible -7 (Ash)","localized substitutions");
            Check(line.Render()=="Ash hit Trial host for 7.","English event");
            Check(Phrase.Compatible("{0} -{1}","{1} / {0}") && !Phrase.Compatible("{0}","{1}") &&
                !Phrase.Compatible("{0}","{0}{") && !Phrase.Compatible("{0}","lost"),"placeholder safety");
            var pair=Fresh(data);
            pair.S.cell=31;
            Check(pair.Act("choose 0") && pair.ExchangeFor(pair.S.party.Last()).Empty,"no absent speaker");
            var ivy=pair.S.party.Last();
            var partner=data.Sites[data.Sites[ivy.id].partner];
            pair.S.cell=partner.cell;
            Check(pair.Act("choose 0") && pair.ExchangeFor(ivy).Render()==data.Sites[ivy.id].exchange,"before rescue");
            pair.S.flags.Add("rescued");
            Check(pair.Reflecting(ivy) && pair.ExchangeFor(ivy).Render()==data.Sites[ivy.id].response,"rescue reaction");
            pair.S.party.Last().hp=0;
            Check(pair.ExchangeFor(ivy).Empty,"no downed speaker");
            var printer=Fresh(data);
            printer.S.area=data.Sites["Sol"].area;
            printer.S.cell=data.Sites["Sol"].cell;
            Check(printer.Act("choose 1") && !printer.Act("choose 0") && printer.S.party.Count==1,"Sol left the cage");
            printer.S.area="city";
            printer.S.cell=data.Sites["SolCity"].cell;
            Check(printer.Act("choose 0") && printer.S.party.Last().id=="Sol","meet Sol under the tracks");
            printer.S.success=true;
            Check(printer.RescueCheckpoint && printer.Act("continue") && !printer.RescueCheckpoint &&
                !printer.Act("continue"),"resume rescue only once");
            printer.S.success=true;
            printer.S.flags.Add("broadcast");
            Check(!printer.RescueCheckpoint && !printer.Act("continue"),"final result is not a rescue checkpoint");
            Benefits(data);
            Supplies(data);
            GroupClaims(data);
            Landing(data);
            Battle(data);
            Tactics(data);
            Phases(data);
            Rooms(data,json);
            Pumps(data,json);
            TimeClock(data,json);
            Impacts(data);
            Recovery(data,json);
            Crew(data,json);
            var g=Fresh(data);
            g.S.cell=55;
            g.S.flags.Add("rail");
            Check(!g.Act("travel"),"rail requires rescue");
            g.S.flags.Remove("rail");
            g.S.flags.Add("rescued");
            Check(!g.Act("travel"),"rail requires pass");
            g.S.credits=10;
            Check(g.Act("subscribe rail") && g.Act("travel") && g.S.area=="mile" && g.Act("travel"),"return ticket");
            Check(g.S.fares==10 && g.S.OpeningBalance==10,"rail statement");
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
            Check(g.S.coverage==11 && g.S.care==2 && g.S.OpeningBalance==13,"care statement");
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
            int attempts=40;
            while (g.Has("recall") && !g.Over && --attempts>=0) Check(g.Act("defend"),"defend until recall");
            Check(!g.Has("recall") && g.S.party.Last().hp>0 && g.S.downs==1,"one claim");
        }

        static void Supplies(Catalog data)
        {
            var fighter=Fresh(data);
            int threshold=fighter.Sheet(fighter.Lead)["Health"]/3;
            fighter.Lead.hp=threshold+1;
            Check(fighter.S.SupplyHint(data,fighter.Lead)==null,"no early patch cue");
            fighter.Lead.hp=threshold;
            fighter.Lead.nano=1;
            Check(fighter.S.SupplyHint(data,fighter.Lead)=="patch" && fighter.Act("use lead patch") &&
                fighter.S.SupplyHint(data,fighter.Lead)=="cell" && fighter.Act("use lead cell") &&
                fighter.S.SupplyHint(data,fighter.Lead)==null,"treatment before recharge");
            fighter.S.bag.Add("rifle");
            var worn=fighter.Lead.gear;
            var swap=worn.Except(fighter.Replaced(fighter.Lead,data.Items["rifle"])).Append("rifle");
            var preview=new Stats(data,fighter.Lead,gear:swap);
            Check(worn.Contains("plate") && worn.Contains("bar") && preview.Weapon.id=="rifle" &&
                preview["Defense"]==fighter.Sheet(fighter.Lead)["Defense"]-1,"preview shield loss");
            Check(fighter.Act("equip lead rifle"),"equip rifle");
            var equipped=fighter.Sheet(fighter.Lead);
            Check(preview.Values.All(v=>equipped[v.Key]==v.Value) &&
                fighter.S.bag.Contains("plate") && fighter.S.bag.Contains("bar"),"preview matches swap");
            var g=Fresh(data,"Medic");
            int ranged=g.Sheet(g.Lead)["Ranged"];
            Check(g.Act("remove lead glove") && g.Sheet(g.Lead)["Ranged"]==ranged-5 &&
                g.Act("equip lead glove") && g.Sheet(g.Lead)["Ranged"]==ranged,"stabilizer");
            int Rounds() => g.S.bag.Count(item=>item=="round");
            int start=Rounds();
            g.S.cell=33;
            Check(!g.Act("bulk round") && g.S.credits==1 && Rounds()==start,"no credit");
            g.S.credits=9;
            Check(!g.Act("bulk rifle") && g.Act("bulk round") && g.S.credits==0 && Rounds()==start+6,"discount");
            Check(g.Act("sell round") && g.S.credits==1 && Rounds()==start+5,"single resale");
            Check(g.S.sales==1 && g.S.purchases==9 && g.S.OpeningBalance==9,"trade statement");
            g.S.cell=21;
            g.S.credits=9;
            Check(!g.Act("bulk round") && g.S.credits==9 && Rounds()==start+5,"not stocked");
            g.S.credits=60;
            Check(g.Act("buy lung") && g.Act("buy lung") && g.Act("equip lead lung") && g.Act("clinic lead"),
                "fit and treat the implanted Medic");
            int full=g.Lead.hp;
            Check(g.Act("equip lead lung") && g.Lead.hp==full && g.S.bag.Count(id=>id=="lung")==1,
                "same implant swap preserves treatment");
            Check(g.Act("remove lead lung") && g.Lead.hp==g.Sheet(g.Lead)["Health"] && g.Lead.hp<full,
                "removing an implant still caps health");
            g.S.cell=33;
            g.S.bag.AddRange(Enumerable.Repeat("patch",g.Capacity));
            g.S.credits=50;
            int weight=g.Weight;
            Check(weight>g.Capacity && !g.Act("buy rifle") && g.Act("bulk round") && g.Act("buy round") &&
                g.S.credits==39 && Rounds()==start+12 && g.Weight==weight,"weightless refill with excess salvage");
        }

        static void Landing(Catalog data)
        {
            var g=Fresh(data,"Caster");
            g.S.cell=31;
            Check(g.Act("choose 0"),"recruit for lift");
            var ivy=g.S.party.Last();
            g.S.area="2B";
            g.S.cell=77;
            g.Lead.nano=20;
            ivy.nano=0;
            Check(g.Act("travel") && ivy.nano==6 && g.Lead.nano==20,"split charge without draining");
            g.S.area="2B";
            g.S.cell=77;
            g.Lead.nano=ivy.nano=ivy.hp=0;
            Check(g.Act("travel") && ivy.hp==0 && ivy.nano==0 && g.Lead.nano==12,"living members only");
            ivy.xp=data.Jobs[ivy.job].step-1;
            g.S.cell=27;
            Check(g.Act("turn 1") && g.Fighting,"start OR-9");
            g.Foes.Single(e=>e.id=="sponsor").hp=1;
            Check(g.Act("cast spark sponsor") && ivy.level==2 && ivy.hp==0,"XP cannot revive");
        }

        static void Impacts(Catalog data)
        {
            // Both streams roll a critical first. The second one fails the accuracy check.
            foreach (uint stream in new uint[]{18,167})
            {
                var game=Fresh(data,"Tech");
                game.S.area="1A";
                game.S.cell=32;
                Check(game.Act("turn 1"),"gun contact");
                game.S.combat=stream;
                Check(game.Act("attack batch0"),"gun shot");
                var shot=game.Impacts.First();
                Check(stream==18 ? shot.critical && shot.amount>0 : !shot.critical && shot.amount==0,"crit or miss");
            }
            foreach (var job in new[]{"Tech","Caster","Fighter"})
            {
                var g=Fresh(data,job);
                g.S.area="1A";
                g.S.cell=32;
                Check(g.Act("turn 1") && g.Fighting,"engage "+job);
                var foe=g.Foes.First();
                int cell=foe.cell, hp=foe.hp, taken=g.S.taken;
                Check(g.Act((job=="Tech"?"attack ":"ability ")+foe.id),"impact "+job);
                var hit=g.Impacts.First();
                Check(hit.cell==cell && hit.amount==hp-foe.hp && hit.source==
                    (job=="Tech"?"gun":job=="Caster"?"nano":"bar"),"resolved hit "+job);
                Check(g.Impacts.Where(c=>c.victim!=null).Sum(c=>c.amount)==g.S.taken-taken,"incoming damage");
                Check(!g.Act("invalid") && g.Impacts.Count==0,"discard old feedback");
            }
        }

        static void Recovery(Catalog data,JsonSerializerOptions json)
        {
            Game Reload(Game game) => new(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(game.S,json),json));
            var g=Fresh(data,"Caster");
            g.S.area="1B";
            g.S.cell=27;
            Check(g.Act("turn 1") && g.Foes.Count==2,"recovery encounter");
            foreach (var foe in g.Foes) foe.hp=1;
            Check(g.Act("cast spark sponsor") && g.Impacts.First().source=="spark","burn impact");
            Check(!g.Act("collect") && g.Fighting,"no looting under fire");
            Check(g.Act("ability batch7") && !g.Fighting,"finish encounter");
            var receipt=g.Receipt();
            Check(receipt.Sources.Count==2 && receipt.Gross==30 && receipt.Fees==2 && receipt.Rounds==3,"combined receipt");
            Check(g.S.credits==1 && g.Lead.xp==receipt.Experience && !g.S.bag.Contains("round"),"only XP immediate");
            g=Reload(g);
            g.S.area="vault";
            g.S.cell=37;
            Check(data.Areas[g.S.area].Walk(g.S.cell) && g.S.enemies.Any(e=>e.unclaimed && e.cell==g.S.cell)
                && !g.Act("collect"),"different map");
            g.S.area="1B";
            g.S.cell=26;
            Check(!g.Act("collect"),"no line of sight");
            g.S.cell=37;
            Check(g.Act("collect") && g.S.credits==29 && g.S.bag.Count(id=>id=="round")==3,"claim after load");
            Check(g.S.OpeningBalance==1 && g.S.withheld==2 && g.S.salvage==30,"gross salvage");
            g=Reload(g);
            Check(!g.Act("collect") && g.S.credits==29 && g.Lead.xp==receipt.Experience,"no double payment");
            var old=JsonSerializer.Serialize(g.S,json).Replace(",\"unclaimed\":false","");
            Check(!new Game(data,JsonSerializer.Deserialize<State>(old,json)).Act("collect"),"legacy payouts stay paid");
        }

        static void Rooms(Catalog data,JsonSerializerOptions json)
        {
            foreach (var (area,start,answer,bypass,gift) in new[]{("1A",13,1,2,"waiver"),("vault",36,2,3,"buffer")})
            {
                var g=Fresh(data,"Medic");
                g.S.area=area;
                g.S.cell=start;
                Check(!g.Open(start,start+1) && g.Act("choose 0") && !g.Open(start,start+1),"incorrect code");
                Check(g.Act("choose "+bypass) && g.S.journal.Last().failed,"failed bypass");
                Check(g.Act("choose "+answer) && g.Open(start,start+1),"solve");
                g=new Game(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(g.S,json),json));
                Check(g.S.journal.Count==3 && g.Open(start,start+1),"journal and door persistence");
                Check(g.Act("move 1") && g.Fighting,"optional ambush");
                while (g.Fighting && !g.Over && g.S.turns<40) Check(g.Act("attack "+g.Foes[0].id),"optional fight");
                Check(!g.Over && g.Act("move 1") && g.Act("choose 0") && g.Act("choose 0") &&
                    g.S.bag.Count(id=>id==gift)==1 && g.Act("equip lead "+gift),"unique equipment");
                var alt=Fresh(data,area=="1A"?"Fighter":"Tech");
                alt.S.area=area;
                alt.S.cell=start;
                Check(alt.Act("choose "+bypass) && alt.Open(start,start+1),"attribute bypass");
            }
        }

        static void Pumps(Catalog data,JsonSerializerOptions json)
        {
            var g=Fresh(data);
            g.S.area="2A";
            g.S.cell=31;
            Check(!g.Open(31,41) && !g.Open(51,41) && !g.Act("move 0"),"sealed west walk");
            Check(g.Act("choose 1") && g.S.journal.Last().failed && !g.Has("diverted"),"primer required");
            Check(g.Act("choose 3") && g.S.journal.Last().failed && !g.Has("diverted"),"override check");
            g.S.cell=11;
            Check(g.Act("choose 0") && g.Has("primed"),"prime");
            g=new Game(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(g.S,json),json));
            g.S.cell=31;
            Check(g.Act("choose 0") && g.Act("choose 2") && !g.Open(31,41),"retry wrong flows");
            Check(g.Act("choose 1") && !g.Act("choose 1") && g.Open(31,41) && g.Open(51,41) && !g.Open(34,44),"independent bypass");
            var tech=Fresh(data,"Tech");
            tech.S.area="2A";
            tech.S.cell=31;
            Check(tech.Act("choose 3") && !tech.Has("primed") && tech.Open(31,41),"override primer");
            g.S.area="2B";
            g.S.cell=35;
            Check(!g.Act("move 0") && !g.Sight(45,35) && g.Open(35,25),"flooded return");
            Check(g.Act("choose 0") && g.S.credits==1 && g.Act("move 0"),"free emergency release");
            g=new Game(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(g.S,json),json));
            Check(g.Open(45,35) && g.Has("purged") && g.Has("diverted"),"release survives reload");
        }

        static void TimeClock(Catalog data,JsonSerializerOptions json)
        {
            var g=Fresh(data);
            g.S.area="2B";
            g.S.cell=35;
            Check(g.Open(35,45) && g.Act("choose 0") && !g.Has("purged"),"legacy return stays open");
            g.S.cell=33;
            Check(g.Act("choose 0") && g.Act("choose 1") && !g.Sight(31,33) && !g.Act("move 3"),"unpaid shift");
            Check(g.Act("choose 2") && g.Act("move 3") && g.Fighting && g.Foes.Single().id=="foreman","clock ambush");
            while (g.Fighting && !g.Over && g.S.turns<40) Check(g.Act("attack foreman"),"guard fight");
            Check(g.Act("move 3") && g.Act("choose 0") && g.S.bag.Contains("treads"),"locker reward");
            g=new Game(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(g.S,json),json));
            int reflex=g.Sheet(g.Lead)["Reflexes"];
            Check(g.Act("choose 0") && g.S.bag.Count(id=>id=="treads")==1 && g.Act("equip lead treads") &&
                g.Sheet(g.Lead)["Reflexes"]==reflex+2 && g.Open(32,33),"persistent unique reward");
        }

        static void Tactics(Catalog data)
        {
            Game Charge(bool clerk)
            {
                var g=Fresh(data);
                g.S.area=clerk?"mile":"2B";
                g.S.cell=clerk?41:32;
                g.S.flags.Add("clocked");
                foreach (var e in g.Local)
                {
                    if (e.id==(clerk?"collector":"foreman")) e.revealed=true;
                    else e.hp=0;
                }
                Check(g.Act("turn 1") && g.Fighting,"tactic contact");
                if (!g.WindingUp(g.Foes.Single())) Check(g.Act("turn 1"),"charge");
                Check(g.WindingUp(g.Foes.Single()),"tactic telegraph");
                g.S.combat=11;
                return g;
            }

            var push=Charge(false);
            Check(push.Act("turn 1") && push.Lead.rear,"exposed front pushed");
            var guard=Charge(false);
            Check(guard.Act("defend") && !guard.Lead.rear,"cover holds row");
            var jam=Charge(true);
            int aim=jam.Sheet(jam.Lead)["Accuracy"];
            Check(jam.Act("turn 1") && jam.Sheet(jam.Lead)["Accuracy"]==aim-35,"sights jammed");
            Check(jam.Act("defend") && jam.Sheet(jam.Lead)["Accuracy"]==aim,"reset sights");
            var block=Charge(true);
            Check(block.Act("defend") && block.Sheet(block.Lead)["Accuracy"]==aim,"prevent jam");
            var duel=Charge(false);
            var foe=duel.Foes.Single();
            foe.hp=60;
            Check(duel.Act("ability foreman") && duel.Braced(foe) && !duel.Strikes.Any(),"interrupt");
            Check(duel.Act("ability foreman") && !duel.Braced(foe) && duel.Strikes.Contains(foe.id),"follow-up strike");
        }

        /// <summary>Exercise the same damage projection as Inspect across the round boundary.</summary>
        static void GroupClaims(Catalog data)
        {
            var g=Fresh(data,"Tech");
            g.S.cell=45;
            Check(g.Act("choose 0"),"recruit Hex");
            g.S.cell=31;
            Check(g.Act("choose 0"),"recruit Ivy");
            g.S.area="1B";
            g.S.cell=27;
            Check(g.Act("turn 1") && g.Actor==g.Lead,"group contact");
            var boss=g.Boss;
            var aide=g.Foes.Single(e=>e!=boss);
            Check(g.GroupCoverage(boss) && !g.GroupCoverage(aide) && !g.RepeatClaim(boss),"group eligibility");
            g.S.combat=167;
            Check(g.Act("attack batch7") && g.Impacts.First().amount==0 && !g.RepeatClaim(boss),"miss files no claim");
            Check(g.Act("cast spark batch7") && g.Impacts.First().amount==6 && g.RepeatClaim(boss),"first hit with aide");
            Check(g.Resolved(boss,12)==4 && g.Resolved(boss,1)==1 && g.Resolved(aide,12)==12,"no double discount");
            int preview=g.Resolved(boss,g.Sheet(g.Actor)["Ranged"]-g.Armor(boss));
            g.S.combat=1;
            Check(g.Act("attack batch7") && g.Impacts.First().amount==preview && !g.RepeatClaim(boss),
                "repeat preview matches and resets next round");
            Check(g.Act("cast spark batch7") && g.RepeatClaim(boss),"next round first hit");
            g.S.party.Last().hp=0;
            Check(!g.GroupCoverage(boss) && g.Resolved(boss,12)==6,"two survivors keep normal damage");
        }

        static void Phases(Catalog data)
        {
            var solo=Fresh(data);
            solo.S.area="1B";
            solo.S.cell=27;
            solo.Local.Single(e=>e.id=="sponsor").hp=0;
            Check(solo.Act("turn 1") && solo.WindingUp(solo.Boss),"book front row");
            Check(solo.Act("row "+solo.Lead.id) && solo.Strikes.Any() && !solo.Impacts.Any() &&
                solo.Events.Last().Contains("Operating table empty"),"evacuate scheduled row");
            var duo=Fresh(data);
            duo.S.cell=31;
            Check(duo.Act("choose 0") && duo.Act("row Ivy"),"two occupied rows");
            duo.S.area="1B";
            duo.S.cell=27;
            duo.Local.Single(e=>e.id=="sponsor").hp=0;
            var unit=duo.Local.Single();
            unit.hp=duo.Type(unit).phaseAt;
            Check(duo.Act("turn 1") && duo.WindingUp(unit) && duo.Act("defend") && duo.Act("defend") &&
                duo.Impacts.Count(hit=>hit.victim!=null)==2,"both rows receive mass admission");
            foreach (var area in new[]{"1B","vault"})
            {
                var g=Fresh(data,"Caster");
                g.S.area=area;
                g.S.cell=area=="1B"?27:52;
                foreach (var other in g.Local.Where(x=>g.Type(x).phaseAt==0)) other.hp=0;
                Check(g.Act("turn 1") && g.Boss!=null && g.WindingUp(g.Boss),"boss introduction");
                var foe=g.Boss;
                var b=g.Type(foe);
                Check(g.Events.Any(line=>line.Contains(b.intro)),"broadcast");
                foe.hp=b.phaseAt+1;
                Check(g.Act("ability "+foe.id) && g.InFinalPhase(foe) && !g.Strikes.Any()
                    && g.WindingUp(foe) && g.Events.Any(line=>line.Contains(b.warning)),"fresh phase warning");
                Check(area=="1B"?g.Armor(foe)==0:g.Resistance(foe)==0,"phase vulnerability");
                int energy=g.Lead.nano, health=foe.hp;
                g.S.combat=18;
                Check(g.Act("defend") && g.Strikes.Contains(foe.id) && g.Lead.nano==energy+2-b.drain,"phase sweep");
                Check(foe.hp==Math.Min(b.phaseAt,health+2*b.drain),"repairs capped at seizure threshold");
                if (b.drain==0) continue;
                g.Lead.nano=0;
                health=foe.hp;
                g.S.combat=18;
                Check(g.Act("turn 1") && g.Act("turn 1") && foe.hp==health && g.Events.Any(line=>line.Contains("Repairs denied")),"deny seizure");
            }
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
                !g.Strikes.Contains(boss.id),"interrupt");
            Check(!g.Act("ability batch7"),"override lockout");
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
                if (m.id=="Ada" || m.id=="Rue")
                    Check(m.level==3 && m.points==2 && m.skills==2 && m.hp==g.Sheet(m)["Health"],"experienced recruit");
                var end=data.Sites[site.destination];
                g.S.area=end.area;
                g.S.cell=end.cell;
                string cmd="favor "+site.id;
                g.S.credits=site.fee-1;
                int billed=g.S.favors;
                Check(!g.Act(cmd) && g.S.favors==billed && g.Pending(m),"cannot afford favor");
                g.S.credits++;
                Check(g.Act(cmd) && g.S.credits==0 && g.S.favors==billed+site.fee && m.learned.Contains(site.perk),"favor "+site.id);
                g.S.credits=site.fee;
                Check(!g.Act(cmd) && g.S.credits==site.fee && g.S.favors==billed+site.fee,"repeat favor "+site.id);
                Check(g.Act("dismiss "+m.id),"dismiss");
                g=new Game(data,JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(g.S,json),json));
                g.S.area=site.area;
                g.S.cell=site.cell;
                if (m.id=="Sol") {g.S.area="city"; g.S.cell=74;}
                Check(g.Act("choose 0") && !g.Pending(g.S.party.Last()) && g.S.party.Last().xp==m.xp &&
                    g.S.party.Last().points==m.points && g.Act("dismiss "+m.id),"saved favor and joining XP");
                Check(g.S.favors==billed+site.fee,"saved statement");
            }
        }
    }
}
