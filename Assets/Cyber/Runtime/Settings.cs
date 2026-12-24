using System;
using static Cyber.Phrase;
using static Cyber.Portal;
using static Cyber.Preferences;

namespace Cyber
{
    internal sealed partial class Shell
    {
        string settingsParent;

        void OpenSettings()
        {
            settingsParent=screen;
            Open("Settings");
        }

        void ChangeSetting(Action change)
        {
            change();
            Preferences.Save();
            Soundscape.Apply();
            Draw();
        }

        void Settings()
        {
            Frame("Settings");
            float left=34, right=M+12, width=M-46;
            void Option(float x,float y,Phrase label,Action change) =>
                ui.Button(x,y,width,74,label,()=>ChangeSetting(change));
            Phrase Toggle(Phrase label,bool on) => F("{0}   /   {1}",label,(Phrase)(on?"On":"Off"));

            ui.Text(left,102,width,53,"Display",29,ui.Accent,true);
            ui.Text(right,102,width,53,"Audio",29,ui.Accent,true);
            float row=Language.Multiple && CanScreenshot?78:97;
            Level(left,172,width,"Text size",TextSize,100,130,15,v=>TextSize=v);
            Option(left,172+row,Toggle("High contrast",Contrast),()=>Contrast=!Contrast);
            Option(left,172+2*row,Toggle("Reduce motion",ReducedMotion),()=>ReducedMotion=!ReducedMotion);
            Phrase color=Accent==Mint?"Cyber green":Accent==Gold?"Amber":"Ice";
            Option(left,172+3*row,F("Accent   /   {0}",color),()=>Accent=Accent==Mint?Gold:Accent==Gold?Blue:Mint);
            if (CanScreenshot) Option(left,172+4*row,Toggle("Screenshot icon",ScreenshotIcon),()=>ScreenshotIcon=!ScreenshotIcon);
            if (Language.Multiple) Option(left,560,F("Language   /   {0}",Language.Name),()=>
            {
                Language.Next();
                world.RefreshLanguage(game);
            });

            Option(right,172,Toggle("Sound",!Preferences.Muted),()=>Preferences.Muted=!Preferences.Muted);
            Level(right,269,width,"Music",Music,0,100,10,v=>Music=v);
            Level(right,366,width,"Effects",Effects,0,100,10,v=>Effects=v);
            Level(right,463,width,"Ambience",Ambience,0,100,10,v=>Ambience=v);
            Option(right,560,"Restore defaults",()=>Preferences.Load(true));
            ui.Text(left,644,W-68,46,"Changes apply immediately and stay on this device.",21,Portal.Muted,true,true);
        }

        /// <summary>Keep both controls in focus order at the limits so repeated input never changes another setting.</summary>
        void Level(float x,float y,float width,Phrase label,int value,int min,int max,int step,Action<int> set)
        {
            ui.Panel(x,y,width-170,74,Ink);
            ui.Text(x+14,y+3,width-278,62,label,23,White,true);
            ui.Text(x+width-263,y+3,84,62,F("{0}%",value),23,ui.Accent,true,true);
            ui.Box(x+14,y+62,width-198,4,Card);
            ui.Box(x+14,y+62,(width-198)*value/max,4,ui.Accent);
            void Step(float at,int delta,string symbol)
            {
                int next=Math.Clamp(value+delta,min,max);
                ui.Button(at,y,76,74,F("{0} {1}",label,symbol),()=>
                {
                    if (next!=value) ChangeSetting(()=>set(next));
                },caption:"");
                ui.Text(at+5,y+4,66,66,symbol,32,next==value?"#729385":White,true,true);
            }
            Step(x+width-160,-step,"-");
            Step(x+width-76,step,"+");
        }
    }
}
