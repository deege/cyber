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
            Frame(F("{0}   /   {1}",a.name,TargetName(e)));
            ui.Text(32,102,W-68,56,F("Armor {0}    /    Nano resist {1}    /    {2}",game.Armor(e),
                game.Resistance(e),game.Shielded(e)?"Aide shield active":"Unshielded"),23,Gold,true);
            int y=169;
            void Row(Phrase title,Phrase info,bool ready,string reason="Out of range")
            {
                ui.Panel(28,y,W-56,74);
                ui.Text(46,y,218,74,title,22,ready?Mint:Muted,true);
                ui.Text(268,y,W-478,74,info,21,White);
                ui.Text(W-200,y,160,74,ready?"Ready":reason,19,ready?Mint:Red,true,true);
                y+=83;
            }
            Row("Attack",F("{0} dmg   /   {1}% hit   /   {2}% critical   /   {3}",damage,
                Math.Min(100,stats["Accuracy"]),Math.Min(100,stats["Critical"]),gun?"1 round":stats.Weapon?.ammo==true?"Empty · melee":"Melee"),game.CanAttack(e),
                !gun && game.Protected(a)?"Rear row":"Out of range");
            Phrase effect=a.job=="Medic"?F("Restore up to {0} HP, revive, purge and shield.",14+stats["Nano"]):
                a.job=="Fighter"?F(game.Braced(e)?"{0} dmg and guard. Target resists interrupt.":"{0} dmg, guard and interrupt.",game.Resolved(e,game.BreachPower(e))):
                a.job=="Tech"?F("{0} dmg, interrupt or cancel a turn.",game.Resolved(e,stats["Tech"]+6)):
                F("{0} dmg, arcs to another target.",game.Resolved(e,stats["Nano"]+3));
            Row(F("{0}   /   2 NE",data.Jobs[a.job].ability),effect,CombatAction(1).click!=null,
                a.nano<2?"Low energy":a.job=="Fighter" && game.Protected(a)?"Rear row":
                a.job=="Tech" && game.InRange(e,3)?"Locked":"Out of range");
            foreach (string id in a.programs)
            {
                var p=data.Items[id];
                bool offensive=string.IsNullOrEmpty(p.effect);
                Phrase info=offensive?F("{0} dmg   /   {1} m range",game.Resolved(e,game.NanoDamage(a,p)-game.Resistance(e)),
                    world.Metres(p.range)):p.note;
                Row(F("{0}   /   {1} NE",p.name,p.energy),info,a.nano>=p.energy && (!offensive || game.InRange(e,p.range)),a.nano<p.energy?"Low energy":"Out of range");
            }
            Row("Defend","Block pushes, clear aim jams and regain 2 NE.",true);
            ui.Text(31,666,W-62,40,game.Foes.Count>1?F("{0}. Switching is free. Inspect shows the current target.",TargetHint()):
                "Damage includes defenses and remaining health. Critical hits may deal more.",19,Muted);
        }
    }
}
