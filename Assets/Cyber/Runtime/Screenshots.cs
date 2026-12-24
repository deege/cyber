using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        Phrase shotNotice;
        float shotExpires;
        bool takingShot;

        /// <summary>Pause offers a touch-accessible capture of gameplay. Other screens capture the visible UI.</summary>
        internal void Screenshot()
        {
            if (takingShot) return;
            takingShot=true;
            shotNotice="";
            if (screen=="Pause") Back();
            else Draw();
            StartCoroutine(CaptureFrame());
        }

#if UNITY_IOS && !UNITY_EDITOR && !CYBER_SMOKE
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void CyberSaveScreenshot(byte[] png,int length,string receiver);
#endif

        IEnumerator CaptureFrame()
        {
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try
            {
                frame=ScreenCapture.CaptureScreenshotAsTexture();
                var png=frame.EncodeToPNG();
#if UNITY_IOS && !UNITY_EDITOR && !CYBER_SMOKE
                CyberSaveScreenshot(png,png.Length,gameObject.name);
#else
                string directory=ScreenshotDirectory();
                Directory.CreateDirectory(directory);
                string filename=$"Terms of Survival {DateTime.Now:yyyy-MM-dd HH-mm-ss.fff}.png";
                using (var file=new FileStream(Path.Combine(directory,filename),FileMode.CreateNew,FileAccess.Write))
                    file.Write(png,0,png.Length);
                ScreenshotResult("desktop");
#endif
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                ScreenshotResult("error");
            }
            finally { if (frame) Destroy(frame); }
        }

        static string ScreenshotDirectory()
        {
#if CYBER_SMOKE
            string capture=CaptureDirectory();
            if (capture!=null) return Path.Combine(capture,"Pictures","Cyber");
#endif
            string pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(pictures))
                pictures=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Pictures");
            return Path.Combine(pictures,"Cyber");
        }

        /// <summary>Photos reports completion asynchronously on the main thread. Keep feedback out of the PNG.</summary>
        [UnityEngine.Scripting.Preserve]
        void ScreenshotResult(string result)
        {
            takingShot=false;
            shotNotice=result switch
            {
                "desktop"=>"Saved to Pictures/Cyber",
                "photos"=>"Saved to Photos",
                "denied"=>"Save failed. Check Photos access.",
                _=>"Could not save screenshot."
            };
            shotExpires=Time.unscaledTime+2.5f;
            Draw();
        }

        void ScreenshotNotice()
        {
            if (shotNotice.Empty) return;
            ui.Panel(M-241,12,482,64,Ink,ui.Accent);
            ui.Text(M-228,14,456,60,shotNotice,23,White,true,true);
        }

        void ExpireScreenshot()
        {
            if (shotNotice.Empty || Time.unscaledTime<shotExpires) return;
            shotNotice="";
            Draw();
        }
    }
}
