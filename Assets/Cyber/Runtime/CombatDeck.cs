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
                string block=AbilityBlock();
                ui.Text(Edge+12,325,109,58,job.ability,19,Blue,true);
                ui.Text(Edge+127,325,241,58,block??(game.Braced(Mark) && job.id=="Fighter"?"Hit and guard · no interrupt":job.brief),19,block==null?White:Gold);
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
            if (selected) ui.Plate("Crosshair",x+10,y+7,28,28,Red);
            ui.Text(x+42,y+5,76,32,selected?"Target":"Enemy",18,tone,true);
            ui.Text(x+122,y+4,163,33,TargetName(foe),22,White,true);
            ui.Text(x+288,y+5,81,32,F("{0} HP",foe.hp),18,tone,true,true);
            Gauge(x+14,y+40,352,7,foe.hp,type.hp,tone);
            if (game.WindingUp(foe))
            {
                ui.Plate("Warning02",x+14,y+51,24,24,Gold);
                ui.Text(x+47,y+49,317,29,game.Threat(foe),19,Gold,true);
                return;
            }
            ui.Text(x+14,y+49,170,28,F("Reach  {0} m",world.Metres(type.range)),18,Muted,true);
            if (game.RepeatClaim(foe)) ui.Text(x+192,y+49,174,28,"Repeat · 1/3 dmg",18,Gold,true);
            else if (game.Shielded(foe)) ui.Text(x+192,y+49,174,28,"Aide shield",18,Gold,true);
            else if (game.Resistance(foe)>0)
                ui.Text(x+192,y+49,174,28,F("Blocks {0} nano dmg",game.Resistance(foe)),18,Muted,true);
        }

        /// <summary>Keep Inspect with the targets and boss broadcasts below the overhead marker.</summary>
        void EncounterTools()
        {
            int y=Compact ? ListBottom+36 : TargetsOnLeft ? 14+game.Foes.Count*TargetStep :
                game.Foes.Count>1 ? ListBottom : 14;
            if (!Compact || tray)
                ui.Button(16,y+(Compact && !note.Empty?68:0),174,59,"Inspect",()=>Open("Inspect"),icon:"Map_Target",size:21);
            var boss=game.Boss;
            if (boss!=null && note.Empty)
            {
                y=Compact?455:517;
                var b=game.Type(boss);
                bool final=game.InFinalPhase(boss);
                string tone=final?Red:Gold;
                ui.Panel(16,y,340,111,"#03140DF2",tone);
                ui.Plate(final?"WarningTriangle":"SignalFull",28,y+10,30,30,tone);
                ui.Text(66,y+5,280,39,final?F("II   /   {0}",b.phase):F("I   /   {0}",b.name),21,tone,true);
                ui.Text(30,y+45,314,60,final?b.warning:b.intro,20,White,true);
            }
        }

        Phrase TurnName(string id)
        {
            var ally=S.party.Find(m=>m.id==id);
            return ally!=null?ally.name:TargetName(game.Foes.Find(e=>e.id==id));
        }

        void Initiative()
        {
            var next=game.Upcoming.Select(TurnName).ToArray();
            int y=BelowRoster+(TargetsOnLeft?0:TargetStep);
            int height=317-y;
            ui.Panel(Edge,y,380,height);
            ui.Box(Edge+111,y+9,2,height-18,"#27624D");
            ui.Text(Edge+14,y+4,91,21,"Acting",17,ui.Accent,true);
            ui.Text(Edge+14,y+24,91,height-28,game.Actor.name,23,White,true);
            ui.Text(Edge+127,y+4,239,21,"Up next",17,Muted,true);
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
                var next=game.Upcoming.FirstOrDefault();
                ui.Box(x+149,y,231,29,Ink);
                ui.Text(x+149,y,231,29,ShowingHints && game.Foes.Count>1?TargetHint():
                    next==null?"End of round":F("Next · {0}",TurnName(next)),18,White,true,true);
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

        /// <summary>Empty guns fall back to melee, including the front row requirement.</summary>
        string AttackBlock()
        {
            if (game.CanAttack(Mark)) return null;
            bool ranged=game.Weapon(game.Actor)?.ammo==true;
            bool empty=ranged && !S.bag.Contains("round");
            if (game.Protected(game.Actor) && (empty || !ranged)) return "Rear row";
            return empty?"No ammo":"Out of range";
        }

        /// <summary>Use the same eligibility check for ability buttons, shortcuts and inspection.</summary>
        string AbilityBlock()
        {
            var a=game.Actor;
            if (a.nano<2) return "Need 2 NE";
            if (a.job=="Medic") return null;
            if (a.job=="Fighter" && game.Protected(a)) return "Rear row";
            if (!game.InRange(Mark,a.job=="Fighter"?1:3)) return "Out of range";
            return a.job=="Tech" && !game.CanOverride(Mark)?"Override locked":null;
        }

        int Recharge(Stats stats=null) => Math.Min(2,(stats??game.Sheet(game.Actor))["Energy"]-game.Actor.nano);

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
                return (F("{0}  ·  2 NE",data.Jobs[a.job].ability),"Map_Lightning",AbilityBlock()==null?()=>
                {
                    if (a.job=="Medic") { action="medic "; Open("Target"); }
                    else Play("ability "+e.id);
                }:null);
            }
            if (index==2) return ("Nano","Inventory_Science",a.programs.Count>0?()=>{ action=e.id; Open("Nano"); }:null);
            if (index==3) return ("Defend","Inventory_Armor",()=>Play("defend"));
            if (index==4) return ("Use item","Inventory_Healing",()=>Open("Inventory"));
            return (a.rear?"To front":"To rear","Inventory_Helmet",()=>Play("row "+a.id));
        }

        void ActionTile(int index,float x,int y,int width,int height)
        {
            var (label,icon,click)=CombatAction(index);
            ui.Button(x,y,width,height,label,click,index==0,caption:"");
            if (index==4 && S.SupplyHint(data,game.Actor) is string supply)
            {
                int count=S.bag.Count(id=>id==supply);
                ui.Text(x+4,y+3,width-8,28,F("{0} ×{1}",data.Items[supply].name,count),17,supply=="patch"?Gold:Blue,true,true);
                ui.Text(x+4,y+32,width-8,height-35,label,18,White,true,true);
                return;
            }
            if (Compact && !(tray && (ShowingHints || Preferences.Contrast)))
            {
                QuickIcon(index,x+width/2,y,icon,label,click==null?"#638D7A":index==0?Ink:Mint);
                return;
            }
            string tone=click==null?Muted:index==0?Ink:White;
            string tint=click==null?"#638D7A":index==0?Ink:Mint;
            float center=x+width/2;
            int top=Compact?38:32;
            if (index==1 || index==3)
            {
                bool cost=index==1;
                int gain=cost?0:Recharge();
                ui.Plate(cost?"Bolt":"Shield",center-(cost || gain>0?44:14),y+4,27,27,tint);
                if (cost || gain>0)
                    ui.Text(center-16,y+3,64,28,cost?"2 NE":F("+{0} NE",gain),17,click==null?Muted:cost?Blue:Mint,true,true);
                label=cost?data.Jobs[game.Actor.job].ability:"Defend";
            }
            else
            {
                if (index==0 && click==null) label=AttackBlock();
                ui.Icon(center-15,y+3,30,icon,tint);
            }
            ui.Text(x+4,y+top,width-8,height-top-3,label,18,tone,true,true);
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
                int gain=Recharge();
                ui.Plate("Shield",center-(gain>0?44:23),y+13,46,46,tone);
                if (gain==0) return;
                ui.Plate("Bolt",center+23,y+24,24,24,tone);
                ui.Text(center-1,y+11,31,50,F("+{0}",gain),20,tone,true,true);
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
            else { note=index==0?AttackBlock():index==1?AbilityBlock():"No programs learned"; Draw(); }
        }
    }
}
