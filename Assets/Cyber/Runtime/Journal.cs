using System.Collections.Generic;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        int journalTab;

        void JournalTabs()
        {
            int i=0;
            foreach (string title in new[]{"Objectives","Dialogue","Activity","Statement"})
            {
                int n=i++;
                float width=(W-49)/4;
                ui.Button(26+n*width,101,width-8,60,title,()=>{journalTab=n; page=0; Draw();},journalTab==n);
            }
        }

        /// <summary>Use the same credit breakdown in the journal and at both chapter endings.</summary>
        void Statement(float x,int y,float width)
        {
            ui.Panel(x,y,width,504,Ink);
            ui.Text(x+20,y+5,width-40,47,"EXPEDITION STATEMENT",24,Mint,true);
            y+=55;
            void Line(Phrase name,int credits,bool total=false)
            {
                ui.Box(x+13,y,width-26,37,total?"#104031":"#0C211E");
                ui.Text(x+24,y,width-132,37,name,20,total?Mint:White,true);
                ui.Text(x+width-105,y,90,37,F("{0} cr",credits),20,credits<0?Red:Mint,true,true);
                y+=43;
            }
            Line("Opening balance",S.OpeningBalance);
            Line("Gross salvage",S.salvage);
            Line("Life™ withholding",-S.withheld);
            Line("Resale",S.sales);
            Line("Gear and supplies",-S.purchases);
            Line("Clinic",-S.care);
            Line("Coverage",-S.coverage);
            Line("Travel",-S.fares);
            Line("Favor filing fees",-S.favors);
            Line("Available balance",S.credits,true);
        }

        void Objectives()
        {
            ui.Panel(26,180,W-52,82);
            ui.Icon(43,194,52,"Map_Flag",Blue);
            ui.Text(110,184,W-162,74,Goal().text,28,White,true);
            var rows=new List<(Phrase title,Phrase hint,bool done)>();
            foreach (var m in S.party.Concat(S.reserve).Where(m=>m!=game.Lead))
            {
                var file=data.Sites[m.id];
                if (string.IsNullOrEmpty(file.perk)) continue;
                bool pending=game.Pending(m);
                rows.Add((m.name,pending?file.errand:file.thanks,!pending));
            }
            foreach (var q in data.Quests.Values.Where(q=>game.Has(q.id)))
                rows.Add((data.Sites[q.target].name,q.hint,true));
            int i=0;
            foreach (var row in rows.OrderBy(r=>r.done).Skip(page*4).Take(4))
            {
                int y=274+i++*84;
                ui.Box(26,y,W-52,78);
                ui.Text(44,y,207,78,row.title,21,White,true);
                ui.Text(265,y,W-480,78,row.hint,20,Muted);
                ui.Text(W-210,y,177,78,row.done?"Completed":"Favor",20,row.done?Mint:Gold,true,true);
            }
            if (rows.Count==0) ui.Text(42,291,W-84,92,"Your completed objectives and crew favors will appear here.",22,Muted);
            Pages(rows.Count,4);
        }

        void Dialogue()
        {
            int i=0;
            foreach (var record in S.journal.AsEnumerable().Reverse().Skip(page*3).Take(3))
            {
                if (!data.Sites.TryGetValue(record.site,out var site) || site.choices==null ||
                    record.choice<0 || record.choice>=site.choices.Length) continue;
                var choice=site.choices[record.choice];
                int y=178+i++*144;
                ui.Panel(26,y,W-52,136);
                ui.Text(43,y+3,W-86,38,F("T {0:000}   /   {1}     >     {2}",record.turn,site.name,choice.label),21,Mint,true);
                ui.Text(43,y+42,W-86,49,site.text,19,Muted);
                ui.Text(43,y+91,W-86,41,record.failed?choice.fail:choice.reply,20,record.failed?Red:White,true);
            }
            if (S.journal.Count==0) ui.Text(42,213,W-84,92,"No conversations recorded yet.",24,Muted);
            Pages(S.journal.Count,3);
        }

        void Pages(int count,int length)
        {
            ui.Button(26,618,193,67,"Previous",page==0?null:()=>{page--; Draw();});
            ui.Button(228,618,193,67,"Next",count<=(page+1)*length?null:()=>{page++; Draw();});
            ui.Text(455,618,W-490,67,F("Page {0} / {1}",page+1,System.Math.Max(1,(count+length-1)/length)),21,Mint);
        }
    }
}
