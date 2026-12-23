using System;
using UnityEngine;

namespace Cyber
{
    /// <summary>Easy Save owns file handling. Snapshot contents stay independent of plugin types.</summary>
    internal static class Saves
    {
#if CYBER_SMOKE
        static string Prefix => Environment.GetEnvironmentVariable("CYBER_CAPTURE") != null ? "test-" : "cyber-";
#else
        const string Prefix = "cyber-";
#endif
        static string Path(string slot) => Prefix + slot + ".es3";
        internal static bool Exists(string slot) => ES3.FileExists(Path(slot));
        internal static void Write(Game game, string slot)
        {
            if (game.Fighting || game.Over) throw new InvalidOperationException("Cannot save now.");
            ES3.Save("snapshot", JsonUtility.ToJson(game.S), Path(slot));
        }

        internal static Game Read(Catalog data, string slot)
        {
            string payload = ES3.Load<string>("snapshot", Path(slot));
            return new Game(data, JsonUtility.FromJson<State>(payload));
        }
    }
}
