using System.Collections.Generic;
using UnityEngine;

namespace Cyber
{
    /// <summary>Local street and tunnel ambience. Sources follow their area or actor's lifetime.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class Soundscape
    {
        static readonly List<(AudioSource source,float gain,bool effect)> sources=new();

        static float Level(bool effect) => (effect?Preferences.Effects:Preferences.Ambience)*.01f;

        /// <summary>Preserve authored gains through volume changes and discard sources destroyed with their area.</summary>
        static void Register(AudioSource source,float gain,bool effect)
        {
            sources.RemoveAll(entry=>!entry.source);
            sources.Add((source,gain,effect));
            source.volume=gain*Level(effect);
        }

        internal static AudioSource Output(Transform owner)
        {
            var output=owner.gameObject.AddComponent<AudioSource>();
            output.playOnAwake=false;
            Register(output,1,true);
            return output;
        }

        internal static void Apply()
        {
            foreach (var (source,gain,effect) in sources)
                if (source) source.volume=gain*Level(effect);
#if CYBER_SMOKE
            if (System.Environment.GetEnvironmentVariable("CYBER_CAPTURE") != null)
            {
                AudioListener.volume = 0;
                return;
            }
#endif
            AudioListener.volume = Preferences.Muted ? 0 : .65f;
        }

        internal static AudioSource Source(Transform owner, string clip, float gain, float range = 0, bool loop = true, bool effect = false)
        {
            var source = owner.gameObject.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>("Sound/" + clip);
            source.playOnAwake = source.loop = loop;
            // Score owns the envelope of each initially silent music layer.
            if (gain>0) Register(source,gain,effect);
            else source.volume=0;
            if (range > 0)
            {
                source.spatialBlend = 1;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.maxDistance = range;
                source.dopplerLevel = 0;
            }
            if (loop) source.Play();
            return source;
        }
    }
}
