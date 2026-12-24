using System;
using UnityEngine;
using static Cyber.Phrase;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        const string SupportAddress="support@deege.games";
        readonly string[] topics={"Bug report","Balance","Suggestion"};
        readonly string[] questions={
            "What happened?\nWhat did you expect?\nHow can we reproduce it?",
            "What felt too easy or too hard?\nWhat did you try?",
            "What would you change?\nHow would it help?"
        };
        static string PlatformName => Application.platform switch
        {
            RuntimePlatform.OSXPlayer=>"macOS",
            RuntimePlatform.IPhonePlayer=>"iOS",
            RuntimePlatform.LinuxPlayer=>"Linux",
            RuntimePlatform.WindowsPlayer=>"Windows",
            _=>Application.platform.ToString()
        };
        int topic;
        bool includeDetails;

        void OpenFeedback()
        {
            infoParent=screen;
            topic=0;
            includeDetails=false;
            Open("Feedback");
        }

        Phrase ReportTitle => F("Terms of Survival v{0}   /   {1}",Application.version,topics[topic]);

        /// <summary>The preview, clipboard and email share one localized message. Never attach files or identifiers.</summary>
        Phrase Report()
        {
            Phrase header=ReportTitle;
            if (includeDetails)
            {
                Phrase display=F("{0}   /   {1} × {2}",PlatformName,Screen.width,Screen.height);
                header=Join("\n",new[]{header,display});
                if (infoParent!="Menu")
                {
                    Phrase run=F("{0}   /   Turn {1}   /   {2}   /   Party {3}",
                        data.Areas[S.area].name,S.turns,game.Lead.job,S.party.Count);
                    header=Join("\n",new[]{header,run});
                }
            }
            return Join("\n\n",new[]{header,(Phrase)questions[topic]});
        }

        void Feedback()
        {
            Frame("Playtest feedback");
            float left=34, width=Mathf.Min(380,W*.33f);
            float right=left+width+25, space=W-right-34;
            ui.Text(left,106,width,49,"Topic",25,ui.Accent,true);
            for (int i=0;i<topics.Length;i++)
            {
                int choice=i;
                ui.Button(left,166+84*i,width,73,topics[i],()=>{ topic=choice; note=""; Draw(); },i==topic);
            }
            ui.Button(left,435,width,73,includeDetails?"Details   /   On":"Details   /   Off",
                ()=>{ includeDetails=!includeDetails; note=""; Draw(); });
            ui.Text(left,516,width,114,infoParent=="Menu"?"Add platform and screen size.":
                "Add platform, screen size, area, turn, class and party size.",21,Muted);

            ui.Text(right,106,space,49,"Report preview",25,ui.Accent,true);
            ui.Panel(right,165,space,286,Ink);
            ui.Text(right+19,177,space-38,262,Report(),22,White);
            ui.Text(right,461,space,81,"Copy the template or open your mail app to add answers and send it yourself.",21,White);
            ui.Button(right,555,space*.43f-6,76,"Copy report",()=>ExportReport(false));
            ui.Button(right+space*.43f+6,555,space*.57f-6,76,"Open email draft",()=>ExportReport(true),true);
            if (note.Empty) ui.Text(34,641,W-68,54,SupportAddress,22,ui.Accent,true,true);
        }

        void ExportReport(bool email)
        {
            string body=Language.Show(Report());
            string subject=Language.Show(ReportTitle);
            string output=email?
                $"mailto:{SupportAddress}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(body)}":body;
            try
            {
#if CYBER_SMOKE
                if (folder!=null) capturedReport=output;
                else
#endif
                if (email) Application.OpenURL(output);
                else GUIUtility.systemCopyBuffer=output;
                note=email?F("No mail app? Copy the report and email {0}.",SupportAddress):"Report copied. Paste it into your message.";
            }
            catch (Exception)
            {
                note=F("Could not open or copy the report. Contact {0}.",SupportAddress);
            }
            Draw();
        }
    }
}
