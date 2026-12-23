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
        int[] extra = new int[7];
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

        void Start()
        {
#if CYBER_SMOKE
            if (Environment.GetEnvironmentVariable("CYBER_CAPTURE") != null)
                Application.logMessageReceived += (_, _, kind) => { if (kind == LogType.Exception) Application.Quit(2); };
#endif
            Language.Load();
            Soundscape.Apply();
            chime = Soundscape.Source(transform,"Notice",.22f,loop:false);
            var packs = Resources.LoadAll<TextAsset>("Packs").OrderBy(a => a.name, StringComparer.Ordinal)
                .Prepend(Resources.Load<TextAsset>("base")).Select(a => JsonUtility.FromJson<Pack>(a.text));
            data = new Catalog(packs.ToArray());
            kit = new Kit();
            StartCoroutine(kit.FinishPortraits());
            ui = new Portal { Accent = PlayerPrefs.GetString("accent",Mint) };
            score=new Score(transform);
            ui.Clicked=score.Click;
            controls = new Controls();
            world = new District(Camera.main, kit);
            game = Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});
            world.Sync(game);
            nextNotice = Time.unscaledTime + 24;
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
            if (ui.Resized || (hintTouch!=controls.Touch || hintPad!=controls.Pad) && ShowingHints) Draw();
            controls.Poll(this, ui, world, screen == "HUD");
            world.Tick();
            score.Tick();
            ui.AnimateFaces(Time.unscaledTime);
            if (screen == "HUD" && S.area == "city" && Time.unscaledTime >= nextNotice)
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
            screen = panel;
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
            if (screen == "Menu") return;
            if (screen == "Contact") { Open("Formation"); return; }
            if (screen == "HUD") Open("Pause");
            else if (screen == "Settings" || screen == "Create" || game.Over) Open("Menu");
            else Open("HUD");
        }

        void Draw(bool reset = false)
        {
            hintTouch=controls.Touch;
            hintPad=controls.Pad;
            score.Mix(game,screen=="Menu" || screen=="Settings");
            ui.Begin(reset);
            SyncTarget();
            world.SetView(screen=="HUD" && !Compact ? ui.WorldFraction(Dock) : 1);
            kit.HideScan();
            if (screen == "Menu" || screen == "Pause" || screen == "Settings" || screen=="Result") Menu();
            else if (screen == "Create") Creation();
            else if (screen == "HUD") { Hud(); Orientation(); }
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
            if (game.Over) { Open("Result"); return; }
            if (S.area != area || command=="continue")
            {
                Open("HUD");
                Save("auto");
                return;
            }
            if (screen=="Talk" && game.Fighting) { Open("HUD"); return; }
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

        void Save(string slot)
        {
            try { Saves.Write(game, slot); note = slot == "manual" ? "Saved  /  manual" : ""; }
            catch (Exception ex) { note = "Save failed."; Debug.LogException(ex); }
            Draw();
        }

        void Load(string slot)
        {
            try
            {
                game = Saves.Read(data, slot);
                world.Sync(game);
                Open("HUD");
            }
            catch (Exception ex) { note = "Cannot load."; Debug.LogWarning(ex.Message); Draw(); }
        }

        void Menu()
        {
            bool main = screen == "Menu", settings = screen == "Settings", result = screen == "Result";
            bool done = game.Has("broadcast");
            string title = main ? "LIFE™" : settings ? "Settings" : !result ? "Paused" : S.success ? done ? "On air" : "Success" : "Failure";
            Phrase text = main ? "Your right to exist renews automatically." : settings ? "Set your portal accent and sound." :
                !result ? "Your debt continues to accrue." : S.success ?
                done ? "Proof broadcast. Find the original deed to cancel Life™. End of demo." :
                "Sol is safe. The Walkouts traced the first Life™ contract to Hollow Mile." : game.Defeat;
            ui.Box(-W,-720,W*3,2160,"#020B0980");
            ui.Window(44,31,558,660,true);
            ui.Plate("BasicPanelGradient",62,61,394,151,"#00FF8816");
            ui.Barcode(476,72);
            ui.Plate("GlowingLineThin",90,188,466,42,ui.Accent);
            Phrase header=main?"V E S T I G E    /    PREVIEW":F("V E S T I G E    /    {0}   PREVIEW",Application.version);
            ui.Text(88,68,470,36,header,21,Mint,true);
            ui.Text(84,101,480,110,title,94,ui.Accent,true);
            ui.Text(90,218,463,78,text,25);
            bool tight=settings && Language.Multiple || screen=="Pause" && Opening;
            int y = tight ? 284 : 313;
            void Option(Phrase label, Action fn)
            {
                ui.Button(86,y,470,tight?55:61,label,fn,y == (tight?284:313));
                y += tight?60:67;
            }
            if (settings)
            {
                if (Language.Multiple) Option(F("Language   /   {0}",Language.Name),()=>
                {
                    Language.Next();
                    world.RefreshLanguage(game);
                    Draw();
                });
                foreach (string tone in new[]{Mint,Gold,Blue})
                    Option(tone == Gold ? "Amber" : tone == Mint ? "Cyber green" : "Ice", () =>
                    {
                        ui.Accent = tone;
                        PlayerPrefs.SetString("accent",tone);
                        Draw();
                    });
                Option(Soundscape.Muted ? "Sound   /   Off" : "Sound   /   On", () =>
                {
                    PlayerPrefs.SetInt("mute",Soundscape.Muted ? 0 : 1);
                    Soundscape.Apply();
                    Draw();
                });
                Option("Main menu",Back);
                return;
            }
            if (result && S.success && !done) Option("Follow Sol to Hollow Mile",()=>Play("continue"));
            if (result && done) ui.Text(92,409,446,100,F("{0} turns    /    {1} wins    /    {2} cr",S.turns,S.won,S.credits),24,Mint,true);
            if (main) Option("New game", () => { extra = new int[7]; Open("Create"); });
            else if (!result)
            {
                Option("Resume",Back);
                if (Opening) Option(TipsLabel(S.guided),()=>{ S.guided=!S.guided; Draw(); });
                Option("Save game",game.Fighting ? null : () => Save("manual"));
            }
            if (!(result && S.success))
            {
                Option(result ? "Retry area" : "Continue  /  autosave", Saves.Exists("auto") ? () => Load("auto") : null);
                Option("Load manual", Saves.Exists("manual") ? () => Load("manual") : null);
            }
            if (main)
            {
                ui.Panel(W-150,658,134,46,"#03140DEA");
                ui.Text(W-142,661,118,40,F("v{0}",Application.version),23,Mint,true,true);
                Option("Settings", () => Open("Settings"));
                if (!Application.isMobilePlatform) Option("Quit", () => Application.Quit());
            }
            else Option("Main menu", () => Open("Menu"));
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
            for (int k=0;k<7;k++)
            {
                int n=k, y=162+k*65;
                ui.Text(split+20,y,W-split-276,60,Stats.Names[k],25);
                ui.Button(W-235,y,66,59,"-",extra[k]==0 ? null : () => { extra[n]--; Draw(); });
                ui.Text(W-165,y,65,59,(j.stats[k]+extra[k]).ToString(),26,White,true,true);
                ui.Button(W-97,y,66,59,"+",remaining==0 ? null : () => { extra[n]++; Draw(); });
            }
            ui.Button(32,623,300,72,TipsLabel(guideNewGame),()=>{ guideNewGame=!guideNewGame; Draw(); });
            ui.Button(344,623,W-376,72,remaining==0 ? "Enter Arrears Row" : "Allocate remaining points",remaining==0 ? () =>
            {
                int seed = Environment.TickCount;
#if CYBER_SMOKE
                if (folder != null) seed = 1;
#endif
                game = Game.Start(data,seed,names[nameIndex],j.id,extra);
                S.guided=guideNewGame;
                world.Sync(game);
                Open(S.guided?"Talk":"HUD");
                Save("auto");
            } : null,true);
        }
    }
}
