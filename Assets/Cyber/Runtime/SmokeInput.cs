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

        IEnumerator Press(string prefix, int n=0)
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

        IEnumerator Command(string command)
        {
            string[] parts=command.Split(' ');
            if (parts[0]=="ability" || parts[0]=="attack")
            {
                int remaining=game.Foes.Count;
                while (game.Foes[target%game.Foes.Count].id!=parts[1])
                {
                    if (--remaining<=0) throw new Exception("Missing target "+parts[1]);
                    yield return Press(game.Type(game.Foes[target%game.Foes.Count]).name);
                }
            }
            if (parts[0]=="choose")
            {
                yield return Press(game.Here.name);
                if (game.Here.id=="Sol") yield return Capture("rescue");
                yield return Press(game.Here.choices[int.Parse(parts[1])].label);
                if (screen=="Talk") yield return Press("Back");
            }
            else if (command=="continue") yield return Press("Follow Sol");
            else if (parts[0]=="move") yield return Press(new[]{"FWD",">","BACK","<"}[int.Parse(parts[1])]);
            else if (parts[0]=="attack") yield return Press("Attack");
            else if (parts[0]=="defend") yield return Press("Defend");
            else if (parts[0]=="vent") yield return Press("Vent");
            else if (parts[0]=="ability") yield return Press("Breach");
            else if (parts[0]=="travel") yield return Press(game.Here.name);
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
                }
                yield return Press("Back");
            }
            else throw new Exception("Unsupported fixture command "+command);
        }

        IEnumerator InputRoute(string method, string[] commands)
        {
            if (method=="touch") touch=InputSystem.AddDevice<Touchscreen>();
            else if (method=="pad") pad=InputSystem.AddDevice<Gamepad>();
            else keys=InputSystem.AddDevice<Keyboard>();
            controls.Isolate((InputDevice)touch ?? (InputDevice)pad ?? keys);
            yield return null;
            yield return Capture("menu");
            yield return Press("New game");
            yield return Capture("creation");
            foreach (int point in Enumerable.Range(0,data.Points)) yield return Press("+",2);
            yield return Press("Enter Arrears");
            yield return Capture("city");
            foreach (string panel in new[]{"Field guide","Coverage"})
            {
                yield return Press(panel);
                yield return Capture(panel=="Coverage"?"coverage":"guide");
                yield return Press("Back");
            }
            foreach (string panel in new[]{"Sheet","Inventory","Formation"})
            {
                yield return Press(panel);
                yield return Capture(panel);
                yield return Press("Back");
            }
            foreach (string command in commands)
            {
                yield return Command(command);
                if (game.Fighting) yield return Capture("combat");
                if (game.Foes.Any(e=>e.id=="batch7")) yield return Capture("surgeon");
                if (S.success && !game.Has("second")) yield return Capture("rescue-success");
                if (command=="travel" && !S.success) yield return Capture(S.area=="3"?"3A":S.area);
                if (S.area=="3" && S.cell==47) yield return Capture("3B");
            }
            if (!S.success || !game.Events.SequenceEqual(File.ReadAllLines(Path.Combine(folder,"expected.txt"))))
                throw new Exception("Device replay mismatch");
            yield return Capture("success");
            yield return Press("Main menu");
            yield return Press("New game");
            if (screen!="Create" || !ui.Labels.Contains("Fighter")) throw new Exception("Cannot replay from ending");
            Debug.Log("Verified full input route / "+method);
            Application.Quit();
        }
    }
}
#endif
