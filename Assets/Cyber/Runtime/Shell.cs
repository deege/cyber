using System;
using System.Linq;
using UnityEngine;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    /// <summary>Scene entry and screen routing. Only Game interprets gameplay commands.</summary>
    internal sealed partial class Shell : MonoBehaviour
    {
        readonly string[] names = { "Ash", "Rune", "Juno", "Vale", "Pax", "Nox" };
        int nameIndex, jobIndex, selected, page;
        int[] extra;
        Phrase note;
        string screen = "Menu", filter = "All", itemId, action;
        readonly string[] notices =
        {
            "Your grace period now incurs a late fee.",
            "Breathing counts as acceptance of our new terms.",
            "Lost a limb? Clot Co can freeze the payments.",
            "FareWell Rail thanks you for travelling on foot."
        };
        AudioSource chime;
        Score score;
        int bulletin;
        float nextNotice;
        Portal ui;
        Controls controls;
        Kit kit;
        District world;
        Catalog data;
        Game game;
        State S => game.S;
        Member Person => S.party[selected];
        float W => ui.W;
        float M => ui.M;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Cyber").AddComponent<Shell>();

        System.Collections.IEnumerator Start()
        {
#if CYBER_SMOKE
            if (Environment.GetEnvironmentVariable("CYBER_CAPTURE") != null)
                Application.logMessageReceived += SmokeError;
#endif
            Language.Load();
            Preferences.Load();
#if CYBER_SMOKE
            if (Environment.GetEnvironmentVariable("CYBER_CAPTURE")!=null && Environment.GetEnvironmentVariable("CYBER_RESUME")!="1")
                Preferences.Load(true);
#endif
            Soundscape.Apply();
            ui = new Portal();
            controls = new Controls();
            if (!Preferences.ReducedMotion)
            {
                ShowCover(null,null);
                yield return null;
            }
            chime = Soundscape.Source(transform,"Notice",.22f,loop:false,effect:true);
            var packs = Resources.LoadAll<TextAsset>("Packs").OrderBy(a => a.name, StringComparer.Ordinal)
                .Prepend(Resources.Load<TextAsset>("base")).Select(a => JsonUtility.FromJson<Pack>(a.text));
            data = new Catalog(packs.ToArray());
            kit = new Kit(transform);
            StartCoroutine(kit.FinishPortraits());
            score=new Score(transform);
            ui.Clicked=score.Click;
            world = new District(Camera.main, kit);
            game = Preview();
            world.Sync(game);
            nextNotice = Time.unscaledTime + 24;
            slots=Saves.List(data);
            Draw(true);
#if CYBER_SMOKE
            if (Environment.GetEnvironmentVariable("CYBER_CAPTURE") != null) StartCoroutine(Smoke());
#endif
        }

        void OnDestroy()
        {
            world?.Release();
            kit?.ReleaseScan();
            controls?.Dispose();
        }

        void Update()
        {
            if (world==null) return;
            if (coverVisible)
            {
                UpdateCover();
                return;
            }
            if (ui.Resized || (hintTouch!=controls.Touch || hintPad!=controls.Pad) && (ShowingHints || screen=="Guide")) Draw();
            controls.Poll(this, ui, world, screen == "HUD" && !choosingShot);
            world.Tick(screen=="Menu");
            score.Tick();
            ui.AnimateFaces(Time.unscaledTime);
            ExpireScreenshot();
            if (screen=="HUD" && Time.unscaledTime>=nextNotice && !choosingShot && !cleanShot && ShowBulletin)
            {
                nextNotice = Time.unscaledTime + 24;
                bulletin = (bulletin+1) % notices.Length;
                chime.Play();
                Draw();
            }
        }

        internal void Open(string panel)
        {
            note = "";
            shotNotice="";
            screen = panel;
            // Only Continue, Retry and the slot picker need disk-backed previews.
            if (panel is "Menu" or "Slots" || panel=="Result" && !S.success) slots=Saves.List(data);
            if (screen!="HUD") world.Effects.Clear();
            page = 0;
            journalTab=0;
            tray=false;
            itemId = null;
            filter = "All";
            selected = game.Fighting ? S.party.IndexOf(game.Actor) : 0;
            Draw(true);
        }

        internal void Back()
        {
            if (choosingShot) { CancelScreenshot(); return; }
            if (screen == "Menu") return;
            if (screen == "Contact") { Open("Formation"); return; }
            if (screen == "Slots") { CloseSlots(); return; }
            if (screen is "Credits" or "Feedback") Open(infoParent);
            else if (screen == "Settings") Open(settingsParent);
            else if (screen == "HUD") Open("Pause");
            else if (game.Over) ReturnToTitle();
            else if (screen == "Create") Open("Menu");
            else
            {
                string previous=screen;
                Open("HUD");
                ui.Focus(previous=="Guide"?"Field guide":previous);
            }
        }

        void Draw(bool reset = false)
        {
            if (coverVisible) return;
            hintTouch=controls.Touch;
            hintPad=controls.Pad;
            bool info=screen is "Credits" or "Feedback";
            score.Mix(game,screen=="Menu" || screen=="Settings" && settingsParent=="Menu" || info && infoParent=="Menu");
            ui.Begin(reset);
            SyncTarget();
            bool preview=choosingShot || cleanShot;
            world.SetView(screen=="HUD" && !Compact && !preview ? ui.WorldFraction(Dock) : 1);
            world.Effects.OverlayVisible=!preview;
            if (preview)
            {
                if (choosingShot) ScreenshotOptions();
                ui.End();
                return;
            }
            kit.HideScan();
            if (screen == "Menu" || screen == "Pause" || screen=="Result") Menu();
            else if (screen == "Settings") Settings();
            else if (screen == "Slots") SlotScreen();
            else if (screen=="Credits") Credits();
            else if (screen=="Feedback") Feedback();
            else if (screen == "Create") Creation();
            else if (screen == "HUD") { Hud(); Orientation(); CameraButton(); }
            else if (screen == "Loot") LootScreen();
            else if (screen == "Inspect") Inspect();
            else if (screen == "Talk" && game.Here.id=="bill") Invoice();
            else if (screen == "Talk") Conversation();
            else if (screen == "Guide") Guide();
            else if (screen == "Log") History();
            else if (screen == "Coverage") Coverage();
            else if (screen == "Contact") Contact(Person);
            else if (screen == "Sheet") Sheet();
            else if (screen == "Formation") Formation();
            else if (screen == "Inventory" || screen == "Shop") Inventory();
            else if (screen == "Target") Target();
            else if (screen == "Nano") Programs();
            if (screen=="HUD" && Compact && !note.Empty)
            {
                int y=game.Fighting?ListBottom+35:116;
                ui.Box(16,y,450,60,Ink);
                ui.Text(24,y,434,60,note,20,Mint,true);
            }
            else if (screen!="HUD" && !note.Empty)
            {
                ui.Box(12,646,W-24,66,Ink);
                ui.Text(28,648,W-56,62,note,23,Mint,true,true);
            }
            ScreenshotNotice();
            ui.End();
        }

        internal void Play(string command)
        {
            note = "";
            string area = S.area;
            if (!game.Act(command))
            {
                note = game.Fighting ? "Check range, supplies and active character." : "Access blocked.";
                Draw();
                return;
            }
            world.Sync(game);
            world.Feedback(game);
            score.Respond(game,command);
            if (game.Over)
            {
                Open("Result");
                if (game.RescueCheckpoint) Autosave();
                return;
            }
            if (S.area != area || command=="continue")
            {
                Open("HUD");
                Autosave();
                return;
            }
            if (screen=="Talk" && (game.Fighting || game.CompletedControl(game.Here)!=null))
            {
                Open("HUD");
                return;
            }
            if (screen=="Talk" || screen=="Contact" || screen=="Coverage")
            {
                if (game.Here?.id!="bill" || screen!="Talk") note = game.LastLine;
                Draw();
            }
            else if (!game.Fighting && (screen == "Inventory" || screen == "Shop" || screen == "Sheet" || screen == "Formation")
                && !command.StartsWith("use"))
            {
                selected = Mathf.Min(selected,S.party.Count-1);
                note = game.LastLine;
                Draw();
            }
            else Open("HUD");
        }

        void Menu()
        {
            bool main = screen == "Menu", result = screen == "Result";
            bool done = game.Has("broadcast");
            Phrase text = main ? "Your right to exist renews automatically." :
                !result ? "Your debt continues to accrue." : S.success ?
                done ? "You read the names. A thousand voices answer. “I never signed.”" :
                S.party.Any(m=>m.id=="Sol") ? "Sol smooths the last flyer on your sleeve. One address survived the flood." :
                "Sol is waiting under the tracks. He kept the last flyer dry." : game.Defeat;
            if (main) TitlePanel(text);
            else
            {
                ui.Box(-W,-720,W*3,2160,"#020B0980");
                ui.Window(44,31,558,660,true);
                ui.Plate("BasicPanelGradient",62,61,394,151,"#00FF8816");
                ui.Barcode(476,72);
                ui.Plate("GlowingLineThin",90,188,466,42,ui.Accent);
                ui.Text(88,68,372,36,F("V E S T I G E    /    {0}   PREVIEW",Application.version),21,Mint,true);
                string title = !result ? "Paused" : S.success ? done ? "On air" : "Success" : "Failure";
                ui.Text(84,101,480,110,title,94,ui.Accent,true);
                ui.Text(90,218,463,78,text,25);
            }
            if (result) Statement(618,101,W-638);
            bool tight=screen=="Pause" && Opening;
            int y = tight ? 284 : 313;
            void Option(Phrase label, Action fn)
            {
                ui.Button(86,y,470,tight?55:61,label,fn,y == (tight?284:313));
                y += tight?60:67;
            }
            void Pair(Phrase a,Action first,Phrase b,Action second)
            {
                ui.Button(86,y,230,tight?55:61,a,first,y==(tight?284:313));
                ui.Button(326,y,230,tight?55:61,b,second);
                y+=tight?60:67;
            }
            if (result && S.success && !done)
            {
                Option("Follow Sol to Hollow Mile",()=>Play("continue"));
                ui.Text(90,528,458,90,"THE LAST FLYER   /   Hollow Mile\nFind the first Life™ contract. Look for Free Radio.",22,Gold,true);
            }
            if (result && done)
            {
                ui.Panel(86,474,470,104,Ink);
                void Total(int x,int value,Phrase label)
                {
                    ui.Text(x,484,150,42,F("{0}",value),28,ui.Accent,true,true);
                    ui.Text(x,528,150,37,label,20,White,true,true);
                }
                Total(90,S.turns,"Turns");
                Total(246,S.won,"Wins");
                Total(402,S.credits,"Credits");
                ui.Text(86,584,470,74,"End of demo   /   The original deed holds the cancellation key.",21,White,true);
                ui.Text(623,610,W-646,72,F("LIFE™   /   {0} cr   /   DISPUTED\nConsent by first breath withdrawn.",data.Sites["bill"].fee),23,Gold,true);
            }
            if (main) Option("New game", () => { extra = new int[Stats.Names.Length]; Open("Create"); });
            else if (!result)
            {
                Pair("Resume",Back,"Settings",OpenSettings);
                if (Opening) Option(TipsLabel(S.guided),()=>{ S.guided=!S.guided; Draw(); });
                Option("Save game",game.Fighting ? null : ()=>BrowseSlots(true));
                if (CanScreenshot) Pair("Screenshot",ChooseScreenshot,"Feedback",OpenFeedback);
                else Option("Feedback",OpenFeedback);
            }
            if (!(result && S.success))
            {
                if (main || result)
                {
                    var checkpoint=result?slots.FirstOrDefault(s=>s.id==retrySlot && s.state!=null):Latest;
                    Option(result?"Retry checkpoint":"Continue",checkpoint==null?null:()=>Restore(checkpoint));
                }
                Option("Load game",()=>BrowseSlots(false));
            }
            if (main)
            {
                ui.Panel(W-150,658,134,46,"#03140DEA");
                ui.Text(W-142,661,118,40,F("v{0}",Application.version),23,Mint,true,true);
                Pair("Settings",OpenSettings,"Credits",OpenCredits);
                if (Application.isMobilePlatform) Option("Feedback",OpenFeedback);
                else Pair("Feedback",OpenFeedback,"Quit",()=>Application.Quit());
            }
            else
            {
                if (result) Pair("Credits",OpenCredits,"Feedback",OpenFeedback);
                Option("Main menu", ReturnToTitle);
            }
        }

        void Frame(Phrase label)
        {
            ui.Box(-W,-720,W*3,2160,"#010906C4");
            ui.Window(2,1,W-4,718,false);
            ui.Barcode(32,39);
            ui.Text(118,25,W-314,54,label,31,White,true);
            ui.Button(W-179,22,155,60,"Back",Back);
            ui.Plate("GlowingLineThin",24,71,W-48,37,"#39FF999C");
        }

        void Creation()
        {
            var j = data.Jobs.Values.ElementAt(jobIndex);
            int remaining = data.Points - extra.Sum();
            Frame("Register  /  individual account");
            float split = M-30;
            ui.Portrait(32,112,144,kit.Portraits[j.id]);
            ui.Text(196,118,split-207,55,j.id,37,ui.Accent,true);
            ui.Text(196,172,split-209,80,F("{0}   /   {1}",j.ability,j.brief),22);
            int i = 0;
            foreach (var job in data.Jobs.Values)
            {
                int index = i++;
                float w = (split-38)/2;
                ui.Button(32 + (index%2)*w,275+(index/2)*73,w-8,66,job.id,() => { jobIndex=index; Draw(); },j==job);
            }
            ui.Button(32,443,split-46,66,F("Alias    /    {0}    >",names[nameIndex]), () => { nameIndex=(nameIndex+1)%names.Length; Draw(); });
            ui.Text(32,525,split-50,72,F("Issued 1 cr   +   {0}",Join(", ",j.kit.Select(id=>(Phrase)data.Items[id].name))),23,Muted);
            ui.Text(split+20,106,W-split-48,48,F("{0}   /   points left",remaining),28,Mint,true);
            for (int k=0;k<Stats.Names.Length;k++)
            {
                int n=k, y=162+k*65;
                ui.Text(split+20,y,W-split-276,60,Stats.Names[k],25);
                ui.Button(W-235,y,66,59,"-",extra[k]==0 ? null : () => { extra[n]--; Draw(); });
                ui.Text(W-165,y,65,59,(j.stats[k]+extra[k]).ToString(),26,White,true,true);
                ui.Button(W-97,y,66,59,"+",remaining==0 ? null : () => { extra[n]++; Draw(); });
            }
            ui.Button(32,623,300,72,TipsLabel(guideNewGame),()=>{ guideNewGame=!guideNewGame; Draw(); });
            void StartRun()
            {
                pendingSlot=null;
                int seed = Environment.TickCount;
#if CYBER_SMOKE
                if (folder != null) seed = 1;
#endif
                game = Game.Start(data,seed,names[nameIndex],j.id,extra);
                S.guided=guideNewGame;
                world.Sync(game);
                Open(S.guided?"Talk":"HUD");
                Autosave();
            }
            void Enter()
            {
                if (!Saves.Exists("auto")) { StartRun(); return; }
                slotParent="Create";
                slots=Saves.List(data);
                screen="Slots";
                Confirm(slots[0],"Replace this autosave? Your manual saves will stay intact.","Start new run",StartRun);
            }
            ui.Button(344,623,W-376,72,remaining==0 ? "Enter Arrears Row" : "Allocate remaining points",remaining==0?Enter:null,true);
        }
    }
}
