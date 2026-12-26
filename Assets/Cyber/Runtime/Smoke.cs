#if CYBER_SMOKE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Cyber
{
    internal sealed partial class Shell
    {
        string folder;
        readonly HashSet<string> captured = new();

        /// <summary>Check source routing and settled gains. QA never unmutes the device.</summary>
        IEnumerator ReviewMix(string area,string theme,bool combat,bool boss,bool warning)
        {
            yield return new WaitForSecondsRealtime(1.6f);
            var sources=UnityEngine.Object.FindObjectsByType<AudioSource>();
            AudioSource Source(string name) => sources.First(a=>a.clip && a.clip.name==name && a.enabled);
            void Verify(string name,float gain,bool positional=false)
            {
                var audio=Source(name);
                if (AudioListener.volume!=0 || !Mathf.Approximately(audio.volume,gain)
                    || audio.spatialBlend!=(positional?1:0) || !audio.loop)
                    throw new Exception("Audio routing failed for "+name+" in "+area+" at "+audio.volume);
                if (positional && (audio.rolloffMode!=AudioRolloffMode.Linear || audio.dopplerLevel!=0 ||
                    audio.maxDistance!=(name=="Breath"?10:24))) throw new Exception("Unexpected attenuation "+name);
            }
            Verify(area=="city" || area=="mile"?"Traffic":"Pumps",.26f*Preferences.Ambience*.01f);
            if (area=="city") Verify("Express",.47f*Preferences.Ambience*.01f,true);
            if (combat) Verify("Breath",.42f*Preferences.Effects*.01f,true);
            foreach (var layer in new[]{"Arrears","Runoff","Receivers","Archive","Collection","Default"})
            {
                float level=layer==theme?(combat?.13f:.21f):layer=="Collection" && combat?.34f:
                    layer=="Default" && boss?.18f:0;
                Verify(layer,level*(warning?.55f:1)*Preferences.Music*.01f);
            }
            Debug.Log($"Verified muted mix / {area} / combat {combat} / boss {boss} / warning {warning}");
        }

        /// <summary>Review boss telegraphs and the two endings on an actual, event-checked campaign.</summary>
        IEnumerator ReviewRoute(string[] commands)
        {
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            world.Sync(game);
            Open("HUD");
            var samples=new HashSet<string>();
            yield return ReviewMix("city","Arrears",false,false,false);
            foreach (var command in commands)
            {
                if (command.StartsWith("choose")) Open("Talk");
                Play(command);
                if (screen=="Talk") Open("HUD");
                yield return null;
                var boss=game.Boss;
                bool warning=game.Foes.Any(game.WindingUp);
                string sample=S.area=="1A" && game.Fighting?"combat":
                    boss!=null && warning?"boss":
                    !game.Fighting && (S.area=="1A" || S.area=="mile" || S.area=="vault")?S.area:null;
                if (sample!=null && samples.Add(sample))
                {
                    string theme=S.area=="mile"?"Receivers":S.area=="vault"?"Archive":"Runoff";
                    yield return ReviewMix(S.area,theme,game.Fighting,boss!=null,warning);
                }
                if (S.area=="mile" && S.cell==45)
                    yield return WorldView(game.Has("power")?"ward-online":"ward-sold",0,14);
                if (S.area=="vault" && S.cell==22 && !game.Fighting)
                    yield return WorldView("vault-lots",90,8);
                if (boss!=null && game.WindingUp(boss))
                    yield return Capture(game.Type(boss).id+(game.InFinalPhase(boss)?"-phase":"-charge"),.9f);
                if (S.success) yield return Capture(game.Has("broadcast")?"broadcast":"rescue",.8f);
            }
            if (samples.Count!=5) throw new Exception("Incomplete audio review route");
            if (!game.Has("broadcast") || !game.Events.SequenceEqual(File.ReadAllLines(Path.Combine(folder,"expected.txt"))))
                throw new Exception("Review route diverged");
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            game.S.cell=31;
            game.Act("choose 0");
            game.S.cell=data.Sites["Hex"].cell;
            game.Act("choose 0");
            game.S.flags.Add("rescued");
            game.Lead.hp=1;
            world.Sync(game,true);
            Open("Formation");
            yield return Capture("party-poses");
            Contact(S.party[1]);
            yield return Capture("debrief");
            Debug.Log("Verified demo review route");
            Application.Quit();
        }

        IEnumerator Capture(string label, float delay=.48f)
        {
            if (!captured.Add(label)) yield break;
            yield return new WaitForSecondsRealtime(delay);
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,label+".png"),shot.EncodeToPNG());
            Debug.Log($"Captured {label} {shot.width} x {shot.height}");
            Destroy(shot);
        }

        /// <summary>Capture the actual eye position with the HUD hidden and a free-look offset.</summary>
        IEnumerator WorldView(string label, float yaw, float pitch)
        {
            if (!captured.Add(label)) yield break;
            while (world.Moving) yield return null;
            var canvas = GameObject.Find("Vestige").GetComponent<Canvas>();
            canvas.enabled = false;
            world.Track(null);
            world.TargetYaw=0;
            world.SetView(1);
            float until = Time.realtimeSinceStartup + .6f;
            while (Time.realtimeSinceStartup < until)
            {
                world.Look = new Vector2(yaw, pitch);
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,label+".png"),shot.EncodeToPNG());
            Destroy(shot);
            canvas.enabled = true;
            Draw();
            world.Look = Vector2.zero;
        }

        /// <summary>Require both real forward travel and alternating foot poses on the retargeted rig.</summary>
        IEnumerator CheckWalk(bool enemy)
        {
            var walkers=UnityEngine.Object.FindObjectsByType<WalkMotion>();
            if (walkers.Length==0) throw new Exception("Missing walkers");
            var start=walkers.Select(w=>w.Anchor).ToArray();
            var min=Enumerable.Repeat(float.PositiveInfinity,walkers.Length).ToArray();
            var max=Enumerable.Repeat(float.NegativeInfinity,walkers.Length).ToArray();
            float until=Time.time+(enemy?4f:1.25f);
            while (Time.time<until)
            {
                yield return new WaitForEndOfFrame();
                for (int i=0;i<walkers.Length;i++)
                {
                    var rig=walkers[i].GetComponent<Animator>();
                    var feet=rig.GetBoneTransform(HumanBodyBones.LeftFoot).position-rig.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    float span=Vector3.Dot(feet,rig.transform.forward);
                    min[i]=Mathf.Min(min[i],span);
                    max[i]=Mathf.Max(max[i],span);
                }
                if (enemy && !walkers[0].Moving) break;
            }
            for (int i=0;i<walkers.Length;i++)
            {
                float distance=Vector3.Distance(start[i],walkers[i].Anchor);
                Debug.Log($"Walk sample {walkers[i].name} / {distance:F2} m / foot excursion {max[i]-min[i]:F2} m");
                if (distance<.3f || max[i]-min[i]<.15f || enemy && walkers[i].Moving)
                    throw new Exception("Stride or arrival failed");
            }
        }

        /// <summary>Check a warm return, moving residents, and loading an older save without Sol.</summary>
        IEnumerator CheckMarketReturn()
        {
            var market=GameObject.Find("city");
            var map=Shader.GetGlobalTexture("_StreetLightMap");
            bool HasSol() => UnityEngine.Object.FindObjectsByType<TextMesh>().Any(t=>t.text=="SOL");
            var probe=Preview();
            probe.S.area="1A";
            world.Sync(probe);
            if (market.activeSelf || map==Shader.GetGlobalTexture("_StreetLightMap"))
                throw new Exception("City remained active underground");
            yield return null;
            probe.S.flags.Add("rescued");
            probe.S.area="city";
            world.Sync(probe);
            if (GameObject.Find("city")!=market || map!=Shader.GetGlobalTexture("_StreetLightMap") || !HasSol())
                throw new Exception("Return lost the market, lighting or Sol");
            yield return CheckWalk(false);
            yield return Capture("market-return");
            probe.S.area="1A";
            world.Sync(probe);
            world.Sync(game,restore:true);
            if (HasSol()) throw new Exception("Rescue leaked into an earlier save");
            Debug.Log("Verified cached market, street lights, walking and rescue rollback");
        }

        /// <summary>Exercise each optional door and its fight without altering the two-chapter parity route.</summary>
        IEnumerator CheckRoom(string area,int cell,int answer)
        {
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,4,0,0,0,0});
            S.area=area;
            S.cell=cell;
            S.facing=1;
            world.Sync(game);
            Open("HUD");
            yield return Capture(area+"-seam");
            Primary();
            yield return Capture(area+"-puzzle");
            Play("choose "+answer);
            if (!game.Open(cell,cell+1)) throw new Exception("Locked service bay");
            Back();
            Play("move 0");
            if (!game.Fighting) throw new Exception("Missing service encounter");
            yield return Capture(area+"-fight",.8f);
            while (game.Fighting && !game.Over && S.turns<40)
            {
                Play("attack "+game.Foes[0].id);
                yield return null;
            }
            if (game.Fighting || game.Over) throw new Exception("Unresolved encounter");
            Play("collect");
            Play("move 0");
            yield return Capture(area+"-locker");
            Primary();
            yield return Capture(area+"-memo");
            Play("choose 0");
            if (!S.bag.Contains(game.Here.choices[0].gift)) throw new Exception("Missing equipment");
            Debug.Log("Verified hidden room "+area);
        }

        /// <summary>Report failures even on devices without an attached console.</summary>
        static void SmokeError(string message,string stack,LogType kind)
        {
            if (kind!=LogType.Exception) return;
            Application.logMessageReceived-=SmokeError;
#if UNITY_IOS && !UNITY_EDITOR
            Screen.sleepTimeout=SleepTimeout.SystemSetting;
#endif
            string path=CaptureDirectory();
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path,"error.txt"),message+"\n"+stack);
            Application.Quit(2);
        }

        /// <summary>Keep device replays and captures inside the QA app container.</summary>
        static string CaptureDirectory()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return Path.Combine(Application.persistentDataPath,"QA");
#else
            return Environment.GetEnvironmentVariable("CYBER_CAPTURE");
#endif
        }

        IEnumerator Smoke()
        {
            folder=CaptureDirectory();
            bool resume=Environment.GetEnvironmentVariable("CYBER_RESUME")=="1";
            if (resume)
            {
                if (Application.targetFrameRate!=30 || Preferences.TextSize!=115 || !Preferences.Contrast || !Preferences.ReducedMotion ||
                    !Preferences.Muted || Preferences.Music!=60 || Preferences.Effects!=70 || Preferences.Ambience!=80)
                    throw new Exception("Device settings lost on restart");
                Debug.Log("Verified device settings across restart");
            }
            ChangeSetting(()=>Preferences.Load(true));
            Directory.CreateDirectory(folder);
            controls.Isolate();
            AudioListener.volume=0;
#if UNITY_IOS && !UNITY_EDITOR
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
#endif
            if (Environment.GetEnvironmentVariable("CYBER_TRAILER")=="1")
            {
                yield return RecordTrailer();
                yield break;
            }
            if (!resume && Environment.GetEnvironmentVariable("CYBER_PROFILE")==null)
            {
                while (coverVisible && lastStep<33) yield return null;
                if (!coverVisible) throw new Exception("Missing sign-in screen");
                yield return Capture("login",0);
            }
            while (coverVisible) yield return null;
            yield return new WaitForSecondsRealtime(1);
            string[] commands=File.ReadAllLines(Path.Combine(folder,"commands.txt"));
            string path=Path.Combine(folder,"events.txt");
            if (Environment.GetEnvironmentVariable("CYBER_REVIEW")=="1")
            {
                yield return ReviewRoute(commands);
                yield break;
            }
            if (Environment.GetEnvironmentVariable("CYBER_RESCUE") is string step)
            {
                yield return CheckRescue(commands,step=="resume");
                yield break;
            }
            if (Environment.GetEnvironmentVariable("CYBER_PREVIOUS")=="1")
            {
                Load("salvage");
                if (screen!="HUD" || !game.Act("collect") || game.Act("collect"))
                    throw new Exception("Previous checkpoint invalid");
                Debug.Log("Verified existing pending recovery save");
                Application.Quit();
                yield break;
            }
            if (Environment.GetEnvironmentVariable("CYBER_PROFILE")=="1")
            {
                yield return ProfileRoute(commands);
                yield break;
            }
            var method=Environment.GetEnvironmentVariable("CYBER_INPUT");
            if (method!=null) { yield return InputRoute(method,commands); yield break; }
            int index=0;
            if (resume)
            {
                var files=Saves.List(data);
                if (files[1].state==null || files[2].state==null || !files[3].occupied || files[3].state!=null)
                    throw new Exception("Legacy or damaged slot handling failed");
                Open("Menu");
                BrowseSlots(false);
                yield return Capture("recovery-slots");
                if (ui.Labels.Contains("Load 3")) throw new Exception("Damaged save selectable");
                Debug.Log("Verified original manual filename, second slot and isolated invalid snapshot");
                Load("manual");
                if (JsonUtility.ToJson(S)!=File.ReadAllText(Path.Combine(folder,"saved.json")))
                    throw new Exception("Restart mismatch");
                index=int.Parse(File.ReadAllText(Path.Combine(folder,"index.txt")));
                var restored=Saves.Read(data,"salvage");
                if (!restored.Act("collect") || restored.Act("collect")) throw new Exception("Pending loot restart mismatch");
                if (S.journal.Count<2) throw new Exception("Journal lost");
                Open("Log");
                yield return Capture("objectives");
                journalTab=1;
                Draw(true);
                yield return Capture("dialogue");
                Back();
                Debug.Log("Verified restart, journal and pending recovery");
            }
            else
            {
                yield return Capture("menu");
                if (!kit.FaceChanged) throw new Exception("Static portrait");
                Debug.Log("Verified portrait poses");
                var stack = UnityEngine.Rendering.VolumeManager.instance.stack;
                var bloom = stack.GetComponent<UnityEngine.Rendering.Universal.Bloom>();
                Debug.Log("Street bloom / " + bloom.intensity.value);
                OpenSettings();
                yield return Capture("settings");
                Back();
                var keyboard=InputSystem.AddDevice<Keyboard>();
                controls.Isolate(keyboard);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                if (screen!="Create") throw new Exception("Keyboard submit failed");
                yield return Capture("creation");
                int initialFocus=ui.FocusIndex;
                var controller=InputSystem.AddDevice<Gamepad>();
                controls.Isolate(controller);
                InputSystem.QueueStateEvent(controller,new GamepadState().WithButton(GamepadButton.DpadRight));
                yield return null;
                InputSystem.QueueStateEvent(controller,new GamepadState());
                yield return null;
                if (ui.FocusIndex==initialFocus || ui.Focused!="+") throw new Exception("Creation focus failed / "+ui.Focused);
                Debug.Log("Gamepad focus / "+ui.Focused);
                controls.Isolate();
                InputSystem.RemoveDevice(controller);
                InputSystem.RemoveDevice(keyboard);
                game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,4,0,0,0,0});
                world.Sync(game);
                Open("HUD");
                yield return Capture("city");
                yield return CheckWalk(false);
                ToggleHud();
                yield return Capture("compact");
                Language.Preview(true);
                world.RefreshLanguage(game);
                Draw();
                yield return Capture("language-test");
                var signs=UnityEngine.Object.FindObjectsByType<TextMesh>();
                if (!signs.Any(t=>t.text=="RENOUVELER") || !signs.Any(t=>t.text=="Messager") ||
                    !ui.Labels.Contains("Show HUD") || Language.Show(Phrase.F("{0}/{1}",7,15))!="PV 7/15")
                    throw new Exception("Language change failed");
                Debug.Log("Verified localized HUD, billboard and site sign");
                Language.Preview(false);
                world.RefreshLanguage(game);
                Draw();
                yield return CheckMarketReturn();
                ToggleHud();
                Open("Guide");
                yield return Capture("guide");
                Back();
                yield return WorldView("skyline", 0, 27);
                yield return WorldView("promenade", -26, 6);
                yield return WorldView("crossing", 0, 0);
                foreach (var panel in new[]{"Sheet","Inventory","Formation"})
                {
                    Open(panel);
                    yield return Capture(panel);
                }
                Open("HUD");
                Play("move 0");
                Play("turn -1");
                yield return Capture("clinic");
                Play("turn 1");
                Play("move 0");
                Play("turn 1");
                yield return Capture("market");
                Play("move 0");
                Play("turn -1");
                yield return Capture("arms");
                S.area="1A";
                S.cell=12;
                S.facing=0;
                world.Sync(game);
                Open("HUD");
                game.Local.Single(e=>e.id=="batch0").cell=32;
                world.Sync(game);
                yield return CheckWalk(true);
                game.Local.Single(e=>e.id=="batch0").cell=42;
                world.Sync(game);
                yield return CheckWalk(true);
                foreach (string sample in new[]{"Tech","Rifle","Caster","BurnRate","Shield","Reboot","Fighter"})
                {
                    string job=sample=="Rifle"?"Tech":sample=="Reboot"?"Medic":
                        sample=="BurnRate" || sample=="Shield"?"Caster":sample;
                    game=Game.Start(data,1,"Ash",job,new[]{0,0,4,0,0,0,0});
                    if (sample=="Rifle") game.Lead.gear[0]="rifle";
                    S.area="1A";
                    S.cell=32;
                    S.facing=3;
                    world.Sync(game);
                    Play("turn 1");
                    yield return new WaitForSecondsRealtime(.7f);
                    if (job=="Caster") ToggleHud();
                    if (sample=="BurnRate") Play("cast spark batch0");
                    else if (sample=="Shield") Play("cast shell lead");
                    else if (sample=="Reboot") Play("medic lead");
                    else CombatKey(job=="Tech"?0:1);
                    yield return Capture(sample,job=="Tech"?.118f:job=="Fighter"?.195f:.16f);
                    if (Compact) ToggleHud();
                    if (job=="Fighter")
                    {
                        Open("Log");
                        journalTab=2;
                        Draw(true);
                        yield return Capture("log");
                        Back();
                    }
                }
                yield return CheckRoom("1A",13,1);
                yield return CheckRoom("vault",36,2);
                game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,4,0,0,0,0});
                world.Sync(game);
                Open("HUD");
                File.WriteAllText(path,"");
            }

            while (index<commands.Length)
            {
                string cmd=commands[index++];
                if (cmd.StartsWith("choose")) Open("Talk");
                if (cmd.StartsWith("choose") && game.Here.id=="Sol") yield return Capture("rescue");
                if (!resume && cmd=="collect" && !captured.Contains("loot"))
                {
                    yield return Capture("fall",.51f);
                    yield return Capture("remains",.84f);
                    var fallen=UnityEngine.Object.FindObjectsByType<MutantMotion>().Single(m=>m.Case);
                    if (!fallen.Case.gameObject.activeSelf || fallen.MarkerPoint.y>1.05f)
                        throw new Exception("Enemy did not settle next to its case");
                    Debug.Log("Verified collapse and recovery marker");
                    Saves.Write(game,"salvage");
                    Open("Loot");
                    yield return Capture("loot");
                }
                int count=game.Events.Count;
                Play(cmd);
                if (game.Events.Count==count) throw new Exception("Rejected "+cmd+" / "+index+" / "+note.Render());
                if (screen=="Talk") Open("HUD");
                yield return null;
                if (game.Fighting && !resume) yield return Capture("combat");
                if (S.area=="vault" && S.cell==41 && !game.Fighting)
                    yield return WorldView("specimens",90,0);
                if (game.Boss!=null && game.InFinalPhase(game.Boss))
                    yield return Capture(game.Type(game.Boss).id+"-phase",.83f);
                if (game.Foes.Any(e=>e.id=="batch7"))
                {
                    yield return Capture("surgeon");
                    if (game.Foes.Count==1 && S.cell==37) yield return WorldView("OR-9",0,0);
                }
                if (S.success && !game.Has("second")) yield return Capture("rescue-success");
                if (S.area=="vault" && S.cell==63 && screen=="HUD" && !game.Has("proof"))
                {
                    Open("Talk");
                    yield return Capture("registry");
                    Back();
                }
                if (S.area=="mile" && S.cell==45)
                {
                    Open("Talk");
                    yield return Capture("breaker");
                    Back();
                }
                if (S.area=="mile" && S.cell==42) yield return WorldView("liquidation",90,5);
                if (S.area=="vault" && game.Foes.Any(e=>e.id=="owner"))
                {
                    yield return WorldView(game.Foes.Count>1?"originals":"trustee-unit",90,0);
                    yield return Capture("trustee");
                }
                if (cmd=="continue")
                {
                    Open("Coverage");
                    yield return Capture("coverage");
                    Open("Sheet");
                    page=3;
                    Draw();
                    yield return Capture("branches");
                    Open("HUD");
                }
                if (S.area=="1A" && S.cell==42 && !game.Fighting) yield return Capture("hazard");
                if (game.Strikes.Count>0 && game.Fighting) yield return Capture(resume?"slam":"swipe",.46f);
                if (cmd=="travel" && !S.success) yield return Capture(S.area=="3"?"3A":S.area);
                if (cmd=="travel" && !S.success) yield return WorldView("bay-"+S.area,0,5);
                if (game.Foes.Any(game.WindingUp)) yield return Capture("windup");
                if (S.area=="1A" && S.cell==42 && !game.Fighting) yield return WorldView("purge",90,-9);
                if (S.area=="2A" && S.cell==22) yield return WorldView("lab",58,0);
                if (S.area=="2A" && S.cell==31) yield return Capture(game.Has("diverted")?"west-open":"west-locked");
                if (S.area=="2B" && S.cell==35) yield return WorldView("crew-entrance",180,0);
                if (S.area=="2B" && S.cell==23) yield return Capture("shift-board");
                if (S.area=="2B" && S.cell==31) yield return WorldView("night-locker",-90,0);
                if (S.area=="3" && S.cell==44 && !game.Has("rescued")) yield return WorldView("cage",0,0);
                if (S.area=="3" && S.cell==47)
                {
                    yield return WorldView("return",180,3);
                    yield return Capture("3B",.75f);
                    world.Look=Vector2.zero;
                }
                if (S.area=="3" && S.cell==27) yield return WorldView("rise",-146,7);
                if (!resume && S.area=="2A" && (game.Has("open") && S.cell==54 || game.Has("diverted") && S.cell==41))
                {
                    // Match the original 0.8.12 filename and snapshot key with the test prefix only.
                    ES3.Save("snapshot",JsonUtility.ToJson(S),"test-0813-manual.es3");
                    Saves.Write(game,"manual2");
                    ES3.Save("snapshot","{}","test-0813-manual3.es3");
                    File.WriteAllText(Path.Combine(folder,"saved.json"),JsonUtility.ToJson(S));
                    File.WriteAllText(Path.Combine(folder,"index.txt"),index.ToString());
                    File.AppendAllLines(path,game.Events);
                    Preferences.TextSize=115;
                    Preferences.FrameRate=30;
                    Preferences.Contrast=Preferences.ReducedMotion=Preferences.Muted=true;
                    Preferences.Music=60;
                    Preferences.Effects=70;
                    Preferences.Ambience=80;
                    Preferences.Save();
                    Debug.Log("Saved midway");
                    Application.Quit();
                    yield break;
                }
            }
            File.AppendAllLines(path,game.Events);
            if (!S.success || !File.ReadAllLines(path).SequenceEqual(File.ReadAllLines(Path.Combine(folder,"expected.txt"))))
                throw new Exception("Parity failed");
            Debug.Log("Verified gameplay parity");
            yield return Capture("success");
            foreach (var policy in new[]{"failure","crew"})
            {
                game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,4,0,0,0,0});
                Open("HUD");
                foreach (var cmd in File.ReadAllLines(Path.Combine(folder,policy+".txt")))
                {
                    int count=game.Events.Count;
                    Play(cmd);
                    if (game.Events.Count==count) throw new Exception(policy+" rejected "+cmd);
                    if (S.party.Count==4 && game.Foes.Count>1 && !captured.Contains("crew-targets"))
                    {
                        yield return Capture("crew-targets",.8f);
                        ToggleHud();
                        tray=true;
                        Draw();
                        yield return Capture("crew-targets-compact");
                        ToggleHud();
                    }
                    if (S.party.Count==4 && game.Fighting && !captured.Contains("party-combat"))
                    {
                        yield return Capture("party-combat");
                        ToggleHud();
                        tray=true;
                        Draw();
                        yield return Capture("compact-party");
                        ToggleHud();
                    }
                    if (S.party.Count==4 && !captured.Contains("crew"))
                    {
                        yield return Capture("full-party");
                        Open("Formation");
                        yield return Capture("crew");
                        Contact(S.party[1]);
                        yield return Capture("favor");
                        Open("Sheet");
                        page=1;
                        Draw();
                        yield return Capture("gear");
                        Back();
                    }
                    if (game.Here?.kind=="shop" && !captured.Contains("shop"))
                    {
                        Open("Shop");
                        yield return Capture("shop");
                        Back();
                    }
                    yield return null;
                }
                if (!game.Over || S.success!=(policy=="crew")) throw new Exception("Unexpected result "+policy);
                if (!S.success)
                {
                    yield return Capture("failure");
                    OpenFeedback();
                    yield return Capture("bug-report");
                    Back();
                    OpenCredits();
                    yield return Capture("credits-default");
                    Back();
                    if (screen!="Result" || !ui.Labels.Contains("Load game")) throw new Exception("Lost failure options");
                    Back();
                    if (screen!="Menu" || S.area!="city" || game.Over) throw new Exception("Lost title backdrop");
                }
                Debug.Log("Verified "+policy);
            }
            Application.Quit();
        }
    }
}
#endif
