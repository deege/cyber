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

        int? hudRounds;
        int HudRounds => hudRounds ??= S.bag.Count(id=>id=="round");

        void Hud()
        {
            hudRounds=null;
            if (!game.Fighting) HazardWarning();
            if (Compact)
            {
                CompactVitals();
                if (game.Fighting) { QuickBattle(); EncounterTools(); }
                else ContactKey(W-264,628,246,74);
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
            ui.Plate("Compass",Edge+5,37,28,28,Mint);
            ui.Text(Edge+38,36,104,30,PositionLabel(),20,White,true);
            ui.Icon(Edge+145,36,30,"Inventory_Currency",Gold);
            ui.Text(Edge+179,36,87,30,F("{0} cr",S.credits),20,Gold,true);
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

        bool RoutineMessage => note.Empty && (string.IsNullOrEmpty(game.Message) || game.Message==data.Areas[S.area].name ||
            game.Message==game.Here?.name || game.Message.StartsWith("Facing "));

        bool ShowBulletin => S.area=="city" && !Compact && !game.Fighting && !ShowingHints && RoutineMessage;

        void Message()
        {
            string line=game.Message;
            if (game.Boss!=null && note.Empty)
            {
                var b=game.Type(game.Boss);
                if (line.Contains(b.intro) || line.Contains(b.warning)) return;
            }
            float width=Math.Min(W-Dock-36,710);
            if (RoutineMessage)
            {
                if (!ShowBulletin) return;
                ui.Panel(18,654,width,48,"#03140DF2");
                ui.Plate("SignalFull",32,665,26,26,Mint);
                ui.Text(68,655,width-63,46,notices[bulletin],20,Mint,true);
                return;
            }
            if (ShowingHints && note.Empty && game.Here?.id=="bill") return;
            ui.Panel(18,642,width,60,"#03140DF2",ui.Accent);
            ui.Text(34,642,width-30,60,note.Empty?game.LastLine:note,21,White,true);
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
                var info=weapon?.ammo==true ? F("{0} rounds",HudRounds) : F("{0} · Lv {1}",game.Lead.job,game.Lead.level);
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

        Phrase PositionLabel() => F("{0}   {1},{2}","NESW"[S.facing].ToString(),S.cell%10,S.cell/10);

        void Explore()
        {
            int y=BelowRoster;
            float right=Edge+208;
            var goal=Goal();
            bool action=ContactKey(right,365,172,76);
            ui.Button(Edge,y,200,515-y,"Field guide",()=>Open("Guide"),caption:"");
            ui.Box(Edge+6,y+6,188,435-y,Ink);
            if (game.MapAvailable) Map(Edge+10,y+10,180,427-y,goal.target);
            else
            {
                ui.Plate("Compass",Edge+14,y+12,30,30,Mint);
                ui.Text(Edge+51,y+8,134,38,"Route",21,Mint,true);
                ui.Text(Edge+16,y+48,168,384-y,Route(),19,White);
            }
            ui.Icon(Edge+12,461,36,"Inventory_Notes",Mint);
            ui.Text(Edge+50,450,138,58,"Field guide",21,White,true,true);
            int bottom=action?357:441;
            y+=Math.Max(0,(bottom-y-144)/2);
            ui.Icon(right+2,y+3,32,"Map_Flag",Blue);
            ui.Text(right+39,y,133,38,"Objective",21,Blue,true);
            ui.Box(right+6,y+40,160,2,"#28534F");
            ui.Text(right+6,y+46,163,Math.Min(96,bottom-y-48),goal.text,22,White,true);
            ui.Button(right,449,172,66,"Coverage",()=>Open("Coverage"),caption:"");
            ui.Text(right+6,game.MapAvailable?453:451,160,game.MapAvailable?58:32,"Coverage",21,White,true,true);
            if (!game.MapAvailable)
                ui.Text(right+6,483,160,28,F("Map · {0} cr",data.Items["where"].cost),18,Gold,true,true);
        }

        /// <summary>Leave the objective visible and keep the warning below any opening instructions.</summary>
        void HazardWarning()
        {
            var warning=NearbyHazard();
            if (warning.Empty) return;
            int top=!Compact && ShowingHints?130:14;
            ui.Panel(16,top,430,63,Ink,Gold);
            ui.Plate("WarningTriangle",28,top+13,37,37,Gold);
            ui.Text(73,top,361,63,warning,22,Gold,true);
        }

        /// <summary>Only reserve space for a nearby action or a locked site. Loot stays reachable alongside a contact.</summary>
        bool ContactKey(float x,int y,int w,int h)
        {
            var here=game.Here;
            bool ready=here!=null && game.Available(here);
            if (game.Searchable.Any())
            {
                if (ready) SearchKey(16,194,265,68,false);
                else { SearchKey(x,y,w,h,true); return true; }
            }
            if (here==null || Compact && !ready || here.id=="SolCity" && !game.Has("rescued")) return false;
            if (!ready)
            {
                ui.Text(x+4,y,w-8,h,here.kind=="rail"?"Premium required":F("{0} · locked",here.name),19,Muted,true,true);
                return true;
            }
            ui.Button(x,y,w,h,here.name,Primary,true,caption:"");
            ui.Plate(SiteIcon(here),x+9,y+(h-36)/2,36,36,Ink);
            ui.Text(x+49,y+4,w-58,h-8,here.name,22,Ink,true,true);
            return true;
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

        static string SiteIcon(Site site) => !string.IsNullOrEmpty(site.to) ? "MapMarker" :
            site.kind=="shop" ? "Cart" : site.kind=="cache" ? "Chest" : "Chat";

        /// <summary>Use the same silhouettes and tile colors at both scales and in the key.</summary>
        void MapSymbol(float x,float y,float size,string icon)
        {
            string tone=icon switch
            {
                "Map_Flag"=>Blue, "MapMarker" or "WarningTriangle"=>Gold, "Crosshair"=>Red,
                "Chat" or "Cart" or "Chest"=>Mint, _=>White
            };
            ui.Box(x,y,size,size,tone);
            if (icon=="Map_Flag") ui.Icon(x,y,size,icon,Ink);
            else ui.Plate(icon,x+size*.05f,y+size*.05f,size*.9f,size*.9f,Ink);
        }

        /// <summary>Fit only disclosed squares, north up. The field guide adds coordinate axes outside the grid.</summary>
        void Map(float x,float y,float width,float height,string target,bool axes=false)
        {
            var area=data.Areas[S.area];
            var cells=Enumerable.Range(0,area.rows.Length*10).Where(area.Walk)
                .Where(p=>!data.Edges.Any(e=>e.area==S.area && e.hidden?.Contains(p)==true && !e.Open(S.flags))).ToArray();
            int west=cells.Min(p=>p%10), north=cells.Max(p=>p/10);
            int cols=cells.Max(p=>p%10)-west+1, rows=north-cells.Min(p=>p/10)+1;
            int step=(int)Math.Min(axes?62:36,Math.Min(width/cols,height/rows));
            int gap=axes?4:2, size=step-gap;
            float left=x+(width-cols*step+gap)/2, top=y+(height-rows*step+gap)/2;
            if (axes)
            {
                for (int i=0;i<cols;i++) ui.Text(left+i*step,top+rows*step,size,32,(west+i).ToString(),19,Muted,true,true);
                for (int i=0;i<rows;i++) ui.Text(left-34,top+i*step,30,size,(north-i).ToString(),19,Muted,true,true);
            }
            var enemies=game.Local.Where(e=>e.revealed).Select(e=>e.cell).ToHashSet();
            foreach (int p in cells)
            {
                float u=left+(p%10-west)*step, v=top+(north-p/10)*step;
                var site=data.At(S.area,p);
                bool seen=S.seen.Contains(S.area+"/"+p);
                if (site?.kind=="hazard" && seen || site?.id=="SolCity" && !game.Has("rescued")) site=null;
                string icon=p==S.cell ? HeadingIcon(S.facing) :
                    enemies.Contains(p) ? "Crosshair" :
                    site==null ? null : site.kind=="hazard" ? "WarningTriangle" :
                    site.id==target ? "Map_Flag" : SiteIcon(site);
                if (icon!=null) MapSymbol(u,v,size,icon);
                else ui.Box(u,v,size,size,seen?"#79B69A":Preferences.Contrast?"#40765F":"#285B46");
                if (cells.Contains(p+10) && !game.Open(p,p+10)) ui.Box(u,v-gap-1,size,gap+2,Gold);
                if (cells.Contains(p+1) && !game.Open(p,p+1)) ui.Box(u+size-1,v,gap+2,size,Gold);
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
