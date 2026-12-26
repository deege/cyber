#if CYBER_SMOKE
using System;
using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Cyber
{
    /// <summary>Drive the actual bindings and buttons in the local instrumented player.</summary>
    internal sealed partial class Shell
    {
        Touchscreen touch;
        Keyboard keys;
        Gamepad pad;
        int touchId;

        IEnumerator Press(string prefix,int n=0)
        {
            yield return PressButton(prefix,n);
            if (!coverVisible) yield break;
            yield return Capture("transfer-"+coverArea,.28f);
            if (coverVisible)
            {
                int events=game.Events.Count;
                yield return PressButton("Skip",0);
                if (coverVisible || game.Events.Count!=events) throw new Exception("Transfer skip affected the game");
                Debug.Log("Verified transfer skip / "+S.area);
            }
        }

        IEnumerator PressButton(string prefix,int n)
        {
            var matches = ui.Labels.Select((text,i)=>(text,i)).Where(b=>b.text.StartsWith(prefix,StringComparison.Ordinal)).ToList();
            if (matches.Count<=n)
                throw new Exception($"{screen}: missing {prefix} / {string.Join(",",ui.Labels)}");
            var button=matches[n];
            if (touch!=null)
            {
                var pos=ui.ButtonCenter(button.text,n);
                var state=new TouchState { touchId=++touchId, phase=UnityEngine.InputSystem.TouchPhase.Began, position=pos };
                InputSystem.QueueStateEvent(touch,state);
                yield return null;
                state.phase=UnityEngine.InputSystem.TouchPhase.Ended;
                InputSystem.QueueStateEvent(touch,state);
                yield return null;
                yield break;
            }
            int limit=30;
            while (ui.FocusIndex!=button.i && --limit>0) yield return KeyPress(false);
            if (limit==0) throw new Exception("Focus cycle failed");
            yield return KeyPress(true);
        }

        IEnumerator KeyPress(bool submit)
        {
            if (keys!=null) InputSystem.QueueStateEvent(keys,new KeyboardState(submit?Key.Enter:Key.Tab));
            else InputSystem.QueueStateEvent(pad,submit?new GamepadState().WithButton(GamepadButton.South):
                new GamepadState {rightTrigger=1});
            yield return null;
            if (keys!=null) InputSystem.QueueStateEvent(keys,new KeyboardState());
            else InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
        }

        /// <summary>Change targets in each layout, then restore the original before continuing the replay.</summary>
        IEnumerator CheckTargets()
        {
            var first=Mark;
            var other=game.Foes.First(e=>e!=first);
            int events=game.Events.Count;
            string state=JsonUtility.ToJson(S);
            yield return Press(TargetName(other).Render());
            if (Mark!=other) throw new Exception("Direct selection failed");
            yield return Capture("targets",.75f);
            yield return CheckWorldTarget(first);
            yield return Press("Inspect");
            yield return Capture("inspect");
            yield return Press("Back");
            yield return CompactInput();
            yield return Press("Actions");
            yield return Press("Inspect");
            yield return Press("Back");
            yield return Press(TargetName(first).Render());
            if (Mark!=first) throw new Exception("Compact selection failed");
            yield return Capture("targets-compact",.75f);
            if (CanScreenshot) yield return CheckCameraButton();
            yield return CheckWorldTarget(other);
            if (touch==null)
            {
                yield return Shortcut(Key.T,GamepadButton.LeftTrigger);
                if (Mark==first) throw new Exception("Target shortcut failed");
                yield return Press(TargetName(first).Render());
            }
            yield return CompactInput();
            if (Mark!=first || events!=game.Events.Count || state!=JsonUtility.ToJson(S))
                throw new Exception("Targeting changed the turn");
            Debug.Log("Verified target buttons and turn preservation");
        }

        /// <summary>Exercise actual input events against the opponent's rendered torso in both camera layouts.</summary>
        IEnumerator CheckWorldTarget(Mutant target)
        {
            var original=Mark;
            var point=world.Torso(target);
            if (pad!=null)
            {
                var direction=(point-world.Torso(original)).normalized;
                yield return Stick(-direction,false);
                if (Mark!=original) throw new Exception("Flick wrapped past screen edge");
                yield return Stick(direction,true);
                if (Mark!=original) throw new Exception("Free look selected a target");
                yield return Stick(direction,false);
            }
            else
            {
                Mouse mouse=null;
                if (keys!=null)
                {
                    mouse=InputSystem.AddDevice<Mouse>();
                    controls.Isolate(keys,mouse);
                }
                yield return PointAt(mouse,point,true);
                if (Mark!=original) throw new Exception("Drag selected a target");
                yield return PointAt(mouse,world.Torso(target),false);
                if (mouse!=null)
                {
                    controls.Isolate(keys);
                    InputSystem.RemoveDevice(mouse);
                }
            }
            if (Mark!=target) throw new Exception("World targeting failed / compact="+Compact);
            yield return Press(TargetName(original).Render());
            Debug.Log("Verified world targeting and free look / compact="+Compact);
        }

        IEnumerator Stick(Vector2 direction,bool hold)
        {
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=direction});
            yield return null;
            if (hold)
            {
                yield return new WaitForSecondsRealtime(.28f);
                if (world.Look.sqrMagnitude<.01f) throw new Exception("Hold lost free look");
            }
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
            if (hold) yield return new WaitForSecondsRealtime(.16f);
        }

        IEnumerator PointAt(Mouse mouse,Vector2 point,bool drag)
        {
            int id=++touchId;
            void Send(UnityEngine.InputSystem.TouchPhase phase)
            {
                if (mouse!=null)
                    InputSystem.QueueStateEvent(mouse,new MouseState {position=point}.WithButton(MouseButton.Left,
                        phase!=UnityEngine.InputSystem.TouchPhase.Ended));
                else InputSystem.QueueStateEvent(touch,new TouchState {touchId=id,position=point,phase=phase});
            }
            Send(UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            if (drag)
            {
                if (mouse==null) yield return new WaitForSecondsRealtime(.42f);
                point.x+=Screen.height*.12f;
                Send(UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                if (world.Look.sqrMagnitude<.01f) throw new Exception("Drag lost free look");
            }
            Send(UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            if (drag) yield return new WaitForSecondsRealtime(.1f);
        }

        IEnumerator Command(string command)
        {
            string[] parts=command.Split(' ');
            if (parts[0]=="ability" || parts[0]=="attack")
            {
                var enemy=game.Foes.Single(e=>e.id==parts[1]);
                if (Mark!=enemy) yield return Press(TargetName(enemy).Render());
                if (Mark!=enemy) throw new Exception("Wrong target "+parts[1]);
            }
            if (parts[0]=="choose")
            {
                if (Compact && touch==null) yield return Shortcut(Key.Space,GamepadButton.West);
                else yield return Press(game.Here.name);
                if (game.Here.id=="Sol") yield return Capture("rescue");
                if (game.Here.id is "primer" or "clock" or "manifold" or "nightshift")
                    yield return Capture(game.Here.id+"-dialogue");
                yield return Press(game.Here.choices[int.Parse(parts[1])].label);
                if (game.Here.id=="bill") yield return Capture("denied");
                if (screen=="Talk") yield return Press("Back");
            }
            else if (command=="collect")
            {
                if (!captured.Contains("loot"))
                {
                    yield return CompactInput();
                    yield return Press("Search");
                    yield return Press("Back");
                    yield return Capture("remains",.9f);
                    yield return CompactInput();
                }
                yield return Press("Search");
                yield return Capture(game.Receipt().Sources.Count>1?"loot-group":"loot");
                yield return Press("Collect");
            }
            else if (command=="continue") yield return Press("Follow Sol");
            else if (parts[0]=="move") yield return Press(new[]{"FWD",">","BACK","<"}[int.Parse(parts[1])]);
            else if (parts[0]=="attack") yield return Press("Attack");
            else if (parts[0]=="defend") yield return Press("Defend");
            else if (parts[0]=="vent") yield return Press("Vent");
            else if (parts[0]=="ability") yield return Press("Breach");
            else if (parts[0]=="travel") yield return Press(game.Here.name);
            else if (command=="equip lead treads")
            {
                yield return Press("Inventory");
                yield return Press("Gear");
                yield return Press(data.Items["treads"].name);
                yield return Capture("treads");
                yield return Press("Equip");
                yield return Press("Back");
            }
            else if (parts[0]=="use")
            {
                yield return Press("Inventory");
                yield return Press(parts[2]=="patch"?"ClotCo":"Ampoule");
                yield return Press("Use on");
            }
            else if (parts[0]=="raise" || parts[0]=="train")
            {
                yield return Press("Sheet");
                if (parts[0]=="raise") yield return Press("+");
                else
                {
                    yield return Press(Stats.Training.Contains(parts[2])?"Training":"Branches");
                    yield return Press(parts[2]);
                    if (!Stats.Training.Contains(parts[2])) yield return Capture("tree");
                }
                yield return Press("Back");
            }
            else throw new Exception("Unsupported fixture command "+command);
        }

        /// <summary>Keep the extra turns out of the recorded campaign and its expected event list.</summary>
        IEnumerator CheckSwipeTurns()
        {
            var live=game;
            game=Preview();
            world.Sync(game,true);
            Open("HUD");
            var center=new Vector2(Screen.width*.33f,Screen.height*.5f);
            int cell=S.cell;
            foreach (bool compact in new[]{false,true})
            {
                if (Compact!=compact) ToggleHud();
                int turns=S.turns;
                yield return Swipe(center,Vector2.left);
                if (S.facing!=3 || S.cell!=cell || S.turns!=turns+1) throw new Exception("Left swipe failed");
                yield return Swipe(center,Vector2.right,true);
                if (S.facing!=0 || S.cell!=cell || S.turns!=turns+2) throw new Exception("Fast right swipe failed");
                yield return PointAt(null,center,true);
                if (S.turns!=turns+2) throw new Exception("Free look consumed a turn");
            }
            ToggleHud();
            game=live;
            world.Sync(game,true);
            Open("HUD");
            Debug.Log("Verified touch turns and held free look in both HUD layouts");
        }

        IEnumerator Swipe(Vector2 origin,Vector2 direction,bool singleFrame=false)
        {
            var state=new TouchState { touchId=++touchId, position=origin, phase=UnityEngine.InputSystem.TouchPhase.Began };
            InputSystem.QueueStateEvent(touch,state);
            if (!singleFrame)
            {
                yield return null;
                state.position+=direction*(Screen.height*.12f);
                state.phase=UnityEngine.InputSystem.TouchPhase.Moved;
                InputSystem.QueueStateEvent(touch,state);
                yield return null;
            }
            state.position=origin+direction*(Screen.height*.18f);
            state.phase=UnityEngine.InputSystem.TouchPhase.Ended;
            InputSystem.QueueStateEvent(touch,state);
            yield return null;
        }

        IEnumerator CompactInput(bool step=false)
        {
            bool initial=Compact;
            int cell=S.cell;
            if (touch!=null && !step) yield return Press(Compact?"Show HUD":"Hide HUD");
            else if (touch!=null) yield return Swipe(new Vector2(Screen.width*.25f,Screen.height*.1f),Vector2.up);
            else
            {
                if (keys!=null) InputSystem.QueueStateEvent(keys,new KeyboardState(step?Key.W:Key.H));
                else InputSystem.QueueStateEvent(pad,step?new GamepadState {leftStick=Vector2.up}:
                    new GamepadState().WithButton(GamepadButton.LeftStick));
                yield return null;
                if (keys!=null) InputSystem.QueueStateEvent(keys,new KeyboardState());
                else InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
            }
            if (step?S.cell!=cell+10:Compact==initial) throw new Exception("Compact input failed / step="+step);
        }

        /// <summary>Exercise direct action shortcuts independently of controller focus.</summary>
        IEnumerator Shortcut(Key key,GamepadButton button)
        {
            if (keys!=null) InputSystem.QueueStateEvent(keys,new KeyboardState(key));
            else InputSystem.QueueStateEvent(pad,button==GamepadButton.LeftTrigger?
                new GamepadState {leftTrigger=1}:new GamepadState().WithButton(button));
            yield return null;
            if (keys!=null) InputSystem.QueueStateEvent(keys,new KeyboardState());
            else InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
        }

        /// <summary>Opening and dismissing the bill and switching guidance must not commit a dialogue choice.</summary>
        IEnumerator CheckOrientation()
        {
            if (screen!="Talk" || !ShowingHints || ui.Focused!="Cancel Life™" ||
                hintTouch!=(touch!=null) || hintPad!=(pad!=null))
                throw new Exception("Wrong invoice, focus or input hints");
            yield return Capture("invoice");
            if (keys!=null)
            {
                var alternate=InputSystem.AddDevice<Gamepad>();
                controls.Isolate(keys,alternate);
                InputSystem.QueueStateEvent(alternate,new GamepadState().WithButton(GamepadButton.DpadLeft));
                yield return null;
                InputSystem.QueueStateEvent(alternate,new GamepadState());
                yield return null;
                if (!hintPad || ui.Focused!="Back") throw new Exception("Controller hints or focus lost");
                yield return KeyPress(false);
                if (hintPad || hintTouch || ui.Focused!="Cancel Life™") throw new Exception("Keyboard hints or focus lost");
                controls.Isolate(keys);
                InputSystem.RemoveDevice(alternate);
                Debug.Log("Verified live prompt switching");
            }
            yield return Press("Back");
            yield return Press("Pause");
            yield return Press("Guided opening");
            yield return Press("Resume");
            if (ShowingHints || S.turns!=0 || game.Has("refused")) throw new Exception("Skip changed progress");
            yield return Press("Pause");
            yield return Press("Guided opening");
            yield return Press("Resume");
            var start=Saves.Read(data,"auto").S;
            if (!ShowingHints || !start.guided || start.journal.Count!=0 || start.credits!=1)
                throw new Exception("Guided save mismatch");
            Debug.Log("Verified invoice, guidance toggle and save");
        }

        /// <summary>Drive live settings with the selected device and keep the enlarged UI for the full route.</summary>
        IEnumerator CheckSettings()
        {
            yield return Press("Settings");
            if (Application.targetFrameRate!=Preferences.DefaultRate) throw new Exception("Unexpected default frame rate");
            yield return Press("Frame rate");
            if (Application.targetFrameRate==Preferences.DefaultRate) throw new Exception("Frame rate did not apply");
            Preferences.Load();
            if (Preferences.FrameRate!=90-Preferences.DefaultRate) throw new Exception("Frame rate did not persist");
            yield return Press("Frame rate");
            if (Preferences.ScreenshotIcon || ui.Labels.Any(s=>s.StartsWith("Screenshot icon"))!=CanScreenshot)
                throw new Exception("Wrong platform or default for the screenshot icon");
            if (CanScreenshot) yield return Press("Screenshot icon");
            yield return Press("Text size +");
            yield return Press("Text size +");
            yield return Press("High contrast");
            yield return Press("Reduce motion");
            yield return Press("Sound");
            yield return Press("Music -");
            yield return Press("Effects -");
            yield return Press("Ambience -");
            yield return Press("Ambience -");
            yield return Capture("settings");
            Preferences.Load();
            if (Preferences.ScreenshotIcon!=CanScreenshot || Preferences.TextSize!=130 || !Preferences.Contrast || !Preferences.ReducedMotion ||
                !Preferences.Muted || Preferences.Music!=90 || Preferences.Effects!=90 || Preferences.Ambience!=80)
                throw new Exception("Settings controls or persistence failed");
            yield return Press("Sound");
            var sources=UnityEngine.Object.FindObjectsByType<AudioSource>();
            float Gain(string clip) => sources.First(a=>a.clip && a.clip.name==clip).volume;
            if (Preferences.Muted || AudioListener.volume!=0 || !Mathf.Approximately(chime.volume,.22f*.9f) ||
                !Mathf.Approximately(Gain("Traffic"),.26f*.8f) || !Mathf.Approximately(Gain("Arrears"),.21f*.9f))
                throw new Exception("Live audio mix or smoke mute failed");
            yield return Press("Back");
            if (screen!="Menu") throw new Exception("Settings return failed");
            Debug.Log("Verified settings and live mix under mute");
        }

        IEnumerator CheckRefill()
        {
            var title=game;
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            S.cell=33;
            S.credits=9;
            world.Sync(game);
            Open("Shop");
            yield return Press(data.Items["rifle"].name);
            yield return Capture("rifle-shop");
            if (ui.Labels.Any(s=>s.StartsWith("Buy   /"))) throw new Exception("Unaffordable purchase enabled");
            yield return Press(data.Items["round"].name);
            yield return Capture("refill");
            yield return Press("Buy 6");
            if (S.credits!=0 || S.bag.Count(i=>i=="round")!=6) throw new Exception("Refill failed");
            S.bag.AddRange(new[]{"mesh","shock","rifle","gun"});
            Open("Inventory");
            yield return Capture("full-hp");
            if (ui.Labels.Any(s=>s.StartsWith("Use on"))) throw new Exception("Healing enabled at full HP");
            yield return Press("Next");
            yield return Capture("rifle-swap");
            if (itemId!="rifle" || !Person.gear.Contains("plate")) throw new Exception("Preview changed loadout");
            yield return Press("Equip on");
            if (page!=1 || itemId!="gun" || !Person.gear.Contains("rifle") || Person.gear.Contains("plate"))
                throw new Exception("Two-handed swap lost page or kept shield");
            yield return Capture("after-swap");
            game=title;
            world.Sync(game);
            Open("Menu");
            Debug.Log("Verified shop refill, supply limits and two-handed swap");
        }

        /// <summary>With three targets, Shift+T and T must select different neighbors.</summary>
        IEnumerator CheckReverseCycle()
        {
            var title=game;
            game=Preview();
            S.area="mile";
            S.cell=42;
            game.Local.Single(e=>e.id=="collector").cell=43;
            if (!game.Act("turn 1") || game.Foes.Count!=3) throw new Exception("Missing three-target encounter");
            world.Sync(game);
            Open("HUD");
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.LeftShift,Key.T));
            yield return null;
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return null;
            if (Mark!=game.Foes[2]) throw new Exception("Reverse cycle failed");
            yield return Shortcut(Key.T,GamepadButton.LeftTrigger);
            if (Mark!=game.Foes[0]) throw new Exception("Forward cycle failed");
            game=title;
            world.Sync(game);
            Open("Menu");
        }

        IEnumerator CheckMusic(bool warning)
        {
            yield return new WaitForSecondsRealtime(1.6f);
            var music=UnityEngine.Object.FindObjectsByType<AudioSource>().First(a=>a.clip && a.clip.name=="Collection");
            float expected=warning?.34f*.55f:0;
            if (!Mathf.Approximately(music.volume,expected*Preferences.Music*.01f) || AudioListener.volume!=0)
                throw new Exception("Combat mix or mute failed");
            Debug.Log("Verified combat music under mute / warning "+warning);
        }

        /// <summary>Sample the crew replay at maximum text size without writing campaign checkpoints.</summary>
        IEnumerator CheckLayouts()
        {
            game=Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            foreach (string command in File.ReadLines(Path.Combine(folder,"crew.txt")))
            {
                if (!game.Act(command)) throw new Exception("Crew replay rejected "+command);
                string label=S.area=="city" && S.cell==22 && S.party.Count==1 ? "city" :
                    command=="buy mesh" ? "compare" :
                    S.area=="1A" && S.cell==42 && !game.Fighting ? "hazard" :
                    game.Foes.Any(game.WindingUp) && !captured.Contains("warning") ? "warning" :
                    S.party.Count<4 || game.Over ? null :
                    game.Fighting ? game.Foes.Count>1 ? "group" : "battle" :
                    game.MapAvailable ? "party-map" : "party-route";
                if (label==null || captured.Contains(label)) continue;
                world.Sync(game);
                Open("HUD");
                int turn=S.turns;
                if (label=="compare")
                {
                    Open("Inventory");
                    yield return Press("Implant");
                    if (itemId!="mesh") throw new Exception("Missing implant comparison");
                }
                yield return Capture(label);
                if (label is "city" or "party-map" or "party-route")
                {
                    yield return Press("Field guide");
                    yield return Capture(label+"-guide");
                    if (game.MapAvailable)
                    {
                        yield return Press("Controls");
                        yield return Capture("controls");
                        yield return Press("Route");
                    }
                    yield return Press("Back");
                    if (ui.Focused!="Field guide") throw new Exception("Lost map focus");
                }
                if (label=="group")
                {
                    var target=Mark;
                    yield return Press("Inspect");
                    yield return Capture("inspect");
                    yield return Press("Back");
                    if (game.Actor.programs.Count>0)
                    {
                        yield return Press("Nano");
                        yield return Capture("programs");
                        yield return Press("Back");
                    }
                    yield return Press("Hide HUD");
                    yield return Press("Actions");
                    yield return Capture("group-compact");
                    yield return Press("Show HUD");
                    if (Mark!=target) throw new Exception("Lost combat target");
                }
                if (S.turns!=turn) throw new Exception("Layout check spent a turn");
            }
            if (!S.success || !captured.Contains("party-map") || !captured.Contains("group-compact"))
                throw new Exception("Incomplete crew layout replay");
            Debug.Log("Verified crew layouts");
            Application.Quit();
        }

        IEnumerator InputRoute(string method, string[] commands)
        {
            if (method=="touch") touch=InputSystem.AddDevice<Touchscreen>();
            else if (method=="pad") pad=InputSystem.AddDevice<Gamepad>();
            else if (method=="keyboard") keys=InputSystem.AddDevice<Keyboard>();
            else throw new ArgumentException("Unknown CYBER_INPUT device: "+method);
#if UNITY_IOS && !UNITY_EDITOR
            if (CanScreenshot) throw new Exception("Unexpected iOS screenshot support");
#else
            if (!CanScreenshot) throw new Exception("Missing desktop screenshot support");
#endif
            controls.Isolate((InputDevice)touch ?? (InputDevice)pad ?? keys);
            yield return null;
            yield return Capture("menu");
            yield return CheckSettings();
            yield return CheckRefill();
            if (keys!=null) yield return CheckReverseCycle();
            if (Environment.GetEnvironmentVariable("CYBER_UI")=="1") { yield return CheckLayouts(); yield break; }
            yield return CheckCredits();
            yield return CheckReport();
            yield return Press("New game");
            yield return Capture("creation");
            foreach (int point in Enumerable.Range(0,data.Points)) yield return Press("+",2);
            yield return Press("Enter Arrears");
            if (screen=="Slots") yield return Press("Start new run");
            yield return CheckOrientation();
            yield return Press("Pause");
            if (ui.Labels.Contains("Screenshot")!=CanScreenshot) throw new Exception("Unexpected Pause capture controls");
            yield return Capture("pause");
            yield return CheckReport();
            yield return Press("Settings");
            yield return Press("Back");
            if (screen!="Pause" || S.turns!=0) throw new Exception("Lost paused state");
            yield return Press("Resume");
            yield return Capture("city");
            if (CanScreenshot) yield return CheckCameraButton();
            else if (ui.Labels.Contains("Screenshot")) throw new Exception("Unexpected mobile camera");
            foreach (string panel in new[]{"Field guide","Coverage"})
            {
                yield return Press(panel);
                yield return Capture(panel=="Coverage"?"coverage":"guide");
                if (panel=="Field guide")
                {
                    yield return Press("Controls");
                    if (page!=1 || ui.Focused!="Controls") throw new Exception("Lost guide tab focus");
                    yield return Capture("controls");
                    yield return Press("Route");
                    if (page!=0 || ui.Focused!="Route") throw new Exception("Lost route tab focus");
                }
                yield return Press("Back");
                if (screen!="HUD" || ui.Focused!=panel || S.turns!=0) throw new Exception("Lost HUD focus or spent a turn");
            }
            foreach (string panel in new[]{"Sheet","Inventory","Formation","Log"})
            {
                yield return Press(panel);
                yield return Capture(panel);
                yield return Press("Back");
            }
            if (touch!=null) yield return CheckSwipeTurns();
            yield return CompactInput();
            yield return Capture("compact");
            yield return Command(commands[0]);
            yield return Capture("compact-step");
            yield return CompactInput(true);
            if (world.Moving) throw new Exception("Camera still interpolating");
            yield return CompactInput();
            yield return Capture("movement");
            bool first=true, checkedRelease=false;
            foreach (string command in commands.Skip(2))
            {
                if (first && game.Fighting && command.StartsWith("ability"))
                {
                    first=false;
                    yield return CompactInput();
                    yield return Press("Actions");
                    if (!ui.Focused.StartsWith("Attack",StringComparison.Ordinal))
                        throw new Exception("Tray did not focus the available attack");
                    if (pad!=null)
                    {
                        InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadRight));
                        yield return null;
                        InputSystem.QueueStateEvent(pad,new GamepadState());
                        yield return null;
                        if (!ui.Focused.StartsWith("Breach",StringComparison.Ordinal))
                            throw new Exception("D-pad could not reach Breach");
                    }
                    yield return Capture("quick");
                    yield return Press("Hide Actions");
                    if (ui.Focused!="Actions") throw new Exception("Lost tray toggle focus");
                    yield return Capture("quick-attack");
                    yield return Press("Actions");
                    if (keys!=null) yield return Shortcut(Key.Digit2,GamepadButton.South);
                    else yield return Command(command);
                    yield return Capture("hit",.11f);
                    yield return CompactInput();
                }
                else yield return Command(command);
                if (S.area=="city" && S.cell==32 && game.Has("flyer")) yield return Capture("recruitment");
                if (game.Here?.id=="hatch") yield return Capture("hatch");
                if (game.Here?.id is "primer" or "manifold" or "sluice" or "clock")
                    yield return Capture(game.Here.id+(command.StartsWith("choose")?"-after":"-before"));
                if (S.area=="2B" && S.cell==23) yield return Capture("shift-board");
                if (S.area=="1A" && S.won==1 && game.Searchable.Any()) yield return Capture("recovery");
                if (S.area=="2A" && ShowingHints) throw new Exception("Guidance followed player downstairs");
                if (game.Foes.Count>1 && !captured.Contains("targets"))
                {
                    yield return CheckTargets();
                    yield return Press("Log");
                    yield return Capture("objectives");
                    yield return Press("Dialogue");
                    yield return Capture("dialogue");
                    yield return Press("Activity");
                    yield return Press("Back");
                }
                if (game.Boss!=null && game.InFinalPhase(game.Boss)) yield return Capture(game.Type(game.Boss).id+"-phase",.7f);
                if (game.Foes.Any(game.WindingUp) && !captured.Contains("charge"))
                {
                    yield return CheckMusic(true);
                    yield return Capture("charge");
                }
                if (command=="collect" && captured.Contains("charge") && !checkedRelease)
                {
                    yield return CheckMusic(false);
                    checkedRelease=true;
                }
                if (game.Fighting) yield return Capture("combat");
                if (game.Foes.Any(e=>e.id=="batch7")) yield return Capture("surgeon");
                if (S.success && !game.Has("second")) yield return Capture("rescue-success");
                if (command=="travel" && !S.success) yield return Capture(S.area=="3"?"3A":S.area);
                if (S.area=="3" && S.cell==47) yield return Capture("3B");
            }
            if (!checkedRelease) throw new Exception("Missing combat mix check");
            if (!S.success || !game.Events.SequenceEqual(File.ReadAllLines(Path.Combine(folder,"expected.txt"))))
                throw new Exception("Device replay mismatch");
            yield return Capture("success");
            yield return CheckReport();
            yield return Press("Credits");
            yield return Press("Back");
            if (screen!="Result") throw new Exception("Lost result");
            yield return Press("Main menu");
            yield return Press("Settings");
            yield return Press("Restore defaults");
            if (Application.targetFrameRate!=Preferences.DefaultRate || Preferences.ScreenshotIcon ||
                Preferences.TextSize!=100 || Preferences.Contrast || Preferences.ReducedMotion ||
                Preferences.Muted || Preferences.Music!=100 || Preferences.Effects!=100 || Preferences.Ambience!=100)
                throw new Exception("Restore defaults failed");
            yield return Press("Back");
            yield return Press("New game");
            if (screen!="Create" || !ui.Labels.Contains("Fighter")) throw new Exception("Cannot replay from ending");
            yield return Press("Guided opening");
            foreach (int point in Enumerable.Range(0,data.Points)) yield return Press("+",2);
            string before=JsonUtility.ToJson(Saves.Read(data,"auto").S);
            yield return Press("Enter Arrears");
            yield return Capture("protect-run");
            yield return Press("Cancel");
            if (screen!="Create" || before!=JsonUtility.ToJson(Saves.Read(data,"auto").S))
                throw new Exception("Cancelled game replaced autosave");
            yield return Press("Enter Arrears");
            yield return Press("Start new run");
            if (screen!="HUD" || ShowingHints || game.Has("refused")) throw new Exception("Skipped opening failed");
            yield return Press("Life™ billing");
            yield return Press("Cancel Life™");
            if (!game.Has("refused")) throw new Exception("Skipped opening blocked progression");
            Debug.Log("Verified unguided opening");
            if (screen=="Talk") yield return Press("Back");
            if (ui.Labels.Contains("Screenshot")) throw new Exception("Camera visible after restoring defaults");
            if (CanScreenshot) yield return CheckScreenshot();
            yield return CheckSlots();
            string result="Verified full input route / "+method;
            File.WriteAllText(Path.Combine(folder,"input.txt"),result);
            Debug.Log(result);
#if UNITY_IOS && !UNITY_EDITOR
            Screen.sleepTimeout=SleepTimeout.SystemSetting;
#endif
            Application.Quit();
        }
    }
}
#endif
