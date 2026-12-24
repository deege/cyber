using System;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        Mutant Mark { get; set; }

        /// <summary>Retain the selected combatant even when earlier entries die or allies join.</summary>
        void SyncTarget()
        {
            if (!game.Foes.Contains(Mark)) Mark=game.Foes.FirstOrDefault();
            bool visible=screen=="HUD" && Mark!=null && game.Sight(S.cell,Mark.cell);
            world.TargetYaw=visible?TargetYaw():0;
            world.Track(visible?Mark.id:null);
        }

        /// <summary>Frame an off-axis target without turning the party or consuming initiative.</summary>
        float TargetYaw()
        {
            int delta=Mark.cell-S.cell;
            int direction=delta>=10?0:delta<=-10?2:delta>0?1:3;
            return (direction-S.facing)*90;
        }

        internal bool CanSwitchTarget => game.Foes.Count>1;

        internal void CycleEnemy(int direction)
        {
            if (!CanSwitchTarget) return;
            int count=game.Foes.Count;
            SelectEnemy(game.Foes[(game.Foes.IndexOf(Mark)+direction+count)%count]);
        }

        internal Mutant TargetAt(UnityEngine.Vector2 point) => world.PickEnemy(game,point);

        internal void FlickTarget(UnityEngine.Vector2 direction) =>
            SelectEnemy(world.DirectionalEnemy(game,Mark,direction));

        internal void SelectEnemy(Mutant enemy)
        {
            if (enemy==null || !game.Foes.Contains(enemy)) return;
            world.Effects.HoldAim=false;
            Mark=enemy;
            Draw();
        }

        const int TargetHeight=81, TargetStep=TargetHeight+8;
        bool TargetsOnLeft => S.party.Count>2;

        void Battle()
        {
            ActionGrid(Edge,389);
            if (TargetsOnLeft)
            {
                int y=14;
                foreach (var foe in game.Foes)
                {
                    TargetCard(foe,16,y,game.Foes.Count>1);
                    y+=TargetStep;
                }
            }
            else
            {
                if (game.Foes.Count>1) EnemyList();
                TargetCard(Mark,Edge,BelowRoster,false);
            }
            Initiative();
            if (game.Vent!=null) VentKey(Edge,325);
            else
            {
                var job=data.Jobs[game.Actor.job];
                ui.Text(Edge+12,325,99,58,job.ability,19,Blue,true);
                ui.Text(Edge+127,325,241,58,game.Braced(Mark) && job.id=="Fighter"?"Guard only · cannot interrupt":job.brief,19,White);
            }
        }

        /// <summary>Group the enemy's reach and defenses with its health, separate from party initiative.</summary>
        void TargetCard(Mutant foe,float x,int y,bool selectable)
        {
            var type=game.Type(foe);
            bool selected=foe==Mark;
            string tone=selected?Red:Muted;
            if (selectable) ui.Button(x,y,380,TargetHeight,TargetName(foe),()=>SelectEnemy(foe),caption:"");
            else ui.Panel(x,y,380,TargetHeight,"#101C1BFA","#46605B");
            ui.Plate("Crosshair",x+13,y+9,24,24,tone);
            ui.Text(x+44,y+5,80,32,selected?"TARGET":"ENEMY",18,tone,true);
            ui.Text(x+131,y+4,235,33,TargetName(foe),23,White,true);
            Gauge(x+14,y+40,352,7,foe.hp,type.hp,tone);
            if (game.WindingUp(foe))
            {
                ui.Plate("Warning02",x+14,y+51,24,24,Gold);
                ui.Text(x+47,y+49,317,29,game.Threat(foe),19,Gold,true);
                return;
            }
            ui.Text(x+14,y+49,170,28,F("Attack reach  {0} m",world.Metres(type.range)),18,Muted,true);
            ui.Text(x+192,y+49,174,28,F("Blocks {0} nano dmg",game.Resistance(foe)),18,Muted,true);
        }

        /// <summary>Keep targeting available during boss broadcasts.</summary>
        void EncounterTools()
        {
            int y=Compact ? ListBottom+36 : TargetsOnLeft ? 14+game.Foes.Count*TargetStep :
                game.Foes.Count>1 ? ListBottom : 14;
            var boss=game.Boss;
            if (boss!=null && note.Empty)
            {
                var b=game.Type(boss);
                bool final=game.InFinalPhase(boss);
                string tone=final?Red:Gold;
                ui.Panel(16,y,340,111,"#03140DF2",tone);
                ui.Plate(final?"WarningTriangle":"SignalFull",28,y+10,30,30,tone);
                ui.Text(66,y+5,280,39,final?F("II   /   {0}",b.phase):F("I   /   {0}",b.name),21,tone,true);
                ui.Text(30,y+45,314,60,final?b.warning:b.intro,20,White,true);
                y+=119;
            }
            if (!Compact || tray)
                ui.Button(16,y+(Compact && !note.Empty?68:0),174,59,"Inspect",()=>Open("Inspect"),icon:"Map_Target",size:21);
        }

        void Initiative()
        {
            Phrase Name(string id)
            {
                var ally=S.party.Find(m=>m.id==id);
                return ally!=null?ally.name:TargetName(game.Foes.Find(e=>e.id==id));
            }
            var next=game.Upcoming.Select(Name).ToArray();
            int y=BelowRoster+(TargetsOnLeft?0:TargetStep);
            int height=317-y;
            ui.Panel(Edge,y,380,height);
            ui.Box(Edge+111,y+9,2,height-18,"#27624D");
            ui.Text(Edge+14,y+4,91,21,"ACTING",17,ui.Accent,true);
            ui.Text(Edge+14,y+24,91,height-28,game.Actor.name,23,White,true);
            ui.Text(Edge+127,y+4,239,21,"UP NEXT",17,Muted,true);
            ui.Text(Edge+127,y+24,239,height-28,next.Length==0?"End of round":Join("  ›  ",next),20,White,true);
        }

        void QuickBattle()
        {
            EnemyList();
            TurnStrip(16,ListBottom);
            int top=tray?554:632;
            if (tray)
            {
                ActionGrid(W-338,top);
                if (game.Vent!=null)
                {
                    top-=64;
                    VentKey(W-338,top);
                }
            }
            else ActionTile(0,W-130,top,116,72);
            int width=tray?168:116;
            string toggle=tray?"Hide Actions":"Actions";
            ui.Button(W-14-width,top-66,width,60,toggle,ToggleActions,caption:"");
            ui.Plate(tray?"ArrowDown02":"ArrowUp02",W-width-4,top-49,26,26,Mint);
            ui.Text(W-width+23,top-62,width-44,52,toggle,19,White,true,true);
        }

        /// <summary>Skip unavailable attacks and keep focus on the tray when opening or closing it.</summary>
        void ToggleActions()
        {
            tray=!tray;
            Draw(true);
            if (!tray) { ui.Focus("Actions"); return; }
            foreach (int index in Enumerable.Range(0,6))
            {
                var action=CombatAction(index);
                if (action.click==null) continue;
                ui.Focus(action.label.Render());
                break;
            }
        }

        int ListBottom => 14+game.Foes.Count*70;

        void EnemyList()
        {
            int y=14;
            foreach (var enemy in game.Foes)
            {
                EnemyRow(enemy,16,y,246);
                y+=70;
            }
        }

        /// <summary>Number identical names by spawn order so their names survive other deaths.</summary>
        Phrase TargetName(Mutant enemy)
        {
            string name=game.Type(enemy).name;
            var peers=S.enemies.Where(e=>e.revealed && data.Spawns[e.id].area==S.area && game.Type(e).name==name).ToList();
            return peers.Count>1?F("{0} #{1}",name,peers.IndexOf(enemy)+1):name;
        }

        void EnemyRow(Mutant enemy,float x,int y,int width)
        {
            bool selected=enemy==Mark;
            bool danger=game.WindingUp(enemy);
            var name=TargetName(enemy);
            ui.Button(x,y,width,64,name,()=>SelectEnemy(enemy),selected,caption:"");
            if (selected) ui.Icon(x+9,y+6,38,"Map_Target",Ink);
            if (danger) ui.Plate("Warning02",x+width-46,y+6,38,38,selected?Ink:Gold);
            int left=selected?51:16;
            ui.Text(x+left,y+5,width-left-(danger?49:13),38,name,22,selected?Ink:Muted,true);
            Gauge(x+13,y+47,width-26,8,enemy.hp,game.Type(enemy).hp,selected?Red:"#B5676A");
        }

        void TurnStrip(float x,int y)
        {
            var a=game.Actor;
            ui.Box(x,y,145,29,Ink);
            ui.Text(x+6,y,72,29,a.name,19,ui.Accent,true);
            ui.Plate("Bolt",x+80,y+3,23,23,ui.Accent);
            ui.Text(x+105,y,40,29,a.nano.ToString(),19,ui.Accent,true);
            var threat=game.WindingUp(Mark)?Mark:game.Foes.FirstOrDefault(game.WindingUp);
            if (threat==null)
            {
                if (game.Foes.Count>1)
                {
                    ui.Box(x+149,y,231,29,Ink);
                    ui.Text(x+149,y,231,29,TargetHint(),18,White,true,true);
                }
                return;
            }
            ui.Box(x+149,y,231,29,"#702128");
            ui.Text(x+149,y,231,29,game.Threat(threat),18,White,true,true);
        }

        void VentKey(float x,int y)
        {
            var pipe=game.Vent;
            int width=Compact?324:380;
            int cost=game.HazardLoss(pipe)??0;
            int power=Game.VentPower(pipe);
            ui.Button(x,y,width,58,"Vent",()=>Play("vent"),caption:"");
            ui.Plate("Air",x+10,y+14,30,30,Gold);
            ui.Text(x+45,y,57,58,"Vent",21,Gold,true);
            ui.Box(x+105,y+9,2,40,"#28624D");
            ui.Text(x+111,y+4,width-205,25,"Interrupt foes",18,White,true,true);
            ui.Text(x+111,y+28,width-205,25,F("Up to {0} dmg",power),18,Muted,true,true);
            ui.Box(x+width-90,y+9,2,40,"#28624D");
            ui.Text(x+width-86,y+4,78,25,game.Lead.name,18,White,true,true);
            ui.Text(x+width-86,y+28,78,25,cost==0?"Safe":F("-{0} HP",cost),18,cost==0?Mint:Red,true,true);
        }

        void ActionGrid(float x,int y)
        {
            int w=Compact?104:124, h=Compact?72:61;
            for (int i=0;i<6;i++) ActionTile(i,x+i%3*(w+4),y+i/3*(h+4),w,h);
        }

        (Phrase label,string icon,Action click) CombatAction(int index)
        {
            var a=game.Actor;
            var e=Mark;
            if (index==0)
            {
                var weapon=game.Weapon(a);
                Phrase attack=weapon?.ammo==true?F("Attack [{0}]",S.bag.Count(i=>i=="round")):"Attack";
                return (attack,weapon==null?"Inventory_Weapon":ItemIcon(weapon),game.CanAttack(e)?()=>Play("attack "+e.id):null);
            }
            if (index==1)
            {
                bool ready=a.nano>=2 && (a.job=="Tech"?game.CanOverride(e):a.job=="Fighter"?
                    game.InRange(e,1) && !game.Protected(a):a.job=="Medic" || game.InRange(e,3));
                return (F("{0}  -2",data.Jobs[a.job].ability),"Map_Lightning",ready?()=>
                {
                    if (a.job=="Medic") { action="medic "; Open("Target"); }
                    else Play("ability "+e.id);
                }:null);
            }
            if (index==2) return ("Nano","Inventory_Science",a.programs.Count>0?()=>{ action=e.id; Open("Nano"); }:null);
            if (index==3) return ("Defend +2 NE","Inventory_Armor",()=>Play("defend"));
            if (index==4) return ("Use item","Inventory_Healing",()=>Open("Inventory"));
            return (a.rear?"To front":"To rear","Inventory_Helmet",()=>Play("row "+a.id));
        }

        void ActionTile(int index,float x,int y,int width,int height)
        {
            var (label,icon,click)=CombatAction(index);
            ui.Button(x,y,width,height,label,click,index==0,caption:"");
            if (Compact && !(tray && (ShowingHints || Preferences.Contrast)))
            {
                QuickIcon(index,x+width/2,y,icon,label,click==null?"#638D7A":index==0?Ink:Mint);
                return;
            }
            if (Compact)
            {
                string shade=click==null?Muted:index==0?Ink:White;
                if (index==3) ui.Plate("Shield",x+width/2-17,y+4,34,34,shade);
                else ui.Icon(x+width/2-17,y+4,34,icon,shade);
                ui.Text(x+4,y+38,width-8,30,label,18,shade,true,true);
                return;
            }
            string tone=click==null?Muted:index==0?Ink:White;
            ui.Icon(x+width/2-16,y+4,32,icon,click==null?"#638D7A":index==0?Ink:Mint);
            ui.Text(x+4,y+34,width-8,height-36,label,19,tone,true,true);
        }

        /// <summary>Preserve the full button identity while showing only tactical details beside the glyph.</summary>
        void QuickIcon(int index,float center,int y,string icon,Phrase label,string tone)
        {
            if (index==1)
            {
                ui.Plate("Bolt",center-19,y+5,38,38,tone);
                ui.Text(center-49,y+42,98,25,label,18,tone,true,true);
            }
            else if (index==3)
            {
                ui.Plate("Shield",center-44,y+13,46,46,tone);
                ui.Plate("Bolt",center+23,y+24,24,24,tone);
                ui.Text(center-1,y+11,31,50,"+2",20,tone,true,true);
            }
            else if (index==4) ui.Plate("HealthKit",center-23,y+13,46,46,tone);
            else if (index==5)
            {
                ui.Icon(center-41,y+10,52,icon,tone);
                ui.Plate(game.Actor.rear?"ArrowUp02":"ArrowDown02",center+12,y+21,30,30,tone);
            }
            else if (index==0 && game.Weapon(game.Actor)?.ammo==true)
            {
                ui.Icon(center-45,y+9,54,icon,tone);
                ui.Text(center+9,y+12,38,48,S.bag.Count(id=>id=="round").ToString(),22,tone,true,true);
            }
            else ui.Icon(center-27,y+9,54,icon,tone);
        }

        internal void CombatKey(int index)
        {
            if (!game.Fighting) return;
            var click=CombatAction(index).click;
            if (click!=null) click();
            else { note="Unavailable · check range, row or energy."; Draw(); }
        }
    }
}
