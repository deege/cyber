using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Cyber
{
    /// <summary>All factors are chosen before play. Vary one column to run a paired comparison.</summary>
    internal record Trial(int Seed,string Job,string Style,string Build,string Party,int Front,string Route,string Target,
        string Without,string Loot="collect",string Cue="default")
    {
        internal int[] Points(int total)
        {
            if (Build.Contains('-')) return Build.Split('-').Select(int.Parse).ToArray();
            var extra=new int[Stats.Names.Length];
            if (Build=="split") { extra[1]=total/2; extra[2]=total-extra[1]; }
            else extra[Array.IndexOf(Stats.Names,Build)]=total;
            return extra;
        }

        /// <summary>Enumerate legal registration choices in the same attribute order as the character sheet.</summary>
        internal static IEnumerable<string> Allocations(int points,int slots)
        {
            if (slots==1) { yield return points.ToString(CultureInfo.InvariantCulture); yield break; }
            foreach (int count in Enumerable.Range(0,points+1))
                foreach (string tail in Allocations(points-count,slots-1)) yield return count+"-"+tail;
        }

        internal string Key => $"{Seed},{Job},{Style},{Build},{Party},{Front},{Route},{Target},{Without},{Loot},{Cue}";
    }

    /// <summary>Observe command outcomes without changing the party, random streams or content.</summary>
    internal sealed class Audit
    {
        internal readonly Trial Plan;
        internal int ShortFunds, ShortSpace;
        readonly TextWriter battles;
        readonly List<string> entered=new(), purchases=new(), equipped=new();
        readonly Dictionary<string,(int uses,int damage)> actions=new();
        int hp, taken, dealt, healing, dry, low, outOfPatches, rows, guards, shots, bossStrikes, peakExcess;
        int fights, start, loss, hits, energy, ammo, healed, front, strikes, bossAttempts, bossHits;
        string fight, ability;

        internal Audit(Trial plan,TextWriter battles=null)
        {
            Plan=plan;
            this.battles=battles;
        }

        internal void Before(Game g,string command)
        {
            var s=g.S;
            hp=command.StartsWith("medic ") || command.StartsWith("clinic ") || command.StartsWith("use ")
                ? s.party.Sum(m=>m.hp) : -1;
            taken=s.taken;
            dealt=s.dealt;
            if (!g.Fighting)
            {
                start=s.turns;
                loss=taken;
                hits=dealt;
                energy=s.energy;
                ammo=s.ammo;
                healed=healing;
                strikes=bossAttempts=bossHits=0;
                front=s.party.Count(m=>m.hp>0 && !m.rear);
                return;
            }
            var a=g.Actor;
            if (g.Weapon(a)?.ammo==true && !s.bag.Contains("round")) dry++;
            if (a.nano<2) low++;
            if (g.Lead.hp*3<=g.Sheet(g.Lead)["Health"] && !s.bag.Contains("patch")) outOfPatches++;
            var parts=command.Split(' ');
            string op=parts[0];
            if (op=="row") rows++;
            if (op=="defend") guards++;
            if (op=="attack") shots++;
            ability=op switch
            {
                "ability" or "medic" => g.Data.Jobs[a.job].ability,
                "cast" or "use" => parts[op=="cast"?1:2],
                _ => op
            };
        }

        internal void After(Game g,string command)
        {
            var s=g.S;
            if (entered.Count==0 || entered.Last()!=s.area) entered.Add(s.area);
            if (command.StartsWith("buy ") || command.StartsWith("bulk ") || command.StartsWith("subscribe "))
                purchases.Add(command.Replace(' ','.'));
            if (command.StartsWith("equip ")) equipped.Add(command.Substring(6).Replace(' ','.'));
            // Only active treatment, net of overheal. Enemy turns can resolve in this same command.
            if (hp>=0) healing+=s.party.Sum(m=>m.hp)-hp+s.taken-taken;
            if (ability!=null)
            {
                var old=actions.GetValueOrDefault(ability);
                actions[ability]=(old.uses+1,old.damage+s.dealt-dealt);
                ability=null;
            }
            if (fight==null && g.Fighting) fight=s.area+"/"+string.Join("+",g.Foes.Select(e=>e.id));
            foreach (var id in g.Strikes)
            {
                strikes++;
                if (g.Data.Beasts[g.Data.Spawns[id].beast].phaseAt==0) continue;
                bossStrikes++;
                bossAttempts++;
                bossHits+=g.Impacts.Count(i=>i.enemy==id && i.victim!=null && i.amount>0);
            }
            if (fight!=null && (!g.Fighting || g.Over))
            {
                battles?.WriteLine($"{Plan.Key},{fight},{front},{s.party.Count},{s.turns-start},{s.dealt-hits},{s.taken-loss},{healing-healed},{s.energy-energy},{s.ammo-ammo},{strikes},{bossAttempts},{bossHits},{(g.Lead.hp<=0?1:0)}");
                fights++;
                fight=null;
            }
            if (s.credits<0 || s.OpeningBalance!=1 || s.party.Count>4 || g.Lead.id!="lead")
                throw new InvalidOperationException("Invalid balance or party");
            if (command.StartsWith("choose ") || command.StartsWith("equip ") || command=="travel")
                peakExcess=Math.Max(peakExcess,g.Weight-g.Capacity);
        }

        internal bool Complete(Game g) => g.Lead.hp>0 && (Plan.Target switch
        {
            "opening" => g.S.won==1 && g.S.party.Count==1 && g.S.area=="1A",
            "rescue" => g.RescueCheckpoint,
            _ => g.S.success && g.Has("broadcast") && g.Has("proof") && g.Has("second") && g.Has("rescued")
        });

        static string Join(IEnumerable<string> values) => string.Join("+",values);

        void Write(Policy run,string issue)
        {
            var g=run.G;
            var s=g.S;
            string members=Join(s.party.Select(m=>m.id));
            string skills=Join(g.Lead.learned);
            string uses=Join(actions.Select(p=>$"{p.Key}:{p.Value.uses}:{p.Value.damage}"));
            string reason=issue ?? s.failure ?? "";
            Console.WriteLine($"{g.Data.Versions["base"]},{Game.Revision},{Plan.Key},{(g.Lead.hp>0?1:0)},{(issue==null && Complete(g)?1:0)},"+
                $"{s.area},{s.cell},{Join(entered)},{s.turns},{run.Commands.Count},{fights},{s.won},{g.Lead.hp},{s.downs},"+
                $"{g.Lead.nano},{s.bag.Count(id=>id=="round")},{s.bag.Count(id=>id=="patch")},{s.bag.Count(id=>id=="cell")},"+
                $"{s.dealt},{s.taken},{healing},{s.energy},{s.ammo},{run.DryAttacks},{s.supplies},{dry},{low},{outOfPatches},{peakExcess},{ShortFunds},{ShortSpace},"+
                $"{s.salvage},{s.withheld},{s.sales},{s.purchases},{s.coverage},{s.care},{s.fares},{s.favors},{s.credits},"+
                $"{members},{g.Lead.level},{skills},{Join(equipped)},{Join(purchases)},{rows},{guards},{shots},{bossStrikes},{uses},\"{reason.Replace("\"","\"\"")}\"");
        }

        internal static void Report(Catalog data,int count,string[] args,JsonSerializerOptions json)
        {
            var options=args.Skip(1).Where(x=>x!="audit" && x!="test" && x!="trace" && x!="verify")
                .Select(x=>x.Split('=',2)).ToDictionary(x=>x[0],x=>x.Length==2?x[1]:"");
            string[] Filters(string name,IEnumerable<string> allowed,string fallback)
            {
                string value=options.Remove(name,out var v)?v:fallback;
                string[] choices=value=="all"?allowed.ToArray():value.Split(',');
                if (choices.Except(allowed).Any() || choices.Distinct().Count()!=choices.Length)
                    throw new ArgumentException($"Invalid {name}. Choose from {string.Join(",",allowed)}.");
                return choices;
            }
            var jobs=Filters("class",data.Jobs.Keys,"all");
            var styles=Filters("policy",new[]{"tank","nano","balanced","aggressive","cautious","budget","inexperienced"},"all");
            var named=Stats.Names.Append("split");
            options.TryGetValue("build",out var allocation);
            if (allocation=="every") options["build"]="all";
            var builds=Filters("build",allocation=="every" ? Trial.Allocations(data.Points,Stats.Names.Length) :
                allocation?.Contains('-')==true ? named.Concat(Trial.Allocations(data.Points,Stats.Names.Length)) : named,
                "Vitality,Reflexes,split");
            var parties=Filters("party",new[]{"auto","solo","crew","reverse","early","late","Ivy","Hex","Sol","Rue","Ada"},"auto");
            var fronts=Filters("front",new[]{"auto","1","2","3","4"},"auto");
            if (fronts.Length>1) fronts=fronts.Where(x=>x!="auto").ToArray();
            var routes=Filters("route",new[]{"east","release","crew","rooms"},"east");
            var targets=Filters("target",new[]{"opening","rescue","demo"},"demo");
            var cuts=Filters("without",new[]{"none","Breach","Override","Reboot","Surge","spark","shell","vent"},"none");
            var loot=Filters("loot",new[]{"collect","leave"},"collect");
            var cues=Filters("cue",new[]{"default","wounded","low","both"},"default");
            int seed=options.Remove("seed",out var first)?int.Parse(first,CultureInfo.InvariantCulture):1;
            options.Remove("battles",out var file);
            options.Remove("probes",out var samples);
            options.Remove("retries",out var recovery);
            var player=options.Remove("player",out var assembly)?AuditChecks.Player(assembly,json):null;
            if (options.Remove("previous",out var path)) AuditChecks.ColdStorage(data,json,path);
            if (options.Count>0 || count<1)
                throw new ArgumentException("Use a positive count. Unknown options: "+string.Join(",",options.Keys));
            using var log=file==null?null:new StreamWriter(File.Open(file,FileMode.CreateNew));
            using var probes=samples==null?null:new StreamWriter(File.Open(samples,FileMode.CreateNew));
            using var retries=recovery==null?null:new StreamWriter(File.Open(recovery,FileMode.CreateNew));
            const string factors="seed,class,policy,build,party,front,route,target,without,loot,cue";
            retries?.WriteLine(factors+",area,checkpointCommands,supplies,balancedWithSupplies");
            log?.WriteLine(factors+",encounter,actualFront,size,turns,dealt,taken,healed,energy,ammo,strikes,bossStrikes,bossHits,lost");
            probes?.WriteLine(factors+",index,area,ability,action,dealt,taken,healed,energy,ammo,strikes");
            Console.WriteLine("content,rules,"+factors+",alive,complete,area,cell,path,turns,commands,fights,wins,hp,downs,nanoLeft,roundsLeft,patchesLeft,cellsLeft,"+
                "dealt,taken,healed,energy,ammo,dryAttacks,supplies,dryTurns,lowNETurns,noPatchTurns,peakExcess,shortFunds,shortSpace,"+
                "gross,life,sales,purchases,coverage,care,fares,favors,credits,members,level,skills,equipped,orders,rows,guards,attacks,bossStrikes,actions,failure");
            int errors=0;
            foreach (string job in jobs)
            foreach (string style in styles)
            foreach (string build in builds)
            foreach (string target in targets)
            foreach (string party in target=="opening"?new[]{"solo"}:parties)
            foreach (string f in party=="solo"?new[]{"1"}:fronts)
            foreach (string route in target=="opening"?new[]{"east"}:routes)
            foreach (string cut in cuts)
            foreach (string receipt in loot)
            foreach (string cue in cues)
            foreach (int n in Enumerable.Range(seed,count))
            {
                int front=f!="auto"?int.Parse(f):style switch { "tank"=>3, "aggressive"=>4, "nano"=>1, _=>2 };
                var plan=new Trial(n,job,style,build,party,front,route,target,cut,receipt,cue);
                var audit=new Audit(plan,log);
                var run=new Policy(data,audit);
                string issue=null;
                try
                {
                    run.Run();
                    if (args.Contains("verify") || probes!=null) AuditChecks.Replay(run,plan,json,probes);
                    player?.Invoke(run,plan);
                    if (retries!=null && run.G.Lead.hp<=0) AuditChecks.Retry(run,plan,json,player,retries);
                    if (!audit.Complete(run.G) && run.G.S.failure==null)
                        throw new InvalidOperationException("Incomplete itinerary");
                }
                catch (InvalidOperationException ex)
                {
                    issue=ex.Message;
                    if (++errors<=5) Console.Error.WriteLine($"{plan.Key}: {issue}");
                }
                audit.Write(run,issue);
                if (args.Contains("trace"))
                    Console.Error.WriteLine(JsonSerializer.Serialize(new {plan,run.Commands,run.G.Events},json));
            }
            if (errors>0) throw new InvalidOperationException($"{errors} audit errors. See failure column.");
        }
    }
}
