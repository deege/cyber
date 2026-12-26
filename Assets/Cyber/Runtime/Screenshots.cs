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
        bool takingShot, choosingShot, cleanShot;

        internal static bool CanScreenshot => Application.platform!=RuntimePlatform.IPhonePlayer;
        bool ShowCamera => CanScreenshot && Preferences.ScreenshotIcon;

        void CameraButton()
        {
            if (!ShowCamera) return;
            float x=W-(Compact?184:Dock+96);
            ui.Button(x,14,78,72,"Screenshot",ChooseScreenshot,caption:"");
            ui.Plate("Camera",x+16,27,46,46,Mint);
        }

        void ChooseScreenshot()
        {
            choosingShot=true;
            shotNotice="";
            Draw(true);
        }

        void CancelScreenshot()
        {
            choosingShot=false;
            Draw(true);
        }

        /// <summary>Leave the underlying HUD, combat tray and Pause screen intact until the player chooses.</summary>
        void ScreenshotOptions()
        {
            ui.Box(-W,-720,W*3,2160,"#020B0966");
            ui.Window(M-270,154,540,412,true);
            ui.Plate("Camera",M-218,196,48,48,Mint);
            ui.Text(M-150,182,371,72,"Screenshot",34,White,true);
            ui.Button(M-220,268,440,76,"Capture with HUD",Screenshot,true);
            ui.Button(M-220,354,440,76,"Capture without HUD",()=>TakeShot(true));
            ui.Button(M-220,452,440,66,"Cancel",CancelScreenshot);
        }

        /// <summary>Keyboard and gamepad shortcuts capture the current view, resuming first from Pause.</summary>
        internal void Screenshot() => TakeShot(false);

        void TakeShot(bool clean)
        {
            if (!CanScreenshot || takingShot) return;
            choosingShot=false;
            takingShot=true;
            cleanShot=clean;
            shotNotice="";
            if (screen=="Pause") Back();
            else Draw();
            StartCoroutine(CaptureFrame());
        }

        /// <summary>Restore the HUD and combat markers even if the PNG cannot be written.</summary>
        IEnumerator CaptureFrame()
        {
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try
            {
#if CYBER_SMOKE
                capturedCleanFrame=!ui.HasGraphics && !world.Effects.OverlayVisible;
#endif
                frame=ScreenCapture.CaptureScreenshotAsTexture();
                var png=frame.EncodeToPNG();
                string directory=ScreenshotDirectory();
                Directory.CreateDirectory(directory);
                string filename=$"Terms of Survival {DateTime.Now:yyyy-MM-dd HH-mm-ss.fff}.png";
                using (var file=new FileStream(Path.Combine(directory,filename),FileMode.CreateNew,FileAccess.Write))
                    file.Write(png,0,png.Length);
                shotNotice="Saved to Pictures/Terms of Survival";
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                shotNotice="Could not save screenshot.";
            }
            finally
            {
                if (frame) Destroy(frame);
                takingShot=cleanShot=false;
                shotExpires=Time.unscaledTime+2.5f;
                Draw();
            }
        }

        static string ScreenshotDirectory()
        {
#if CYBER_SMOKE
            string capture=CaptureDirectory();
            if (capture!=null) return Path.Combine(capture,"Pictures","Terms of Survival");
#endif
            string pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(pictures))
                pictures=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Pictures");
            return Path.Combine(pictures,"Terms of Survival");
        }

        void ScreenshotNotice()
        {
            if (shotNotice.Empty) return;
            ui.Panel(M-310,12,620,64,Ink,ui.Accent);
            ui.Text(M-300,14,600,60,shotNotice,23,White,true,true);
        }

        void ExpireScreenshot()
        {
            if (shotNotice.Empty || Time.unscaledTime<shotExpires) return;
            shotNotice="";
            Draw();
        }
    }
}
