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
        readonly InputAction flick, screenshot;
        Vector2 last, pressOrigin, flickDirection;
        UnityEngine.InputSystem.Controls.TouchControl finger;
        float pressedAt;
        Mutant pressedEnemy;
        bool looking, moved, navigated, swiping, stepping;
        internal bool Touch { get; private set; } = Application.isMobilePlatform;
        internal bool Pad { get; private set; }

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
            screenshot=keys.AddAction("Capture",InputActionType.Button,"<Keyboard>/p");
            flick=actions["Player/TargetFlick"];
            for (int i=0;i<combat.Length;i++)
                combat[i]=keys.AddAction("Combat"+i,InputActionType.Button,"<Keyboard>/"+(i+1));
            pad = keys.AddAction("Focus",InputActionType.Value,"<Gamepad>/dpad");
            press = keys.AddAction("Press",InputActionType.Button,"<Pointer>/press");
            keys.actionTriggered+=TrackDevice;
            foreach (var map in actions.actionMaps) map.actionTriggered+=TrackDevice;
            keys.Enable();
            actions.Enable();
        }

        /// <summary>Only intentional actions switch hints. Ignore pointer motion and stick drift.</summary>
        void TrackDevice(InputAction.CallbackContext context)
        {
            // Tap performs on release, when the stick has already returned to centre.
            if (context.action==flick && context.started) flickDirection=context.ReadValue<Vector2>().normalized;
            if (!context.performed) return;
            if (context.action==press) finger=(context.control.device as Touchscreen)?.primaryTouch;
            if (context.action!=flick && context.action.type!=InputActionType.Button)
            {
                if (context.action.name is not ("Move" or "Navigate" or "Focus")) return;
                if (context.ReadValue<Vector2>().sqrMagnitude<.36f) return;
            }
            Touch=context.control.device is Touchscreen;
            Pad=context.control.device is Gamepad;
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

        /// <summary>Consume dismissal here so a tap or press cannot activate the screen behind a transition.</summary>
        internal bool Dismissed => press.WasPressedThisFrame() || pause.WasPressedThisFrame() ||
            accept.WasPressedThisFrame() || actions["UI/Submit"].WasPressedThisFrame() || actions["UI/Cancel"].WasPressedThisFrame();

        internal void Poll(Shell shell, Portal ui, District world, bool hud)
        {
            if (Shell.CanScreenshot && (screenshot.WasPressedThisFrame() ||
                !hud && bag.WasPressedThisFrame() && bag.activeControl?.device is Gamepad))
            {
                shell.Screenshot();
                return;
            }
            bool targeting=hud && shell.CanSwitchTarget;
            if (!targeting)
            {
                pressedEnemy=null;
                flickDirection=Vector2.zero;
            }
            if (PointerInput(shell,ui,world,hud)) return;
            if (flickDirection!=Vector2.zero && flick.WasPerformedThisFrame())
            {
                shell.FlickTarget(flickDirection);
                return;
            }
            if (!targeting || !flick.inProgress) UpdateLook(world,hud);
            Buttons(shell,ui,hud);
        }

        Vector2 PointerPosition => finger?.position.ReadValue() ?? actions["UI/Point"].ReadValue<Vector2>();

        /// <summary>Use the original touch even when both edges of a swipe arrive in one frame.</summary>
        bool PointerInput(Shell shell,Portal ui,District world,bool hud)
        {
            Vector2 pos=PointerPosition;
            if (press.WasPressedThisFrame())
            {
                last=pressOrigin=finger?.startPosition.ReadValue() ?? pos;
                pressedAt=Time.unscaledTime;
                bool free=!ui.Click(pressOrigin) && hud && world.InView(pressOrigin);
                stepping=shell.Compact && pressOrigin.y<Screen.height*.34f;
                swiping=free && (finger!=null || stepping || shell.Compact && pressOrigin.y>Screen.height*.66f);
                looking=free && !swiping;
                pressedEnemy=free && shell.CanSwitchTarget && !ui.OverPanel(pressOrigin) ? shell.TargetAt(pressOrigin) : null;
                if (!free) return true;
            }
            var drag=pos-pressOrigin;
            bool canceled=!hud || finger?.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Canceled;
            if (canceled || drag.magnitude>Mathf.Max(6,Screen.height*.02f)) pressedEnemy=null;
            if (canceled) looking=swiping=false;
            if (swiping && (press.IsPressed() || press.WasReleasedThisFrame()) && Swipe(shell,drag)) return true;
            if (!press.IsPressed())
            {
                looking=swiping=false;
                var picked=pressedEnemy;
                pressedEnemy=null;
                if (picked==null || !press.WasReleasedThisFrame()) return false;
                shell.SelectEnemy(picked);
                return true;
            }
            return false;
        }

        /// <summary>Commit once at threshold. A hold or vertical drag reserves the gesture for free look.</summary>
        bool Swipe(Shell shell,Vector2 drag)
        {
            bool horizontal=Mathf.Abs(drag.x)>Mathf.Abs(drag.y);
            if (!stepping && finger!=null && (Time.unscaledTime-pressedAt>=.35f ||
                !horizontal && drag.magnitude>=Screen.height*.08f))
            {
                swiping=false;
                looking=true;
                return false;
            }
            if (drag.magnitude<Screen.height*.08f) return false;
            swiping=false;
            pressedEnemy=null;
            if (stepping) shell.Play("move "+Direction(drag));
            else if (horizontal) shell.Play(drag.x>0?"turn 1":"turn -1");
            return true;
        }

        void UpdateLook(District world,bool hud)
        {
            Vector2 look = actions["Player/Look"].activeControl?.device is Gamepad ?
                actions["Player/Look"].ReadValue<Vector2>() : Vector2.zero;
            if (hud && (looking || look.sqrMagnitude > .01f))
            {
                Vector2 pos=PointerPosition;
                var v = world.Look + (looking ? (pos-last)*100/Screen.height : look*150*Time.unscaledDeltaTime);
                world.Look = new(Mathf.Clamp(v.x,-115,115), Mathf.Clamp(v.y,-62,62));
                last = pos;
            }
            else world.Look = Preferences.ReducedMotion ? Vector2.zero : Vector2.MoveTowards(world.Look,Vector2.zero,Time.unscaledDeltaTime*350);
        }

        void Buttons(Shell shell,Portal ui,bool hud)
        {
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
            if (cycle.WasPressedThisFrame())
            {
                ui.Cycle(cycle.activeControl?.device is Keyboard keys && keys.shiftKey.isPressed);
                return;
            }
            if (hud && toggle.WasPressedThisFrame()) { shell.ToggleHud(); return; }
            if (hud && accept.WasPressedThisFrame()) { shell.Primary(); return; }
            if (hud && enemy.WasPressedThisFrame())
            {
                bool reverse=enemy.activeControl?.device is Keyboard keyboard && keyboard.shiftKey.isPressed;
                shell.CycleEnemy(reverse?-1:1);
                return;
            }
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
            keys.actionTriggered-=TrackDevice;
            foreach (var map in actions.actionMaps) map.actionTriggered-=TrackDevice;
            keys.Dispose();
            UnityEngine.Object.Destroy(actions);
        }
    }
}
