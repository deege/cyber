using System;
using System.Linq;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        string Goal()
        {
            if (S.party.Any(game.AtErrand)) return "Favor ready · Formation";
            if (S.area=="mile")
            {
                if (game.Has("proof")) return data.Quests["broadcast"].hint;
                return game.Has("power")?"Vault lift · 2,6":data.Quests["power"].hint;
            }
            if (S.area == "city")
            {
                if (game.Has("second")) return game.Has("rail")?"FareWell · 5,5":"Free crossing · 1,7";
                if (!game.Has("refused")) return data.Quests["refused"].hint;
                return !game.Has("flyer") ? "Courier  /  north of billing" : "Intake 01  /  north of courier";
            }
            var danger = data.Sites.Values.FirstOrDefault(s=>s.area==S.area && s.kind=="hazard"
                && Game.Distance(S.cell,s.cell)==1 && !S.seen.Contains(S.area+"/"+s.cell));
            if (danger!=null)
            {
                string side = "NESW"[Array.IndexOf(Catalog.Steps,danger.cell-S.cell)].ToString();
                return side+" / "+danger.name+(game.Best("Detection")>=danger.trap ? " · safe" : $" · -{danger.loss} HP");
            }
            if (S.area=="vault")
            {
                if (game.Has("proof")) return "Radio lift · 5,1";
                return data.Quests[game.Has("unseal")?"proof":"unseal"].hint;
            }
            if (S.area == "3" && !game.Has("rescued")) return data.Quests["rescued"].hint;
            if (S.area == "2A" && !game.Has("open")) return data.Quests["open"].hint;
            return "Find ladder  /  " + data.Sites.Values.First(s => s.area == S.area && s.kind == "ladder").name;
        }

        void Hud()
        {
            var here = game.Here;
            bool combat = game.Fighting;
            if (combat) Battle();
            else
            {
                bool ready = here != null && game.Available(here);
                string label = here == null ? "No contact" : !ready ? here.kind=="rail"?"Premium required":"Locked" : here.name + "   >";
                ui.Button(W-352,544,330,76,label,ready ? () =>
                {
                    if (!string.IsNullOrEmpty(here.to)) Play("travel");
                    else Open(here.kind == "shop" ? "Shop" : "Talk");
                } : null,true);
                ui.Box(W-352,478,330,60,Ink);
                ui.Text(W-342,479,310,58,Goal(),23,Mint,true,true);
            }
            ui.Box(0,0,W,80,"#07131DF4");
            ui.Box(0,78,W,2,ui.Accent);
            ui.Text(20,7,W-650,37,data.Areas[S.area].name,26,White,true);
            ui.Text(20,41,W-650,29,$"{S.credits} cr     /     {"NESW"[S.facing]}     /     {S.cell%10} . {S.cell/10}",20,ui.Accent,true);
            int index=0;
            foreach (string panel in new[]{"Sheet","Inventory","Formation","Pause"})
            {
                ui.Button(W-635+index*156,9,149,61,panel,()=>Open(panel));
                index++;
            }
            int y = 99;
            foreach (var m in S.party)
            {
                var stats = game.Sheet(m);
                ui.Box(18,y,225,86,"#07131DF4");
                ui.Box(18,y,5,86,combat && game.Actor==m ? ui.Accent : Mint);
                ui.Portrait(26,y+5,74,kit.Portraits[kit.Role(m)]);
                ui.Text(108,y+3,127,29,m.name + (m.rear ? "  /  R" : "  /  F"),21,White,true);
                ui.Text(108,y+31,126,24,$"HP  {m.hp} / {stats["Health"]}",19,m.hp<=10 ? Red : Mint,true);
                ui.Text(108,y+54,126,24,$"NE  {m.nano} / {stats["Energy"]}",19,Blue,true);
                ui.Box(108,y+80,126,4,"#233546");
                if (m.hp>0) ui.Box(108,y+80,126f*m.hp/stats["Health"],4,m.hp<=10 ? Red : Mint);
                y+=90;
                if (m.statuses.Count>0 && S.party.Count==4)
                {
                    ui.Box(25,y-32,79,24,Ink);
                    ui.Text(25,y-32,79,24,string.Join(" ",m.statuses.Select(s=>s.id).Distinct()),17,Red,true,true);
                }
                else if (m.statuses.Count>0)
                {
                    ui.Box(18,y-4,225,24,Ink);
                    ui.Text(27,y-4,211,24,string.Join(" ",m.statuses.Select(s=>s.id)),18,Red);
                    y+=24;
                }
            }
            if (game.MapAvailable) Map();
            else
            {
                ui.Box(W-211,99,192,144,Ink);
                ui.Text(W-201,107,172,129,"WhereAmI™\nTrial ended\nMap · 5 cr",21,Muted,true,true);
            }
            if (!combat)
            {
                ui.Button(W-211,330,192,61,"Coverage",()=>Open("Coverage"));
                ui.Button(W-211,399,192,61,"Field guide",()=>Open("Guide"));
            }
            if (!combat || game.Actor == game.Lead)
            {
                Step(0,0,"L 90","turn -1");
                Step(1,0,"FWD","move 0");
                Step(2,0,"R 90","turn 1");
                Step(0,1,"<","move 3");
                Step(1,1,"BACK","move 2");
                Step(2,1,">","move 1");
            }
            ui.Box(0,640,W,80,"#07131DF5");
            bool street = S.area == "city";
            ui.Text(25,644,W-193,street ? 39 : 70,game.Message ?? "Account restored.",24,White,true);
            if (street)
            {
                ui.Box(25,684,132,27,Mint);
                ui.Text(25,684,132,27,"CIVIC   /   PA",18,Ink,true,true);
                ui.Text(172,682,W-342,31,notices[bulletin],20,Mint);
            }
            ui.Text(W-164,644,148,70,$"TURN  {S.turns:000}",21,ui.Accent,true,true);
        }

        void Step(int x,int y,string text,string command) =>
            ui.Button(18+88*x,488+70*y,82,64,text,()=>Play(command));

        void Map()
        {
            ui.Box(W-211,99,192,221,"#07131DEB");
            ui.Text(W-201,105,172,28,"N    /    SECTOR",18,Muted,true,true);
            foreach (int p in Enumerable.Range(0,80).Where(data.Areas[S.area].Walk))
            {
                float x=W-207+p%10*20, y=287-p/10*21;
                var site = data.At(S.area,p);
                bool enemy = game.Local.Any(e=>e.revealed && e.cell==p);
                bool seen = S.seen.Contains(S.area+"/"+p);
                if (site?.kind=="hazard" && seen || site?.id=="SolCity" && !game.Has("rescued")) site=null;
                string tone = enemy ? Red : site!=null ? !string.IsNullOrEmpty(site.to) || site.kind=="hazard" ? Gold : Mint : seen ? "#7B95A1" : "#344959";
                ui.Box(x,y,18,19,p==S.cell ? White : tone);
                if (p==S.cell) ui.Text(x,y,18,19,"^>v<"[S.facing].ToString(),18,Ink,true,true);
                else if (site!=null) ui.Text(x,y,18,19,site.kind=="ladder" ? "H" : site.kind=="shop" ? "$" : "!",17,Ink,true,true);
            }
        }

        void Conversation()
        {
            var s = game.Here;
            Frame("Contact    /    " + s.name);
            bool portrait = !string.IsNullOrEmpty(s.model);
            if (portrait) ui.Portrait(45,130,180,kit.Portraits[s.model]);
            int x = portrait ? 252 : 45;
            string prompt = s.id == "Sol" && game.Has("rescued") ? "Sol is free. Take the eastern branch south to the return ladder." : s.text;
            ui.Text(x,111,W-x-52,215,prompt,30);
            for (int i=0;i<s.choices.Length;i++)
            {
                int index=i;
                var c = s.choices[i];
                bool blocked = c.recruit && (S.party.Count==4 || S.party.Any(m=>m.id==s.Person))
                    || !string.IsNullOrEmpty(c.job) && !S.party.Any(m=>m.job==c.job && m.hp>0)
                    || !string.IsNullOrEmpty(c.gift) && game.Has(s.id+"/"+i);
                ui.Button(45,318+81*i,W-90,73,c.label + (blocked ? "  /  unavailable" : ""),
                    blocked ? null : () => Play("choose "+index),i==0);
            }
        }

        void Battle()
        {
            var a = game.Actor;
            var e = game.Foes[target % game.Foes.Count];
            float w = W-528;
            ui.Box(257,99,w,90,Ink);
            bool sweep = game.Foes.Any(game.WindingUp);
            string active = a.name + (sweep ? "   /   INCOMING SWEEP" : "   /   ACTIVE");
            ui.Text(269,103,w-24,41,active,25,sweep ? Red : ui.Accent,true,true);
            ui.Text(269,145,w-24,35,string.Join("  >  ",game.Queue),21,White,true,true);
            string bearing = "";
            for (int d=0;d<4;d++)
                if (game.Sight(S.cell,e.cell) && Game.Distance(game.Next(d),e.cell)<Game.Distance(S.cell,e.cell))
                    bearing = "NESW"[(S.facing+d)%4].ToString();
            string label = $"{game.Type(e).name}   /   {e.hp} HP   /   {Game.Distance(S.cell,e.cell)} sq {bearing}";
            ui.Button(257,197,w,60,label + (game.Foes.Count>1 ? "   >" : ""),()=> { target++; Draw(); });
            var enemy = game.Type(e);
            string intent = game.Shielded(e) ? "Aide halves damage" : enemy.behavior == "ward" ? "Shields allies" :
                game.WindingUp(e) ? "Sweep next · defend" : enemy.behavior == "hunt" ? "Hunts lowest HP" :
                enemy.windupBonus>0 ? "Charges a row attack" : "Frontline attack";
            ui.Box(W-211,328,192,84,Ink);
            ui.Text(W-207,330,184,78,intent+"\n"+enemy.range+" sq · "+enemy.resist+" nano resist",18,Mint,true,true);
            if (game.Vent is Site pipe)
                ui.Button(298,415,W-542,59,$"Vent · interrupt all / {pipe.loss*3} dmg / risk {pipe.loss} HP",()=>Play("vent"));
            float col = (W-319)/3;
            void Option(int index, string text, Action fn, bool main=false) =>
                ui.Button(298+index%3*col,488+index/3*70,col-6,64,text,fn,main);
            var gun = game.Sheet(a).Weapon?.ammo == true;
            Option(0,"Attack" + (gun ? $"  [{S.bag.Count(i=>i=="round")}]" : ""),game.CanAttack(e)?()=>Play("attack "+e.id):null,true);
            Option(1,data.Jobs[a.job].ability+"  -2",a.nano < 2 || a.job=="Tech" && !game.CanOverride(e) || a.job == "Fighter" && (!game.InRange(e,1) || game.Protected(a)) ? null : () =>
            {
                if (a.job=="Medic") { action="medic "; Open("Target"); }
                else Play("ability "+e.id);
            });
            Option(2,"Nano",a.programs.Count>0 ? ()=> { action=e.id; Open("Nano"); } : null);
            Option(3,"Defend +2 NE",()=>Play("defend"));
            Option(4,"Use item",()=>Open("Inventory"));
            Option(5,a.rear?"To front":"To rear",()=>Play("row "+a.id));
        }

        void Programs()
        {
            Frame("Programs   /   " + game.Actor.nano + " NE");
            int i=0;
            foreach (var id in game.Actor.programs)
            {
                var p = data.Items[id];
                ui.Button(42,126+i*98,W-84,78,$"{p.name}    /    {p.energy} NE    /    "+(p.range>0 ? game.NanoDamage(game.Actor,p)+" dmg before resistance" : p.note),game.Actor.nano<p.energy ? null : ()=>
                {
                    if (string.IsNullOrEmpty(p.effect)) Play("cast "+id+" "+action);
                    else { action="cast "+id+" "; Open("Target"); }
                });
                i++;
            }
        }

        void Target()
        {
            Frame("Select recipient");
            int i=0;
            foreach (var m in S.party)
            {
                ui.Button(42,126+i*98,W-84,78,$"{m.name}    /    {m.hp} HP",()=>Play(action+m.id));
                i++;
            }
        }
    }
}
