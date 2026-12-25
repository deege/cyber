using System;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        void Members()
        {
            int i=0;
            foreach (var m in S.party)
            {
                int n=i++;
                float w=(W-48)/4;
                ui.Button(24+w*n,102,w-6,61,F("{0}  /  {1}",m.name,m.job),()=> { selected=n; Draw(); },selected==n);
            }
        }

        void Formation()
        {
            Frame(F("Formation    /    {0} of 4",S.party.Count));
            ui.Text(32,100,W-64,64,"A living front protects the rear from frontal melee. Moving rows in combat spends a turn.",23,Muted);
            int i=0;
            foreach (var m in S.party)
            {
                int y=177+i++*114;
                ui.Panel(28,y,W-56,104);
                ui.Portrait(37,y+8,88,kit.Portraits[kit.Role(m)],m.hp*3<=game.Sheet(m)["Health"]);
                ui.Text(138,y+7,W-762,45,F("{0}   /   {1}",m.name,m.job),25,White,true);
                ui.Text(138,y+53,W-762,41,m.hp<=0 ? "DOWN" : !m.rear ? "FRONT" : game.Protected(m) ? "REAR   /   covered" : "REAR   /   exposed",21,Mint);
                bool valid=m.hp>0 && (!game.Fighting || game.Actor==m);
                if (m!=game.Lead) ui.Button(W-619,y+17,174,70,game.AtErrand(m)?"Favor ready":game.Reflecting(m)?"Debrief":"Talk",m.hp>0?()=>Contact(m):null);
                ui.Button(W-437,y+17,192,70,m.rear?"Move forward":"Move back",valid?()=>Play("row "+m.id):null);
                ui.Button(W-235,y+17,192,70,m==game.Lead?"Protagonist":"Dismiss",game.Fighting || m==game.Lead ? null : ()=>Play("dismiss "+m.id));
            }
        }

        void Sheet()
        {
            var m=Person;
            var stats=new Stats(data,m,true);
            Frame(F("Personnel    /    LV {0}     {1} XP     {2} AP     {3} SP",m.level,m.xp,m.points,m.skills));
            Members();
            int i=0;
            foreach (string tab in new[]{"Attributes","Equipment","Training","Branches"})
            {
                int n=i++;
                float w=(W-48)/4;
                ui.Button(24+n*w,177,w-6,59,tab,()=> { page=n; Draw(); },page==n);
            }
            if (page==3) { Branches(m); return; }
            if (page==1) { Gear(m); return; }
            if (page==2) { Training(m,stats); return; }
            float split=M-70;
            ui.Text(32,246,split-32,36,"ATTRIBUTE       BASE   /   TOTAL",19,Muted,true);
            for(int k=0;k<Stats.Names.Length;k++)
            {
                string name=Stats.Names[k];
                int y=284+k*50;
                ui.Text(32,y,split-202,46,name,22);
                ui.Text(split-166,y,90,46,F("{0}   /   {1}",m.stats[k],stats[name]),22,Mint,true);
                if (!game.Fighting && m.points>0) ui.Button(split-69,y,60,47,"+",()=>Play("raise "+m.id+" "+name));
            }
            i=0;
            foreach (var pair in stats.Values.Where(k=>!Stats.Names.Contains(k.Key)).OrderBy(k=>k.Key))
            {
                float w=(W-split-30)*.5f,x=split+8+w*(i/8);
                int y=254+i%8*47;
                ui.Box(x,y,w-8,43);
                ui.Text(x+10,y,w-90,43,pair.Key,21);
                ui.Text(x+w-70,y,57,43,pair.Value.ToString(),22,ui.Accent,true,true);
                i++;
            }
        }

        void Gear(Member m)
        {
            int i=0;
            foreach (var slot in Stats.Slots)
            {
                var p = m.gear.Select(id=>data.Items[id]).FirstOrDefault(p=>p.slot==slot || slot=="Off" && p.twoHands);
                int y=251+i%6*65;
                float w=(W-325)*.5f,x=300+w*(i/6);
                ui.Button(x,y,w-8,59,F("{0}    /    {1}",slot,p?.name ?? "Empty"),
                    game.Fighting || p==null?null:()=>Play("remove "+m.id+" "+p.id));
                i++;
            }
            ui.Portrait(24,282,264,kit.Loadout(m));
            ui.Text(24,557,264,54,F("{0}   /   {1}",m.name,m.job),22,Mint,true,true);
            ui.Text(32,652,W-60,45,"Select a slot to remove gear. Install replacements in Inventory.",22,Muted);
        }

        void Training(Member m, Stats stats)
        {
            int i=0;
            foreach (var skill in Stats.Training)
            {
                bool learned=m.learned.Contains(skill);
                var e=data.Effects[skill];
                ui.Button(32,264+i++*83,M-63,73,F(learned?"{0}   +{1} {2}  /  learned":"{0}   +{1} {2}",skill,e.amount,e.stat),
                    learned || game.Fighting || m.skills<=0 ? null : ()=>Play("train "+m.id+" "+skill));
            }
            ui.Text(M,249,M-30,52,"PROGRAMS",21,Mint,true);
            ui.Text(M,301,M-32,58,m.programs.Count==0?"None":Join(", ",m.programs.Select(id=>(Phrase)data.Items[id].name)));
            ui.Text(M,362,M-32,52,"BONUSES   /   STATUS",21,Mint,true);
            ui.Text(M,416,M-32,211,Join("\n",stats.Sources),22);
        }

        void Inventory()
        {
            bool shop = screen=="Shop";
            var site=game.Here;
            Frame(F("{0}     /     {1} cr      {2} / {3} kg",shop?site.name:"Shared inventory",S.credits,game.Weight,game.Capacity));
            Members();
            if (ShowingHints && !shop && note.Empty)
            {
                Phrase tip=game.Fighting?"Choose a recipient above. Using a supply costs the active character one action.":
                    "Choose a crew member above. Select gear to compare and equip it. Your starting kit is already equipped.";
                ui.Text(26,645,W-52,54,tip,21,Mint,true,true);
            }
            if (shop && site.id=="care")
            {
                Phrase block=Person.hp<=0?"Revive first":Person.hp>=game.Sheet(Person)["Health"]?"HP full":
                    S.credits<game.Deductible?F("Need {0} more cr",game.Deductible-S.credits):default;
                Phrase label=block.Empty?F("Clinic / {0} · {1} cr",Person.name,game.Deductible):F("Clinic / {0}",block);
                ui.Button(M,575,M-28,61,label,block.Empty?()=>Play("clinic "+Person.id):null);
            }
            var filters=shop?new[]{"All","Sell"}:new[]{"All","Gear","Implant","Supply","Program"};
            int i=0;
            foreach (string f in filters)
            {
                float w=(W-48)/filters.Length;
                ui.Button(24+i++*w,179,w-6,60,shop && f=="All"?"Buy":f,() =>
                { filter=f; page=0; itemId=null; Draw(); },f==filter);
            }
            bool buying=shop && filter=="All";
            var items=(buying ? site.stock.AsEnumerable() : S.bag.Distinct())
                .Where(id=>shop || filter=="All" || data.Items[id].kind==filter).ToArray();
            page=Math.Max(0,Math.Min(page,(items.Length-1)/5));
            if (!items.Contains(itemId)) itemId=items.ElementAtOrDefault(page*5);
            i=0;
            foreach (string id in items.Skip(page*5).Take(5))
            {
                var p=data.Items[id];
                var count=buying?F("{0} cr",p.cost):F("x{0}",S.bag.Count(v=>v==id));
                ui.Button(24,257+i++*64,M-51,59,F("{0}    /    {1}",p.name,count),()=> {itemId=id; Draw();},itemId==id,ItemIcon(p));
            }
            if (items.Length>5)
            {
                ui.Button(24,582,M/2-29,57,"Previous",page==0?null:()=> {page--; itemId=items[page*5]; Draw();});
                ui.Button(M/2,582,M/2-29,57,"Next",(page+1)*5>=items.Length?null:()=> {page++; itemId=items[page*5]; Draw();});
            }
            if (itemId==null)
            {
                Phrase empty=shop?"Nothing in the pack to sell.":
                    filter is "Gear" or "Implant" ? "No spares. See worn items in Sheet / Equipment." :
                    filter=="All"?"The pack is empty.": "No items in this category.";
                ui.Text(32,266,W-64,80,empty,24,Muted,true,true);
                return;
            }
            ItemDetail(data.Items[itemId],shop,buying);
        }

        /// <summary>Compare the whole swap, including both slots displaced by a two-handed weapon.</summary>
        void CompareGear(Member m,Product p,bool shop)
        {
            var old=game.Replaced(m,p).ToArray();
            var before=game.Sheet(m);
            var after=new Stats(data,m,gear:m.gear.Except(old).Append(p.id));
            var changes=after.Values.Keys.Union(before.Values.Keys)
                .Select(key=>(key,delta:after[key]-before[key])).Where(v=>v.delta!=0).ToArray();
            float x=M+18,w=M-64;
            Phrase worn=old.Length==0 ? F("{0}   /   Empty slot",m.name) :
                F("Replaces {0}",Join(" + ",old.Select(id=>(Phrase)data.Items[id].name)));
            ui.Text(x,395,w,35,worn,21,White,true);
            var gains=changes.Where(c=>c.delta>0).Select(c=>F("+{0} {1}",c.delta,c.key)).ToArray();
            var losses=changes.Where(c=>c.delta<0).Select(c=>F("{0} {1}",c.delta,c.key)).ToArray();
            if (changes.Length==0) ui.Text(x,435,w,54,"No stat change",21,Muted);
            else
            {
                bool both=gains.Length>0 && losses.Length>0;
                if (gains.Length>0) ui.Text(x,435,w,both?30:58,Join("   ·   ",gains),21,Mint,true);
                if (losses.Length>0) ui.Text(x,both?465:435,w,both?30:58,Join("   ·   ",losses),21,Gold,true);
            }
            if (shop) return;
            int weight=game.Weight-p.weight+old.Sum(id=>data.Items[id].weight);
            int capacity=game.Capacity+after["Capacity"]-before["Capacity"];
            ui.Text(x,499,w,37,F("Pack after swap   /   {0} of {1} kg",weight,capacity),19,weight>capacity?Gold:Muted);
        }

        Phrase Purchase(Product p,bool bulk,out bool valid)
        {
            int cost=bulk?p.bulkCost:p.cost, count=bulk?p.bulk:1;
            long excess=game.Weight+(long)p.weight*count-game.Capacity;
            valid=S.credits>=cost && excess<=0;
            Phrase action=bulk?F("Buy {0}",count):"Buy";
            if (S.credits<cost) return F("{0}   /   Need {1} more cr",action,cost-S.credits);
            if (excess>0) return F("{0}   /   Free {1} kg",action,excess);
            return F("{0}   /   {1} cr",action,cost);
        }

        static string ItemIcon(Product p) => p.id switch
        {
            "bar" => "Wep_Shock_Stick", "gun" => "Wep_Pistol", "rifle" => "Wep_Rifle",
            "spark" or "spark3" => "Map_Fire",
            "round" => "Map_Ammo", "patch" => "Inventory_Healing", "wage" => "Inventory_Currency",
            _ => p.kind=="Program" ? "Inventory_Science" : p.kind=="Implant" ? "Inventory_Helmet" :
                p.kind=="Gear" ? "Inventory_Armor" : "Inventory_Chemistry"
        };

        void ItemDetail(Product p,bool shop,bool buying)
        {
            var m=Person;
            bool gear=!string.IsNullOrEmpty(p.slot);
            string type=gear ? (p.twoHands?"Main + Off":p.slot) : p.kind;
            int owned=S.bag.Count(id=>id==p.id);
            string command="use "+m.id+" "+p.id;
            Phrase label=F("Use on {0}",m.name);
            Phrase info=F("In pack   /   {0}",owned);
            bool valid=true;
            if (shop)
            {
                command=(buying?"buy ":"sell ")+p.id;
                label=buying?Purchase(p,false,out valid):F("Sell one   /   {0} cr",p.cost/2);
                if (!buying) info=F("After sale   /   {0} in pack   ·   {1} cr",owned-1,S.credits+p.cost/2);
            }
            else if (gear)
            {
                valid=!game.Fighting;
                command="equip "+m.id+" "+p.id;
                label=valid?F("Equip on {0}",m.name):"Locked in combat";
            }
            else if (p.kind=="Program")
            {
                valid=!game.Fighting && !m.programs.Contains(p.id);
                label=game.Fighting?"Locked in combat":valid?F("Teach {0}",m.name):"Already learned";
            }
            else if (p.kind=="Salvage") {valid=false; label="Sell at a shop";}
            else if (p.id=="round") {valid=false; label="Automatic with guns";}
            else if (p.id is "patch" or "shock" or "cell")
            {
                bool energy=p.id=="cell";
                int current=energy?m.nano:m.hp, max=game.Sheet(m)[energy?"Energy":"Health"];
                string unit=energy?"NE":"HP";
                valid=p.id=="shock"?m.hp==0:m.hp>0 && current<max;
                info=F("{0}   /   {1} of {2} {3}",m.name,current,max,unit);
                if (valid) label=F("Use on {0}   /   +{1} {2}",m.name,Math.Min(max-current,p.power),unit);
                else label=m.hp==0?"Revive first":p.id=="shock"?"For downed allies only":F("{0} full",unit);
            }
            else { valid=false; label="Unavailable"; }
            bool clinic=shop && game.Here.id=="care";
            ui.Panel(M,257,M-28,clinic?312:378);
            Phrase specs=F("{0}   /   {1} kg",type,p.weight);
            if (p.range>0) specs=F("{0}   /   {1} m",specs,world.Metres(p.range));
            int rounds=S.bag.Count(id=>id=="round");
            if (p.ammo) specs=F("{0}   /   {1} rounds",specs,rounds);
            if (p.kind=="Program")
            {
                specs=F("{0}   /   {1} NE",specs,p.energy);
                if (buying && m.programs.Contains(p.id)) info=F("{0} already knows this",m.name);
                else if ((!shop || buying) && p.range>0) info=F("{0}   /   {1} dmg before resistance",m.name,game.NanoDamage(m,p));
            }
            ui.Text(M+18,263,M-64,37,specs,20,Mint,true);
            ui.Text(M+18,300,M-64,46,p.name,25,White,true);
            ui.Text(M+18,346,M-64,45,p.ammo && rounds==0?"No ammo. Melee only until refilled.":p.note,20,Muted);
            if (buying && p.bulk>1)
            {
                ui.Text(M+18,391,M-64,48,info,21,White,true);
                var bulk=Purchase(p,true,out bool affordable);
                ui.Button(M+15,452,M-58,72,bulk,affordable?()=>Play("bulk "+p.id):null);
            }
            else if (gear && (!shop || buying)) CompareGear(m,p,shop);
            else ui.Text(M+18,402,M-64,75,info,21,White,true);
            ui.Button(M+15,clinic?498:546,M-58,clinic?62:72,label,valid?()=>Play(command):null,true);
        }
    }
}
