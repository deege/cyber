using System;
using System.Linq;
using static Cyber.Portal;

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
                ui.Button(24+w*n,102,w-6,61,m.name+"  /  "+m.job,()=> { selected=n; Draw(); },selected==n);
            }
        }

        void Formation()
        {
            Frame("Formation    /    "+S.party.Count+" of 4");
            ui.Text(32,100,W-64,64,"A living front protects the rear from frontal melee. Moving rows in combat spends a turn.",23,Muted);
            int i=0;
            foreach (var m in S.party)
            {
                int y=177+i++*114;
                ui.Box(28,y,W-56,104);
                ui.Portrait(37,y+8,88,kit.Portraits[kit.Role(m)]);
                ui.Text(138,y+7,W-762,45,m.name+"   /   "+m.job,25,White,true);
                ui.Text(138,y+53,W-762,41,m.hp<=0 ? "DOWN" : !m.rear ? "FRONT" : game.Protected(m) ? "REAR   /   covered" : "REAR   /   exposed",21,Mint);
                bool valid=m.hp>0 && (!game.Fighting || game.Actor==m);
                if (m!=game.Lead) ui.Button(W-619,y+17,174,70,game.AtErrand(m)?"Favor ready":"Talk",()=>Contact(m));
                ui.Button(W-437,y+17,192,70,m.rear?"Move forward":"Move back",valid?()=>Play("row "+m.id):null);
                ui.Button(W-235,y+17,192,70,m==game.Lead?"Protagonist":"Dismiss",game.Fighting || m==game.Lead ? null : ()=>Play("dismiss "+m.id));
            }
        }

        void Sheet()
        {
            var m=Person;
            var stats=new Stats(data,m,true);
            Frame($"Personnel    /    LV {m.level}     {m.xp} XP     {m.points} AP     {m.skills} SP");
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
                ui.Text(split-166,y,90,46,m.stats[k]+"   /   "+stats[name],22,Mint,true);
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
                ui.Button(x,y,w-8,59,slot+"    /    "+(p?.name ?? "Empty"),
                    game.Fighting || p==null?null:()=>Play("remove "+m.id+" "+p.id));
                i++;
            }
            ui.Portrait(24,282,264,kit.Loadout(m));
            ui.Text(24,557,264,54,m.name + "   /   " + m.job,22,Mint,true,true);
            ui.Text(32,652,W-60,45,"Select a slot to remove gear. Install replacements in Inventory.",22,Muted);
        }

        void Training(Member m, Stats stats)
        {
            int i=0;
            foreach (var skill in Stats.Training)
            {
                bool learned=m.learned.Contains(skill);
                var e=data.Effects[skill];
                ui.Button(32,264+i++*83,M-63,73,$"{skill}   +{e.amount} {e.stat}"+(learned?"  /  learned":""),
                    learned || game.Fighting || m.skills<=0 ? null : ()=>Play("train "+m.id+" "+skill));
            }
            ui.Text(M,249,M-30,52,"PROGRAMS",21,Mint,true);
            ui.Text(M,301,M-32,58,m.programs.Count==0?"None":string.Join(", ",m.programs.Select(id=>data.Items[id].name)));
            ui.Text(M,362,M-32,52,"BONUSES   /   STATUS",21,Mint,true);
            ui.Text(M,416,M-32,211,string.Join("\n",stats.Sources),22);
        }

        void Inventory()
        {
            bool shop = screen=="Shop";
            var site=game.Here;
            Frame((shop?site.name:"Shared inventory")+$"     /     {S.credits} cr      {game.Weight} / {game.Capacity} kg");
            Members();
            if (shop && site.id=="care")
            {
                bool can=Person.hp>0 && Person.hp<game.Sheet(Person)["Health"] && S.credits>=game.Deductible;
                ui.Button(M,575,M-28,61,"Clinic / "+Person.name+" · "+game.Deductible+" cr",can?()=>Play("clinic "+Person.id):null);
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
            if (!items.Contains(itemId)) itemId=items.FirstOrDefault();
            page=Math.Max(0,Math.Min(page,(items.Length-1)/5));
            i=0;
            foreach (string id in items.Skip(page*5).Take(5))
            {
                var p=data.Items[id];
                string count=buying?p.cost+" cr":"x"+S.bag.Count(v=>v==id);
                ui.Button(24,257+i++*64,M-51,59,p.name+"    /    "+count,()=> {itemId=id; Draw();},itemId==id);
            }
            if (items.Length>5)
            {
                ui.Button(24,582,M/2-29,57,"Previous",page==0?null:()=> {page--; itemId=items[page*5]; Draw();});
                ui.Button(M/2,582,M/2-29,57,"Next",(page+1)*5>=items.Length?null:()=> {page++; itemId=items[page*5]; Draw();});
            }
            if (itemId==null) { ui.Text(M,278,M-34,77,"No matching stock.",25,Muted); return; }
            ItemDetail(data.Items[itemId],shop,buying);
        }

        string Description(Product p)
        {
            if (p==null) return "Empty";
            string result=p.name;
            if (p.range>0) result+=$"   +{p.power}   /   {p.range} sq";
            if (!string.IsNullOrEmpty(p.effect))
            {
                var e=data.Effects[p.effect];
                result+=$"   +{e.amount} {e.stat}";
            }
            return result;
        }

        void ItemDetail(Product p,bool shop,bool buying)
        {
            var m=Person;
            bool gear=!string.IsNullOrEmpty(p.slot);
            string type=gear ? (p.twoHands?"Main + Off":p.slot) : p.kind;
            string command="use "+m.id+" "+p.id, label="Use on "+m.name;
            bool valid=true;
            if (shop)
            {
                command=(buying?"buy ":"sell ")+p.id;
                valid=!buying || S.credits>=p.cost && game.Weight+p.weight<=game.Capacity;
                label=buying?valid?"Buy   /   "+p.cost+" cr":"Check credits or capacity":"Sell   /   "+p.cost/2+" cr";
            }
            else if (gear)
            {
                valid=!game.Fighting;
                command="equip "+m.id+" "+p.id;
                label=valid?"Equip on "+m.name:"Locked in combat";
            }
            else if (p.kind=="Program")
            {
                valid=!game.Fighting && !m.programs.Contains(p.id);
                label=game.Fighting?"Locked in combat":valid?"Learn program":"Already learned";
            }
            else if (p.kind=="Salvage") {valid=false; label="Sell at a shop";}
            else if (p.id=="round") {valid=false; label="Automatic with guns";}
            else if (p.id=="patch" && (m.hp<=0 || m.hp>=game.Sheet(m)["Health"]) ||
                p.id=="shock" && m.hp>0 || p.id=="cell" && (m.hp<=0 || m.nano>=game.Sheet(m)["Energy"]))
            { valid=false; label="No effect on "+m.name; }
            bool clinic=shop && game.Here.id=="care";
            ui.Box(M,257,M-28,clinic?312:378);
            ui.Text(M+18,270,M-72,43,type.ToUpperInvariant()+"    /    "+p.weight+" kg",20,Mint,true);
            ui.Text(M+18,315,M-72,56,Description(p),25,White,true);
            ui.Text(M+18,372,M-72,61,p.note,22,Muted);
            string compare=gear ? "On "+m.name+"   /   "+string.Join(", ",game.Replaced(m,p).Select(id=>Description(data.Items[id])).DefaultIfEmpty("Empty")) :
                shop?game.Here.text:$"{m.name}    {m.hp} HP   /   {m.nano} NE";
            ui.Text(M+18,434,M-72,clinic?60:80,compare,21);
            ui.Button(M+15,clinic?498:546,M-58,clinic?62:72,label,valid?()=>Play(command):null,true);
        }
    }
}
