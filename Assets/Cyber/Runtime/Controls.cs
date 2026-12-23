using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cyber
{
    /// <summary>Reuse project movement, pointer and UI maps. Bind discrete turns and shortcuts separately.</summary>
    internal sealed class Controls : IDisposable
    {
        readonly InputActionAsset actions = UnityEngine.Object.Instantiate(InputSystem.actions);
        readonly InputActionMap keys = new("Cyber");
        readonly InputAction left, right, pause, press, accept, bag, sheet, rows, pad, cycle, toggle, enemy;
        readonly InputAction[] combat = new InputAction[6];
        Vector2 last;
        bool looking, moved, navigated, swiping;

        internal Controls()
        {
            left = Bind("Left","q","leftShoulder");
            right = Bind("Right","e","rightShoulder");
            accept = Bind("Use","space","buttonWest");
            pause = Bind("Pause","escape","start");
            bag = Bind("Bag","i","buttonNorth");
            sheet = Bind("Sheet","c","select");
            rows = Bind("Rows","f","rightStickPress");
            cycle = Bind("Cycle","tab","rightTrigger");
            toggle = Bind("HUD","h","leftStickPress");
            enemy = Bind("Target","t","leftTrigger");
            for (int i=0;i<combat.Length;i++)
                combat[i]=keys.AddAction("Combat"+i,InputActionType.Button,"<Keyboard>/"+(i+1));
            pad = keys.AddAction("Focus",InputActionType.Value,"<Gamepad>/dpad");
            press = keys.AddAction("Press",InputActionType.Button,"<Pointer>/press");
            keys.Enable();
            actions.Enable();
        }

        InputAction Bind(string name, string key, string gamepad)
        {
            var a = keys.AddAction(name,InputActionType.Button,"<Keyboard>/" + key);
            a.AddBinding("<Gamepad>/" + gamepad);
            return a;
        }

#if CYBER_SMOKE
        /// <summary>Only injected test devices should submit during an unattended local replay.</summary>
        internal void Isolate(params InputDevice[] devices)
        {
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            actions.devices=devices;
            keys.devices=devices;
        }
#endif

        internal void Poll(Shell shell, Portal ui, District world, bool hud)
        {
            Vector2 pos = actions["UI/Point"].ReadValue<Vector2>();
            if (press.WasPressedThisFrame())
            {
                last = pos;
                bool free=!ui.Click(pos) && hud;
                swiping=free && shell.Compact && (pos.y<Screen.height*.34f || pos.y>Screen.height*.66f);
                looking=free && !swiping;
                return;
            }
            if (!press.IsPressed()) looking=swiping=false;
            if (swiping && hud && shell.Compact)
            {
                Vector2 drag=pos-last;
                if (drag.magnitude<Screen.height*.08f) return;
                swiping=false;
                if (last.y>Screen.height*.66f)
                {
                    if (Mathf.Abs(drag.x)>Mathf.Abs(drag.y)) shell.Play(drag.x>0?"turn 1":"turn -1");
                }
                else shell.Play("move "+Direction(drag));
                return;
            }
            Vector2 look = actions["Player/Look"].activeControl?.device is Gamepad ?
                actions["Player/Look"].ReadValue<Vector2>() : Vector2.zero;
            if (hud && (looking || look.sqrMagnitude > .01f))
            {
                var v = world.Look + (looking ? (pos-last)*100/Screen.height : look*150*Time.unscaledDeltaTime);
                world.Look = new(Mathf.Clamp(v.x,-115,115), Mathf.Clamp(v.y,-62,62));
                last = pos;
            }
            else world.Look = Vector2.MoveTowards(world.Look,Vector2.zero,Time.unscaledDeltaTime*350);

            if (pause.WasPressedThisFrame() || actions["UI/Cancel"].WasPressedThisFrame()) { shell.Back(); return; }
            var walk = actions["Player/Move"].ReadValue<Vector2>();
            var nav = hud ? pad.ReadValue<Vector2>() : actions["UI/Navigate"].ReadValue<Vector2>();
            if (nav.magnitude < .4f) navigated = false;
            if (walk.magnitude < .4f) moved = false;
            if (!navigated && nav.magnitude > .6f)
            {
                navigated = true;
                ui.Navigate(nav);
                return;
            }
            if (cycle.WasPressedThisFrame()) { ui.Cycle(); return; }
            if (hud && toggle.WasPressedThisFrame()) { shell.ToggleHud(); return; }
            if (hud && accept.WasPressedThisFrame()) { shell.Primary(); return; }
            if (hud && enemy.WasPressedThisFrame()) { shell.CycleEnemy(); return; }
            if (actions["UI/Submit"].WasPressedThisFrame() || accept.WasPressedThisFrame())
            {
                ui.Submit();
                return;
            }
            if (!hud) return;
            for (int i=0;i<combat.Length;i++)
                if (combat[i].WasPressedThisFrame()) { shell.CombatKey(i); return; }
            if (left.WasPressedThisFrame()) shell.Play("turn -1");
            else if (right.WasPressedThisFrame()) shell.Play("turn 1");
            else if (bag.WasPressedThisFrame()) shell.Open("Inventory");
            else if (sheet.WasPressedThisFrame()) shell.Open("Sheet");
            else if (rows.WasPressedThisFrame()) shell.Open("Formation");
            else if (!moved && walk.magnitude > .6f)
            {
                moved = true;
                shell.Play("move " + Direction(walk));
            }
        }

        static int Direction(Vector2 v) => Mathf.Abs(v.x)>Mathf.Abs(v.y)?(v.x>0?1:3):v.y>0?0:2;

        /// <summary>Release action maps when the host scene unloads.</summary>
        public void Dispose()
        {
            keys.Dispose();
            UnityEngine.Object.Destroy(actions);
        }
    }
}
