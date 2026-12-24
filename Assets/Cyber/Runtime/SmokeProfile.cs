#if CYBER_SMOKE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;

namespace Cyber
{
    internal sealed partial class Shell
    {
        /// <summary>Replay the normal route without screenshot capture, recording only on the local test device.</summary>
        IEnumerator ProfileRoute(string[] commands)
        {
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            world.Sync(game);
            Open("HUD");
            var expected=File.ReadAllLines(Path.Combine(folder,"expected.txt"));
            var rows=new List<string>{"sample,area,count,median_ms,p95_ms,max_ms,allocated_mib,managed_mib"};
            var visited=new HashSet<string>();
            var actions=new List<double>();
            var info=$"Terms of Survival {Application.version} / rules {Game.Revision} / base {data.Versions["base"]} / seed 1\n"+
                $"{SystemInfo.deviceModel} / {SystemInfo.graphicsDeviceType} / {Screen.width}x{Screen.height} / {QualitySettings.names[QualitySettings.GetQualityLevel()]} / safe area {Screen.safeArea}";
            Debug.Log(info);
            foreach (var command in commands)
            {
                string area=S.area;
                string view=game.Boss!=null?"boss":game.Fighting?"combat":"explore";
                if (screen=="HUD" && visited.Add(area+view))
                    yield return ProfileView(rows,view);
                if (command.StartsWith("choose")) Open("Talk");
                int events=game.Events.Count;
                double start=Time.realtimeSinceStartupAsDouble;
                Play(command);
                if (screen=="Talk") Open("HUD");
                var cost=(Time.realtimeSinceStartupAsDouble-start)*1000;
                if (game.Events.Count==events) throw new Exception("Rejected profile command "+command);
                if (S.area!=area) Record(rows,"travel",S.area,new[]{cost});
                else actions.Add(cost);
                yield return null;
            }
            if (!S.success || !game.Events.SequenceEqual(expected)) throw new Exception("Profile route diverged");
            Record(rows,"actions","all",actions.ToArray());
            File.WriteAllLines(Path.Combine(folder,"profile.csv"),rows);
            string result=$"Verified profile route / {commands.Length} commands / {expected.Length} events";
            File.WriteAllText(Path.Combine(folder,"profile.txt"),info+"\n"+result);
            Debug.Log(result);
#if UNITY_IOS && !UNITY_EDITOR
            Screen.sleepTimeout=SleepTimeout.SystemSetting;
#endif
            Application.Quit();
        }

        /// <summary>Separate steady rendered frames from synchronous UI rebuilds. Keep reporting outside both samples.</summary>
        IEnumerator ProfileView(List<string> rows,string view)
        {
            var frames=new double[90];
            var draws=new double[24];
            yield return new WaitForSecondsRealtime(.6f);
            for (int i=0;i<frames.Length;i++)
            {
                double start=Time.realtimeSinceStartupAsDouble;
                yield return null;
                frames[i]=(Time.realtimeSinceStartupAsDouble-start)*1000;
            }
            Record(rows,view,S.area,frames);
            for (int i=0;i<draws.Length;i++)
            {
                double start=Time.realtimeSinceStartupAsDouble;
                Draw();
                draws[i]=(Time.realtimeSinceStartupAsDouble-start)*1000;
                yield return null;
            }
            Record(rows,"hud-"+view,S.area,draws);
        }

        static void Record(List<string> rows,string sample,string area,double[] times)
        {
            Array.Sort(times);
            int n=times.Length;
            double allocated=Profiler.GetTotalAllocatedMemoryLong()/1048576d;
            double managed=Profiler.GetMonoUsedSizeLong()/1048576d;
            string row=FormattableString.Invariant($"{sample},{area},{n},{times[(n-1)/2]:F3},{times[(int)Math.Ceiling(n*.95)-1]:F3},{times[n-1]:F3},{allocated:F2},{managed:F2}");
            rows.Add(row);
            Debug.Log("Profile / "+row);
        }
    }
}
#endif
