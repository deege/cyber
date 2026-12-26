using System;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        /// <summary>Preview the current actor's attack before any roll, action or resource spend.</summary>
        void Inspect()
        {
            var a=game.Actor;
            var stats=game.Sheet(a);
            var e=Mark;
            bool gun=stats.Weapon?.ammo==true && S.bag.Contains("round");
            int power=stats[gun?"Ranged":"Melee"];
            int damage=game.Resolved(e,power-game.Armor(e));
            bool aide=game.Shielded(e);
            Phrase coverage=aide?"Aide shield active":"Unshielded";
            if (game.RepeatClaim(e)) coverage="Repeat claim · 1/3 damage";
            else if (game.GroupCoverage(e)) coverage=aide?"Aide shield · repeats 1/3":"Group coverage · repeats 1/3";
            Frame(F("{0}   /   {1}",a.name,TargetName(e)));
            ui.Text(32,102,W-68,56,F("Armor {0}    /    Nano resist {1}    /    {2}",game.Armor(e),
                game.Resistance(e),coverage),23,Gold,true);
            int y=169;
            void Row(Phrase title,Phrase info,string block=null,int cost=0)
            {
                bool ready=block==null;
                ui.Panel(28,y,W-56,74);
                ui.Text(46,y,218,cost>0?40:74,title,22,ready?Mint:Muted,true);
                if (cost>0) ui.Text(46,y+38,218,32,F("{0} NE",cost),19,Blue,true);
                ui.Text(268,y,W-478,74,info,21,White);
                ui.Text(W-200,y,160,74,block??"Ready",19,ready?Mint:Red,true,true);
                y+=83;
            }
            Row("Attack",F("{0} dmg   /   {1}% hit   /   {2}% critical   /   {3}",damage,
                Math.Min(100,stats["Accuracy"]),Math.Min(100,stats["Critical"]),gun?"1 round":stats.Weapon?.ammo==true?"Empty · melee":"Melee"),AttackBlock());
            Phrase effect=a.job=="Medic"?F("Restore up to {0} HP, revive, purge and shield.",stats.MedicPower):
                a.job=="Fighter"?F(game.Braced(e)?"{0} dmg and guard. Target resists interrupt.":"{0} dmg, guard and interrupt.",game.Resolved(e,game.BreachPower(e))):
                a.job=="Tech"?F("{0} dmg, interrupt or cancel a turn.",game.Resolved(e,stats.OverridePower)):
                F("{0} dmg, arcs to another target.",game.Resolved(e,stats.PulsePower));
            Row(data.Jobs[a.job].ability,effect,AbilityBlock(),2);
            foreach (string id in a.programs)
            {
                var p=data.Items[id];
                bool offensive=string.IsNullOrEmpty(p.effect);
                Phrase info=offensive?F("{0} dmg   /   {1} m range",game.Resolved(e,game.ProgramPower(a,p,e)),
                    world.Metres(p.range)):p.note;
                Row(p.name,info,ProgramBlock(p),p.energy);
            }
            int gain=Recharge(stats);
            Row("Defend",gain>0?F("Block pushes, clear aim jams and regain {0} NE.",gain):"Block pushes and clear aim jams. Energy full.");
            ui.Text(31,666,W-62,40,game.Foes.Count>1?F("{0}. Switching is free. Inspect shows the current target.",TargetHint()):
                "Damage includes defenses and remaining health. Critical hits may deal more.",19,Muted);
        }
    }
}
