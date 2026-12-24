using System;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    /// <summary>The panel occupies its own viewport strip. Compact mode shares the same actions.</summary>
    internal sealed partial class Shell
    {
        const int Dock = 400, RosterTop = 84;
        int BelowRoster => RosterTop+(S.party.Count>2?164:84);
        float Edge => W-Dock+10;
        internal bool Compact { get; private set; }
        bool tray;

        internal void ToggleHud()
        {
            Compact=!Compact;
            tray=false;
            note="";
            Draw(true);
        }

        void Hud()
        {
            if (Compact)
            {
                CompactVitals();
                if (game.Fighting) { QuickBattle(); EncounterTools(); }
                else
                {
                    ContactKey(W-264,628,246,74);
                    var warning=NearbyHazard();
                    if (!warning.Empty)
                    {
                        ui.Box(16,14,360,63,Ink);
                        ui.Plate("WarningTriangle",28,27,37,37,Red);
                        ui.Text(73,14,291,63,warning,22,Red,true);
                    }
                }
                ui.Button(W-96,14,78,72,"Show HUD",ToggleHud,caption:"");
                ui.Plate("Eye",W-80,27,46,46,Mint);
                return;
            }

            ui.Box(Edge-10,-720,Dock+W,2160,"#030F0C");
            ui.Box(Edge-10,0,2,720,"#2ED881");
            ui.Plate("BasicPanelGradient",Edge-8,0,135,720,"#00FF8812");
            ui.Box(Edge+3,72,374,2,"#247253");
            if (game.Fighting) { Battle(); EncounterTools(); }
            else Explore();
            ui.Text(Edge+6,4,263,34,data.Areas[S.area].name,25,White,true);
            ui.Text(Edge+6,38,262,25,F("{0}   {1} . {2}     /     {3} cr     /     T {4:000}","NESW"[S.facing].ToString(),S.cell%10,S.cell/10,S.credits,S.turns),19,Mint,true);
            ui.Button(W-115,7,106,56,"Hide HUD",ToggleHud,size:18);
            Roster();
            Movement();
            int index=0;
            void Tab(string panel,string icon,string label)
            {
                float x=Edge+index++*77;
                ui.Button(x,654,73,60,panel,()=>Open(panel),caption:"");
                ui.Plate(icon,x+22,659,29,29,Mint);
                ui.Text(x,688,73,22,label,17,White,true,true);
            }
            Tab("Sheet","DogTag","Sheet");
            Tab("Inventory","Backpack","Pack");
            Tab("Formation","Tiles","Rows");
            Tab("Log","Chat","Journal");
            Tab("Pause","Pause","Pause");
            Message();
        }

        /// <summary>Leave the centre and the action tray clear even on a four-member tablet layout.</summary>
        void CompactVitals()
        {
            int index=0;
            foreach (var member in S.party)
            {
                float x=16+index%2*212;
                int y=(S.party.Count>2?582:646)+index/2*64;
                index++;
                bool active=game.Fighting && member==game.Actor;
                int max=game.Sheet(member)["Health"];
                string color=member.hp<=10?Red:Mint;
                ui.Panel(x,y,206,58,"#03140DEC",active?ui.Accent:member.hp<=10?Red:"#29825E");
                if (active) ui.Plate("ArrowRight02",x+7,y+10,20,20,ui.Accent);
                ui.Text(x+(active?30:13),y+4,72,30,member.name,22,active?ui.Accent:White,true);
                ui.Plate("Heart",x+104,y+8,22,22,color);
                ui.Text(x+127,y+4,72,30,member.hp==0?"DOWN":F("{0}/{1}",member.hp,max),20,color,true,true);
                Gauge(x+13,y+38,180,8,member.hp,max,color);
            }
        }

        void Message()
        {
            string line=game.Message;
            if (game.Boss!=null && note.Empty)
            {
                var b=game.Type(game.Boss);
                if (line.Contains(b.intro) || line.Contains(b.warning)) return;
            }
            float width=Math.Min(W-Dock-36,710);
            if (S.area=="city" && !game.Fighting)
            {
                ui.Panel(18,654,width,48,"#03140DF2");
                ui.Plate("SignalFull",32,665,26,26,Mint);
                ui.Text(68,655,width-63,46,notices[bulletin],20,Mint,true);
                if (ShowingHints && note.Empty && game.Here?.id=="bill") return;
            }
            if (note.Empty && (string.IsNullOrEmpty(line) || line==data.Areas[S.area].name || line==game.Here?.name || line.StartsWith("Facing "))) return;
            int y=S.area=="city"?587:642;
            ui.Panel(18,y,width,60,"#03140DF2",ui.Accent);
            ui.Text(34,y,width-30,60,note.Empty?game.LastLine:note,21,White,true);
        }

        void Roster()
        {
            int index=0;
            foreach (var m in S.party)
            {
                float x=Edge+index%2*193;
                int y=RosterTop+index/2*80;
                index++;
                var stats=game.Sheet(m);
                bool active=game.Fighting && game.Actor==m;
                ui.Panel(x,y,187,75,active?"#12442D":Card,active?ui.Accent:m.hp<=10?Red:"#29825E");
                ui.Portrait(x+6,y+6,63,kit.Portraits[kit.Role(m)],m.hp*3<=stats["Health"]);
                ui.Plate("Panel1Stroke",x+3,y+3,69,69,active?ui.Accent:"#388665",2);
                ui.Text(x+76,y+2,103,23,F("{0}  /  {1}",m.name,m.rear?"R":"F"),19,active?ui.Accent:White,true);
                Meter(x+76,y+24,102,"HP",m.hp,stats["Health"],m.hp<=10?Red:Mint);
                Meter(x+76,y+46,102,"NE",m.nano,stats["Energy"],Blue);
                if (m.statuses.Count==0 && m.hp>0) continue;
                ui.Box(x+4,y+40,68,35,"#04120FE8");
                ui.Text(x+4,y+40,68,35,m.hp==0?"DOWN":Join(" ",m.statuses.Select(s=>s.id).Distinct().Select(id=>(Phrase)id)),16,White,true,true);
            }
            if (index==1)
            {
                var weapon=game.Weapon(game.Lead);
                ui.Panel(Edge+193,RosterTop,187,75);
                ui.Icon(Edge+200,RosterTop+9,56,weapon==null?"Inventory_Weapon":ItemIcon(weapon),Mint);
                ui.Text(Edge+261,RosterTop+6,110,34,weapon?.name??"Unarmed",19,White,true);
                var info=weapon?.ammo==true ? F("{0} rounds",S.bag.Count(id=>id=="round")) : F("{0} · Lv {1}",game.Lead.job,game.Lead.level);
                ui.Text(Edge+261,RosterTop+40,110,27,info,18,Muted,true);
            }
        }

        void Meter(float x,float y,float width,string label,int value,int max,string color)
        {
            Gauge(x,y+17,width,5,value,max,color);
            ui.Text(x,y-2,width,20,F("{0}  {1} / {2}",label,value,max),17,color,true);
        }

        void Gauge(float x,float y,float width,float height,int value,int max,string color)
        {
            ui.Box(x,y,width,height,"#204235");
            float step=width/10;
            for (int i=0;i<10;i++)
            {
                float fill=UnityEngine.Mathf.Clamp01(10f*value/max-i);
                if (fill>0) ui.Box(x+i*step,y,(step-1.6f)*fill,height,color);
            }
        }

        void Explore()
        {
            ContactKey(Edge,449,380,66);
            int y=BelowRoster;
            ui.Panel(Edge,y,186,441-y,"#061E15");
            ui.Plate("BottomLine",Edge+44,411,102,30,Mint);
            if (game.MapAvailable) Map((y+441)/2);
            else ui.Text(Edge+10,y,166,441-y,"WhereAmI™\nTrial ended\nMap · 5 cr",21,Muted,true,true);
            if (S.party.Count<=2)
            {
                ui.Icon(Edge+200,y,28,"Map_Flag",ui.Accent);
                ui.Text(Edge+236,y,140,28,"OBJECTIVE",18,ui.Accent,true);
                y+=30;
            }
            ui.Text(Edge+199,y,181,304-y,Goal(),22,White,true);
            ui.Button(Edge+194,308,186,62,"Coverage",()=>Open("Coverage"),icon:"Inventory_Armor",size:21);
            ui.Button(Edge+194,377,186,64,"Field guide",()=>Open("Guide"),icon:"Inventory_Notes",size:21);
        }

        void ContactKey(float x,int y,int w,int h)
        {
            var here=game.Here;
            bool ready=here!=null && game.Available(here);
            if (game.Searchable.Any())
            {
                if (ready) SearchKey(16,194,265,68,false);
                else { SearchKey(x,y,w,h,true); return; }
            }
            if (Compact && !ready) return;
            Phrase label=here==null?"No contact":ready?F("{0}   >",here.name):here.kind=="rail"?"Premium required":"Locked";
            if (!Compact)
            {
                ui.Button(x,y,w,h,label,ready?Primary:null,true,"Map_Message");
                return;
            }
            string icon=here.id=="bill"?"Bill":here.kind=="shop"?"Cart":here.kind=="cache"?"Chest":
                !string.IsNullOrEmpty(here.to)?"MapMarker":"Chat";
            ui.Button(x,y,w,h,label,Primary,true,caption:"");
            ui.Plate(icon,x+14,y+15,44,44,Ink);
            ui.Text(x+64,y+5,w-76,h-10,here.name,22,Ink,true,true);
        }

        internal void Primary()
        {
            if (game.Fighting) { CombatKey(0); return; }
            var here=game.Here;
            if (here==null || !game.Available(here))
            {
                if (game.Searchable.Any()) Open("Loot");
                return;
            }
            if (!string.IsNullOrEmpty(here.to)) ShowCover(here.to,()=>Play("travel"));
            else Open(here.kind=="shop"?"Shop":"Talk");
        }

        void Movement()
        {
            void Step(int col,int row,string label,string command,int dir)
            {
                float x=Edge+col*128;
                int y=521+row*66;
                bool on=game.Actor==game.Lead;
                ui.Button(x,y,124,61,label,on?()=>Play(command):null,caption:"");
                ui.Arrow(x+62,y+31,dir,command.StartsWith("turn"),on);
            }
            Step(0,0,"L 90","turn -1",3);
            Step(1,0,"FWD","move 0",0);
            Step(2,0,"R 90","turn 1",1);
            Step(0,1,"<","move 3",3);
            Step(1,1,"BACK","move 2",2);
            Step(2,1,">","move 1",1);
        }

        void Map(int center)
        {
            ui.Plate("Compass",Edge+22,center-98,26,26,Mint);
            ui.Text(Edge+54,center-98,119,26,"N   /   SECTOR",17,White,true,true);
            var cells=Enumerable.Range(0,80).Where(data.Areas[S.area].Walk)
                .Where(p=>!data.Edges.Any(e=>e.area==S.area && e.hidden?.Contains(p)==true && !e.Open(S.flags))).ToArray();
            int left=84-(cells.Min(p=>p%10)+cells.Max(p=>p%10))*10;
            int bottom=center+2+(cells.Min(p=>p/10)+cells.Max(p=>p/10))*10;
            foreach (int p in cells)
            {
                float x=Edge+left+p%10*20, y=bottom-p/10*20;
                var site=data.At(S.area,p);
                bool enemy=game.Local.Any(e=>e.revealed && e.cell==p);
                bool seen=S.seen.Contains(S.area+"/"+p);
                if (site?.kind=="hazard" && seen || site?.id=="SolCity" && !game.Has("rescued")) site=null;
                string tone=enemy?Red:site!=null?!string.IsNullOrEmpty(site.to)||site.kind=="hazard"?Gold:Mint:seen?"#79B69A":"#285B46";
                ui.Box(x,y,18,18,p==S.cell?White:tone);
                if (cells.Contains(p+10) && !game.Open(p,p+10)) ui.Box(x,y-3,18,4,Gold);
                if (cells.Contains(p+1) && !game.Open(p,p+1)) ui.Box(x+17,y,4,18,Gold);
                if (p==S.cell) ui.Text(x,y,18,18,"^>v<"[S.facing].ToString(),16,Ink,true,true);
                else if (site!=null) ui.Text(x,y,18,18,site.kind=="ladder"?"H":site.kind=="shop"?"$":"!",16,Ink,true,true);
            }
        }

        void History()
        {
            Frame("Journal");
            JournalTabs();
            if (journalTab==0) { Objectives(); return; }
            if (journalTab==1) { Dialogue(); return; }
            if (journalTab==3) { Statement(26,177,W-52); return; }
            int i=0;
            foreach (var entry in game.Messages.AsEnumerable().Reverse().Skip(page*7).Take(7))
            {
                int y=176+i++*62;
                ui.Box(26,y,W-52,57);
                ui.Text(44,y,155,57,F("{0}/{1}/{2}",entry.turn,entry.area,entry.cell),21,Mint,true);
                ui.Text(206,y,W-250,57,entry.line,22);
            }
            ui.Button(26,616,195,70,"Newer",page==0?null:()=>{page--;Draw();});
            ui.Button(230,616,195,70,"Older",game.Messages.Count<=(page+1)*7?null:()=>{page++;Draw();});
            ui.Text(449,616,W-490,70,"Turn / area / cell    ·    Since load",20,Muted,true);
        }
    }
}
