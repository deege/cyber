using UnityEngine;

namespace Cyber
{
    /// <summary>Local street and tunnel ambience. Sources follow their area or actor's lifetime.</summary>
    internal static class Soundscape
    {
        internal static bool Muted => PlayerPrefs.GetInt("mute",0) != 0;

        internal static void Apply()
        {
#if CYBER_SMOKE
            if (System.Environment.GetEnvironmentVariable("CYBER_CAPTURE") != null)
            {
                AudioListener.volume = 0;
                return;
            }
#endif
            AudioListener.volume = Muted ? 0 : .65f;
        }

        internal static AudioSource Source(Transform owner, string clip, float gain, float range = 0, bool loop = true)
        {
            var source = owner.gameObject.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>("Sound/" + clip);
            source.playOnAwake = source.loop = loop;
            source.volume = gain;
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
