using System;
using System.Linq;
using UnityEngine;

namespace Cyber
{
    /// <summary>Easy Save owns file handling. Snapshot contents stay independent of plugin types.</summary>
    internal static class Saves
    {
#if CYBER_SMOKE
        // A fresh profile should include the first autosave without warming up the slot reader on QA snapshots.
        static readonly string Prefix=Environment.GetEnvironmentVariable("CYBER_CAPTURE")==null ? "cyber-" :
            Environment.GetEnvironmentVariable("CYBER_PROFILE")!=null ? "test-profile-" : "test-0813-";
#else
        const string Prefix = "cyber-";
#endif
        /// <summary>Slot one keeps the original manual filename and schema. Previews come from the snapshot itself.</summary>
        internal sealed class Slot
        {
            internal readonly string id;
            internal readonly int number;
            internal readonly bool occupied;
            internal readonly DateTime written;
            internal readonly State state;

            internal Slot(Catalog data,int index)
            {
                number=index;
                id=index==0?"auto":index==1?"manual":"manual"+index;
                try
                {
                    occupied=Exists(id);
                    if (!occupied) return;
                    written=ES3.GetTimestamp(Path(id));
                    state=Read(data,id).S;
                }
                catch (Exception error)
                {
                    occupied=true;
                    Debug.LogWarning($"Cannot preview {id}. {error.Message}");
                }
            }
        }

        internal static Slot[] List(Catalog data) => Enumerable.Range(0,4).Select(i=>new Slot(data,i)).ToArray();

        internal static void Delete(Slot slot)
        {
            if (slot.number==0) throw new InvalidOperationException("Protected autosave.");
            ES3.DeleteFile(Path(slot.id));
        }

        static string Path(string slot) => Prefix + slot + ".es3";
        internal static bool Exists(string slot) => ES3.FileExists(Path(slot));
        internal static void Write(Game game, string slot)
        {
            if (game.Fighting || game.Over && !(slot=="auto" && game.RescueCheckpoint)) throw new InvalidOperationException("Cannot save now.");
            ES3.Save("snapshot", JsonUtility.ToJson(game.S), Path(slot));
        }

        internal static Game Read(Catalog data, string slot)
        {
            string payload = ES3.Load<string>("snapshot", Path(slot));
            var state=JsonUtility.FromJson<State>(payload);
            var game=new Game(data,state);
            if (state.party.Count is <1 or >4 || game.Over && !game.RescueCheckpoint || state.facing is <0 or >3 ||
                state.bag.Any(id=>!data.Items.ContainsKey(id)) || state.enemies.Any(e=>!data.Spawns.ContainsKey(e.id)))
                throw new ArgumentException("Invalid party or map data.");
            foreach (var member in state.party.Concat(state.reserve))
            {
                if (string.IsNullOrEmpty(member.name) || member.programs.Any(id=>!data.Items.ContainsKey(id)))
                    throw new ArgumentException("Invalid crew data.");
                _=game.Sheet(member);
            }
            return game;
        }
    }
}
