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
            if (Environment.GetEnvironmentVariable("CYBER_PROFILE_BOTH")=="1")
            {
                foreach (int fps in new[]{30,60})
                {
                    Application.targetFrameRate=fps;
                    yield return ProfilePass(commands,"profile-"+fps,true);
                }
            }
            else
            {
                if (int.TryParse(Environment.GetEnvironmentVariable("CYBER_PROFILE_FPS"),out int cap) && cap is 30 or 60)
                    Application.targetFrameRate=cap;
                yield return ProfilePass(commands,"profile",false);
            }
#if UNITY_IOS && !UNITY_EDITOR
            Screen.sleepTimeout=SleepTimeout.SystemSetting;
#endif
            Application.Quit();
        }

        /// <summary>Use independent route state for each cap and keep the QA comparison out of player preferences.</summary>
        IEnumerator ProfilePass(string[] commands,string report,bool sustained)
        {
            double started=Time.realtimeSinceStartupAsDouble;
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            world.Sync(game,restore:sustained);
            Open("HUD");
            var expected=File.ReadAllLines(Path.Combine(folder,"expected.txt"));
            var rows=new List<string>{"sample,area,count,median_ms,p95_ms,max_ms,allocated_mib,managed_mib,thermal"};
            var visited=new HashSet<string>();
            var actions=new List<double>();
            var info=$"Terms of Survival {Application.version} / rules {Game.Revision} / base {data.Versions["base"]} / seed 1\n"+
                $"{SystemInfo.deviceModel} / {SystemInfo.graphicsDeviceType} / {Screen.width}x{Screen.height} / {QualitySettings.names[QualitySettings.GetQualityLevel()]} / safe area {Screen.safeArea}";
            info+=$" / target {Application.targetFrameRate} fps";
            Debug.Log(info);
            foreach (var command in commands)
            {
                string area=S.area;
                string view=game.Boss!=null?"boss":game.Fighting?"combat":"explore";
                if (screen=="HUD" && visited.Add(area+view))
                    yield return ProfileView(rows,view,sustained);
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
            File.WriteAllLines(Path.Combine(folder,report+".csv"),rows);
            info+=FormattableString.Invariant($" / elapsed {Time.realtimeSinceStartupAsDouble-started:F1} s");
            string result=$"Verified profile route / {commands.Length} commands / {expected.Length} events";
            File.WriteAllText(Path.Combine(folder,report+".txt"),info+"\n"+result);
            Debug.Log(result);
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int TermsThermalState();
#endif

        /// <summary>Sample the OS thermal category outside the timed interval. Stop unattended testing under pressure.</summary>
        static string Thermal()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return TermsThermalState() switch
            {
                0=>"nominal", 1=>"fair",
                2 or 3=>throw new InvalidOperationException("Stopped replay due to elevated device thermal state"),
                _=>"unknown"
            };
#else
            return "";
#endif
        }

        /// <summary>Separate steady rendered frames from synchronous UI rebuilds. Keep reporting outside both samples.</summary>
        IEnumerator ProfileView(List<string> rows,string view,bool sustained)
        {
            var frames=new double[sustained ? Application.targetFrameRate*5 : 90];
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
            string row=FormattableString.Invariant($"{sample},{area},{n},{times[(n-1)/2]:F3},{times[(int)Math.Ceiling(n*.95)-1]:F3},{times[n-1]:F3},{allocated:F2},{managed:F2},{Thermal()}");
            rows.Add(row);
            Debug.Log("Profile / "+row);
        }
    }
}
#endif
