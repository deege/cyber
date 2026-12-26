using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Cyber
{
    /// <summary>Replay accepted inputs from registration, including the same checkpoints as Shell.Play.</summary>
    internal static class AuditChecks
    {
        static void Check(bool value,string label)
        {
            if (!value) throw new InvalidOperationException(label);
        }

        static Game Start(Catalog data,Trial plan) =>
            Game.Start(data,plan.Seed,"Ash",plan.Job,plan.Points(data.Points));

        /// <summary>Replay against a specified local Mono player assembly without starting Unity or accessing slots.</summary>
        internal static Action<Policy,Trial> Player(string path,JsonSerializerOptions json)
        {
            var assembly=Assembly.LoadFrom(path);
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var pack=assembly.GetType("Cyber.Pack",true);
            var packs=Array.CreateInstance(pack,1);
            string manifest=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"base.json"));
            packs.SetValue(JsonSerializer.Deserialize(manifest,pack,json),0);
            var catalog=assembly.GetType("Cyber.Catalog",true);
            var data=catalog.GetConstructor(flags,null,new[]{packs.GetType()},null).Invoke(new object[]{packs});
            var game=assembly.GetType("Cyber.Game",true);
            var start=game.GetMethod("Start",flags);
            var act=game.GetMethod("Act",flags);
            var state=game.GetField("S",flags);
            var events=game.GetField("Events",flags);
            return (run,plan)=>
            {
                var points=plan.Points(run.G.Data.Points);
                var player=start.Invoke(null,new object[]{data,plan.Seed,"Ash",plan.Job,points});
                var play=act.CreateDelegate<Func<string,bool>>(player);
                foreach (string action in run.Commands) Check(play(action),"Player rejected "+action);
                Check(run.G.Events.SequenceEqual((List<string>)events.GetValue(player)),"Player event drift");
                Check(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(run.G.S,json),
                    JsonSerializer.SerializeToElement(state.GetValue(player),json)),"Player state drift");
            };
        }

        /// <summary>Continue the 0.8.20 diverted checkpoint used by the player smoke test, without writing a slot.</summary>
        internal static void ColdStorage(Catalog data,JsonSerializerOptions json,string path)
        {
            var saved=JsonSerializer.Deserialize<State>(File.ReadAllText(path),json).Restore(data);
            Check(saved.Has("diverted") && saved.S.area=="2A" && saved.S.OpeningBalance==saved.S.credits,
                "Expected a pre-statement Cold Storage checkpoint");
            var route=new Policy(data,saved.S.seed,"Fighter",false,"demo","detour");
            route.Run();
            var g=Game.Start(data,saved.S.seed,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            foreach (string command in route.Commands)
            {
                if (g.S.area==saved.S.area && g.S.turns==saved.S.turns && g.S.cell==saved.S.cell) g=saved;
                Check(g.Act(command),"Legacy route rejected "+command);
            }
            Check(g==saved && g.Has("broadcast") && g.S.success,"Legacy checkpoint failed to reach broadcast");
            Console.Error.WriteLine("Legacy Cold Storage checkpoint reached broadcast");
        }

        internal static void Replay(Policy run,Trial plan,JsonSerializerOptions json,TextWriter probes=null,
            HashSet<(string,int)> accessible=null)
        {
            var data=run.G.Data;
            var g=Start(data,plan);
            Check(g.S.credits==1 && g.S.party.Count==1 && g.S.OpeningBalance==1,"Opening balance");
            var events=new List<string>();
            var tested=new HashSet<string>();
            int index=0;
            foreach (string command in run.Commands)
            {
                if (probes!=null && g.Fighting)
                    Probe(run,plan,g,command,index,tested,probes);
                if (accessible!=null && (command=="travel" || g.Here?.id=="relay")) Survey(g,accessible);
                string area=g.S.area;
                Check(g.Act(command),"Replay rejected "+command);
                index++;
                if (command=="travel" || command=="continue" || command.StartsWith("equip ") ||
                    command.StartsWith("choose ")) Inventory(g);
                if (g.S.area==area && command!="continue") continue;
                Check(!g.Fighting && (!g.Over || g.RescueCheckpoint),"Unsavable transfer");
                events.AddRange(g.Events);
                string snapshot=JsonSerializer.Serialize(g.S,json);
                g=JsonSerializer.Deserialize<State>(snapshot,json).Restore(data);
                Check(snapshot==JsonSerializer.Serialize(g.S,json),"Checkpoint drift at "+g.S.area);
            }
            Check(events.Concat(g.Events).SequenceEqual(run.G.Events),"Replay event drift");
            Check(JsonSerializer.Serialize(g.S,json)==JsonSerializer.Serialize(run.G.S,json),"Replay state drift");
            Check(g.S.party.Count<=4 && (g.Lead.hp>0 || g.Over && !g.S.success && !g.Act("continue")),
                "Protagonist defeat");
        }

        /// <summary>Keep the exact pre-defeat checkpoint and change only subsequent combat decisions.</summary>
        internal static void Retry(Policy run,Trial plan,JsonSerializerOptions json,Action<Policy,Trial> player,TextWriter output)
        {
            int prefix=run.Commands.FindLastIndex(c=>c=="travel" || c=="continue")+1;
            int Attempt(string style)
            {
                var audit=new Audit(plan);
                var next=new Policy(run.G.Data,audit) { Retry=(prefix,style) };
                next.Run();
                Check(run.Commands.Take(prefix).SequenceEqual(next.Commands.Take(prefix)),"Changed checkpoint prefix");
                Replay(next,plan,json);
                player?.Invoke(next,plan);
                return audit.Complete(next.G)?1:0;
            }
            output.WriteLine($"{plan.Key},{run.G.S.area},{prefix},{Attempt(plan.Style)},{Attempt("balanced")}");
        }

        /// <summary>Check connected floor space at departure with actual quest flags. Never feed the survey to a policy.</summary>
        static void Survey(Game g,HashSet<(string,int)> accessible)
        {
            var seen=new HashSet<int>{g.S.cell};
            var queue=new Queue<int>();
            queue.Enqueue(g.S.cell);
            while (queue.TryDequeue(out int cell))
            {
                accessible.Add((g.S.area,cell));
                foreach (int step in Catalog.Steps)
                    if (g.Open(cell,cell+step) && seen.Add(cell+step)) queue.Enqueue(cell+step);
            }
        }

        static void Inventory(Game g)
        {
            var s=g.S;
            var crew=s.party.Concat(s.reserve).ToArray();
            Check(crew.Select(m=>m.id).Distinct().Count()==crew.Length && s.bag.All(g.Data.Items.ContainsKey),"Party or bag");
            foreach (var m in crew)
            {
                var gear=m.gear.Select(id=>g.Data.Items[id]).ToArray();
                Check(gear.Select(p=>p.slot).Distinct().Count()==gear.Length &&
                    !(gear.Any(p=>p.twoHands) && gear.Any(p=>p.slot=="Off")),"Slot collision");
                Check(m.programs.All(id=>g.Data.Items[id].kind=="Program") &&
                    m.programs.Distinct().Count()==m.programs.Count && m.skills>=0 && m.points>=0,"Invalid progression");
            }
        }

        /// <summary>Fork by replaying the exact prefix. Compare just one decision and synchronous enemy responses.</summary>
        static void Probe(Policy run,Trial plan,Game g,string command,int index,HashSet<string> tested,TextWriter output)
        {
            string[] parts=command.Split(' ');
            string ability=parts[0] switch
            {
                "ability" or "medic" => g.Data.Jobs[g.Actor.job].ability,
                "cast" => parts[1],
                "vent" => "vent",
                _ => null
            };
            if (ability==null || !tested.Add(ability)) return;
            var enemy=g.Foes.FirstOrDefault(e=>e.id==parts.Last());
            string alternate=enemy!=null && g.CanAttack(enemy)?"attack "+enemy.id:"defend";
            foreach (string choice in new[]{command,alternate})
            {
                var fork=Start(g.Data,plan);
                foreach (string previous in run.Commands.Take(index)) Check(fork.Act(previous),"Probe prefix");
                int hp=fork.S.party.Sum(m=>m.hp);
                Check(fork.Act(choice),"Probe action "+choice);
                var s=fork.S;
                int taken=s.taken-g.S.taken;
                int treatment=choice.StartsWith("medic ")?s.party.Sum(m=>m.hp)-hp+taken:0;
                output.WriteLine($"{plan.Key},{index},{s.area},{ability},{choice.Split(' ')[0]},{s.dealt-g.S.dealt},{taken},"+
                    $"{treatment},{s.energy-g.S.energy},{s.ammo-g.S.ammo},{fork.Strikes.Count}");
            }
        }

        /// <summary>Take two round trips outside the itinerary, then finish with the original inputs.</summary>
        static void Revisit(Policy run,Trial plan,JsonSerializerOptions json)
        {
            var data=run.G.Data;
            Game Restore(Game game) => JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(game.S,json),json).Restore(data);
            var g=Restore(Start(data,plan));
            foreach (string command in run.Commands)
            {
                Check(g.Act(command),"Return route rejected "+command);
                if (command=="continue")
                {
                    string sol=JsonSerializer.Serialize(g.S.party.Last(),json);
                    Check(!g.Available(data.Sites["hatch"]) && !g.Act("dismiss lead") && g.Act("move 1") &&
                        g.Here.id=="SolCity" && !g.Act("choose 0"),"Sol at the return station");
                    var vacancy=Restore(g);
                    var other=vacancy.S.party.First(m=>m!=vacancy.Lead && m.id!="Sol");
                    Check(vacancy.Act("dismiss "+other.id) && vacancy.S.party.Count==3 && !vacancy.Act("choose 0"),
                        "Duplicate Sol with room in the party");
                    Check(g.Act("dismiss Sol"),"Dismiss Sol");
                    g=Restore(g);
                    Check(g.Act("choose 0") && g.S.reserve.Count==0 && sol==JsonSerializer.Serialize(g.S.party.Last(),json)
                        && g.Act("move 3"),"Sol retained equipment, experience and training");
                }
                if (command=="travel" && g.S.area=="mile" && g.S.cell==12)
                {
                    Check(g.Act("move 3") && g.Act("travel") && g.Here.id=="foot","Walk back from Hollow Mile");
                    g=Restore(g);
                    Check(g.Act("travel") && g.S.cell==12 && !g.Act("continue"),"Free return after reload");
                }
            }
            Check(g.Has("broadcast") && g.S.success && g.S.credits==run.G.S.credits &&
                g.S.turns==run.G.S.turns+5,"Broadcast after return trips");
        }

        internal static void Run(Catalog data,JsonSerializerOptions json)
        {
            var allocations=Trial.Allocations(data.Points,Stats.Names.Length).ToArray();
            Check(allocations.Length==210 && allocations.Distinct().Count()==210 &&
                allocations.All(b=>b.Split('-').Sum(int.Parse)==data.Points),"registration allocations");
            void Reject(Action<Game> damage,string label)
            {
                var game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
                damage(game);
                try { game.S.Restore(data); }
                catch (ArgumentException) { return; }
                throw new InvalidOperationException("Accepted bad save: "+label);
            }
            Reject(g=>g.Lead.gear.Add("gun"),"two main weapons");
            Reject(g=>g.Lead.gear[0]="rifle","two-handed weapon with a shield");
            Reject(g=>g.Lead.programs.Add("gun"),"pistol as a nano program");
            Reject(g=>g.S.reserve.Add(g.Lead),"duplicate leader");
            Reject(g=>g.S.bag.Add("recall"),"subscription in shared inventory");
            Reject(g=>g.Lead.programs.AddRange(new[]{"spark","spark"}),"duplicate nano program");
            Reject(g=>
            {
                g.S.cell=31;
                Check(g.Act("choose 0"),"recruit before save");
                g.S.party.Last().id="unknown";
            },"unrecognized recruit");
            // Buy both versions in separate runs with the same voucher, seed, stats and opponent.
            foreach (string program in new[]{"spark","spark3"})
            {
                var buyer=Game.Start(data,1,"Ash","Medic",new[]{0,0,data.Points,0,0,0,0});
                foreach (string action in new[]{"choose 0","move 0","move 0","choose 0","move 0","move 0","move 1",
                    "choose 0","move 3","move 2","move 2","move 1","sell wage","buy "+program,"use lead "+program,
                    "move 3","move 0","move 0","move 0","travel","move 0"})
                    Check(buyer.Act(action),"Retail program route "+action);
                Check(buyer.S.credits==2 && buyer.S.OpeningBalance==1 && !buyer.S.bag.Contains(program) &&
                    buyer.Act($"cast {program} batch0") && buyer.S.energy==data.Items[program].energy &&
                    buyer.S.dealt==buyer.NanoDamage(buyer.Lead,data.Items[program]),"Retail "+program);
            }
            var accessible=new HashSet<(string,int)>();
            foreach (var job in data.Jobs.Keys)
            foreach (string route in new[]{"east","release","crew","rooms"})
            {
                string party=route switch { "release"=>"late","crew"=>"reverse","rooms"=>"crew",_=>"auto" };
                var plan=new Trial(3,job,"budget","split",party,2,route,"demo","none");
                var audit=new Audit(plan);
                var run=new Policy(data,audit);
                run.Run();
                var g=run.G;
                Check(audit.Complete(g) && g.S.party.Count==4 && g.S.credits==1+g.S.salvage-g.S.withheld &&
                    g.S.withheld==g.S.enemies.Count(e=>e.hp==0) && !g.Act("continue"),"No-purchase broadcast");
                Check(g.Has("diverted")== (route!="east") && g.Has("purged")== (route=="release") &&
                    g.Has("clocked")== (route is "crew" or "rooms"),"Pump route");
                if (route=="rooms") Check(g.Lead.gear.Contains("buffer") && g.Lead.gear.Contains("treads") &&
                    g.Has("overflow") && g.Has("escrowed"),"Side rooms");
                if (route=="release") Check(g.S.party.Select(m=>m.id).SequenceEqual(new[]{"lead","Sol","Rue","Ada"}),"Late recruitment");
                Replay(run,plan,json,accessible:accessible);
                if (party=="crew") Revisit(run,plan,json);
            }
            foreach (var area in data.Areas.Values)
                foreach (int cell in Enumerable.Range(0,area.rows.Length*10).Where(area.Walk))
                    Check(accessible.Contains((area.id,cell)),$"Unreachable floor {area.id}/{cell}");
        }
    }
}
