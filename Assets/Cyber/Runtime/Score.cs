using System.Collections.Generic;
using UnityEngine;

namespace Cyber
{
    /// <summary>Phase-locked eight-bar loops crossfade with location and combat. No game state depends on playback.</summary>
    internal sealed class Score
    {
        readonly Dictionary<string,AudioSource> beds=new();
        readonly Dictionary<string,float> fades=new();
        readonly Dictionary<string,AudioClip> cues=new();
        readonly AudioSource output;
        string district;
        bool combat, alarm;

        internal Score(Transform owner)
        {
            output=Soundscape.Output(owner);
            foreach (string id in new[]{"Select","Baton","Sidearm","Longarm","Discharge","Pulse","Enrollment","Dividend"})
                cues.Add(id,Resources.Load<AudioClip>("Sound/"+id));
            foreach (string id in new[]{"Arrears","Runoff","Receivers","Archive","Collection","Default"})
            {
                var layer=Soundscape.Source(owner,id,0,loop:false);
                layer.loop=true;
                beds.Add(id,layer);
                fades.Add(id,0);
            }
            double downbeat=AudioSettings.dspTime+.25;
            foreach (var layer in beds.Values) layer.PlayScheduled(downbeat);
        }

        internal void Click() => output.PlayOneShot(cues["Select"],.08f);

        internal void Mix(Game game,bool menu)
        {
            district=game.S.area switch
            {
                "city"=>"Arrears", "mile"=>"Receivers", "vault"=>"Archive", _=>"Runoff"
            };
            combat=!menu && game.Fighting && !game.Over;
            alarm=combat && game.Boss!=null;
        }

        internal void Tick()
        {
            foreach (var (id,layer) in beds)
            {
                float target=id==district?(combat?.13f:.21f):
                    id=="Collection" && combat?.34f:id=="Default" && alarm?.18f:0;
                fades[id]=Mathf.MoveTowards(fades[id],target,Time.unscaledDeltaTime*.26f);
                layer.volume=fades[id]*Preferences.Music*.01f;
            }
        }

        internal void Respond(Game game,string command)
        {
            if (command=="collect") output.PlayOneShot(cues["Dividend"],.22f);
            if (command.StartsWith("subscribe ") || command=="choose 0" && game.Here?.id=="bill")
                output.PlayOneShot(cues["Enrollment"],.22f);
            if (game.SupportPulse!=null) output.PlayOneShot(cues["Pulse"],.24f);
            foreach (var hit in game.Impacts)
            {
                if (hit.victim!=null) continue;
                string id=hit.source switch
                {
                    "gun"=>"Sidearm", "rifle"=>"Longarm", "bar" or "strike"=>"Baton", _=>"Discharge"
                };
                output.PlayOneShot(cues[id],id=="Discharge"?.26f:.55f);
                break;
            }
        }
    }
}
