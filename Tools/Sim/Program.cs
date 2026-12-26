using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Cyber;

int count = int.Parse(args.ElementAtOrDefault(0) ?? "10");
if (count<1) throw new ArgumentException("Use a positive run count.");
bool replay=args.Contains("replay");
if (replay && (!args.Contains("test") || args.Contains("compare") || args.Contains("audit")))
    throw new ArgumentException("Replay requires test outside audit and comparison modes.");

var options = new JsonSerializerOptions { IncludeFields = true };
var pack = JsonSerializer.Deserialize<Pack>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"base.json")), options);
var data = new Catalog(pack);
if (args.Contains("test"))
{
    Checks.ValidateManifest(pack, options);
    Checks.Run(data, options);
}
if (args.Contains("audit"))
{
    Audit.Report(data,count,args,options);
    return;
}
string scope = args.Contains("demo") ? "demo" : args.Contains("encounter") ? "encounter" : args.Contains("dungeon") ? "dungeon" : "campaign";
bool same = args.Contains("fixed");
bool detour = args.Contains("detour");
if (detour && (scope=="encounter" || args.Contains("compare")))
    throw new ArgumentException("Use detour with dungeon, campaign or demo outside comparison mode.");
if (args.Contains("compare"))
{
    Comparison.Report(data,count,scope,same,args.Contains("trace"));
    return;
}
var profiles = args.Contains("test") ? new[]{"Fighter","Medic","Tech","Caster","failure","crew"} : new[]{"tank","nano"};
// The encounter ends before the rescue. The dungeon route skips the two city recruits.
int crewSize = scope=="encounter" ? 1 : scope=="dungeon" ? 2 : 4;
foreach (string policy in profiles)
{
    int wins = 0, turns = 0, damage = 0;
    long startBytes = GC.GetAllocatedBytesForCurrentThread();
    foreach (int seed in Enumerable.Range(1, count))
    {
        var run = new Policy(data, seed, policy, same, scope,detour?"detour":"standard");
        run.Run();
        var g = run.G;
        var s = g.S;
        bool complete = run.Complete;
        if (complete) wins++;
        if (complete && detour && (!g.Has("diverted") || g.Has("purged") || !g.Lead.gear.Contains("treads")))
            throw new Exception("Missed the crew walk or locker");
        if (args.Contains("test") && complete == (policy == "failure")) throw new Exception(policy + " " + seed);
        if (policy=="failure" && (g.Lead.hp>0 || string.IsNullOrEmpty(s.failure)))
            throw new Exception("Missing defeat or failure reason for seed "+seed);
        turns += s.turns;
        damage += s.taken;
        if (args.Contains("trace"))
            Console.WriteLine(JsonSerializer.Serialize(new { policy, scope, same, detour, pack.revision, rules = Game.Revision,
                complete, lost = s.failure == null ? 0 : 1, run.Spent, run.DryAttacks, run.Last, run.Commands, g.Events, state = s }, options));
        if (policy=="crew" && s.party.Count!=crewSize) throw new Exception($"Expected {crewSize} members in {scope}");
        if (replay && seed == 1 && (policy=="failure" || policy=="crew"))
            File.WriteAllLines("Builds/"+policy+".txt",run.Commands);
        if (replay && seed == 1 && policy == "Fighter")
        {
            Directory.CreateDirectory("Builds");
            File.WriteAllLines("Builds/commands.txt",run.Commands);
            File.WriteAllLines("Builds/expected.txt",g.Events);
        }
    }
    if (args.Contains("alloc")) Console.Error.WriteLine($"{policy} managed bytes/run {(GC.GetAllocatedBytesForCurrentThread()-startBytes)/count}");
    Console.Error.WriteLine($"{policy} / {scope} / fixed={same}  {wins}/{count}  mean turns {turns/(float)count:F1}  taken {damage/(float)count:F1}");
}
