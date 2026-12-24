using UnityEngine;

namespace Cyber
{
    /// <summary>Device preferences shared by the menus and presentation, independent of campaign saves.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class Preferences
    {
        internal static string Accent;
        internal static bool Contrast, ReducedMotion, Muted, ScreenshotIcon;
        internal static int TextSize, Music, Ambience, Effects;
        internal static int FrameRate;
        internal static int DefaultRate => Application.isMobilePlatform ? 30 : 60;

        static string Key(string name)
        {
#if CYBER_SMOKE
            if (System.Environment.GetEnvironmentVariable("CYBER_CAPTURE")!=null) return "smoke."+name;
#endif
            return name;
        }

        internal static void Load(bool defaults=false)
        {
            int Read(string key,int fallback=0) => defaults?fallback:PlayerPrefs.GetInt(Key(key),fallback);
            Accent=defaults?Portal.Mint:PlayerPrefs.GetString(Key("accent"),Portal.Mint);
            Contrast=Read("contrast")!=0;
            ReducedMotion=Read("reducedMotion")!=0;
            ScreenshotIcon=Read("screenshotIcon")!=0;
            FrameRate=Read("frameRate") switch { 30=>30, 60=>60, _=>DefaultRate };
            Application.targetFrameRate=FrameRate;
            Muted=Read("mute")!=0;
            TextSize=Mathf.Clamp(Read("textSize",100),100,130);
            Music=Mathf.Clamp(Read("music",100),0,100);
            Ambience=Mathf.Clamp(Read("ambience",100),0,100);
            Effects=Mathf.Clamp(Read("effects",100),0,100);
        }

        internal static void Save()
        {
            PlayerPrefs.SetString(Key("accent"),Accent);
            PlayerPrefs.SetInt(Key("contrast"),Contrast?1:0);
            PlayerPrefs.SetInt(Key("reducedMotion"),ReducedMotion?1:0);
            PlayerPrefs.SetInt(Key("screenshotIcon"),ScreenshotIcon?1:0);
            PlayerPrefs.SetInt(Key("frameRate"),FrameRate);
            Application.targetFrameRate=FrameRate;
            PlayerPrefs.SetInt(Key("mute"),Muted?1:0);
            PlayerPrefs.SetInt(Key("textSize"),TextSize);
            PlayerPrefs.SetInt(Key("music"),Music);
            PlayerPrefs.SetInt(Key("ambience"),Ambience);
            PlayerPrefs.SetInt(Key("effects"),Effects);
            PlayerPrefs.Save();
        }
    }
}
