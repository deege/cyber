#if CYBER_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Cyber
{
    internal sealed partial class Shell
    {
        /// <summary>Verify both HUD layouts and the clean capture path without spending an action.</summary>
        IEnumerator CheckCameraButton()
        {
            string before=JsonUtility.ToJson(S);
            bool compact=Compact;
            int count=ShotCount();
            yield return Press("Screenshot");
            yield return Capture("screenshot-options");
            yield return Press("Cancel");
            if (choosingShot || ShotCount()!=count) throw new Exception("Cancelled screenshot wrote a file");
            yield return Press("Screenshot");
            yield return Press("Capture without HUD");
            yield return null;
            if (Compact!=compact || !ui.Labels.Contains("Screenshot") || choosingShot || cleanShot)
                throw new Exception("Screenshot lost HUD mode");
            VerifyShot(count,before);
            Debug.Log("Verified clean capture / compact="+compact);
        }

        int ShotCount() => Directory.Exists(ScreenshotDirectory()) ? Directory.GetFiles(ScreenshotDirectory(),"*.png").Length : 0;

        /// <summary>Check shortcuts and Pause access while the optional icon is off.</summary>
        IEnumerator CheckScreenshot()
        {
            var before=JsonUtility.ToJson(S);
            int count=ShotCount();
            yield return Press("Pause");
            yield return Press("Screenshot");
            yield return Press("Capture with HUD");
            yield return null;
            VerifyShot(count,before);
            if (touch==null)
            {
                if (pad!=null) yield return Press("Pause");
                yield return Shortcut(Key.P,GamepadButton.North);
                yield return null;
                VerifyShot(count+1,before);
            }
            yield return Capture("screenshot-saved");
            Debug.Log("Verified player screenshot and unchanged turn");
        }

        void VerifyShot(int count,string before)
        {
            string directory=ScreenshotDirectory();
            if (Path.GetFileName(directory)!="Terms of Survival") throw new Exception("Wrong screenshot directory");
            var files=new DirectoryInfo(directory).GetFiles("*.png");
            if (files.Length!=count+1 || screen!="HUD" || shotNotice.Empty || before!=JsonUtility.ToJson(S))
                throw new Exception("Screenshot shortcut or turn preservation failed");
            var image=new Texture2D(2,2);
            if (!image.LoadImage(File.ReadAllBytes(files.OrderByDescending(f=>f.LastWriteTimeUtc).First().FullName))
                || image.width!=Screen.width || image.height!=Screen.height)
                throw new Exception("Invalid screenshot");
            Destroy(image);
        }

        /// <summary>Only runs in a capture player with isolated Easy Save files.</summary>
        IEnumerator CheckSlots()
        {
            foreach (var slot in Saves.List(data))
                if (slot.number>0 && slot.occupied) Saves.Delete(slot);
            Saves.Write(Game.Start(data,73,"Juno","Medic",new[]{0,0,data.Points,0,0,0,0}),"manual3");
            yield return Press("Pause");
            yield return Press("Save game");
            if (!shotNotice.Empty) throw new Exception("Screenshot notice covered save picker");
            yield return Press("Save 1");
            yield return Press("Save 2");
            yield return Capture("save-slots");
            yield return Press("Save 2");
            yield return Capture("overwrite");
            yield return Press("Cancel");
            yield return Press("Back");
            yield return Press("Resume");
            yield return Press("FWD");
            yield return Press("Pause");
            yield return Press("Save game");
            yield return Press("Save 2");
            yield return Press("Overwrite");
            if (Latest.number!=2 || slots[2].state.cell!=S.cell || slots[1].state.cell==S.cell ||
                slots[0].state.cell!=slots[1].state.cell) throw new Exception("Slot isolation failed");
            yield return Press("Back");
            yield return Press("Load game");
            yield return Capture("load-slots");
            yield return Press("Delete",2);
            yield return Press("Cancel");
            if (slots[3].state?.party[0].name!="Juno") throw new Exception("Cancelled deletion changed another run");
            yield return Press("Delete",2);
            yield return Press("Delete save");
            if (slots[3].occupied) throw new Exception("Delete failed");
            yield return Press("Load 1");
            yield return Press("Load");
            if (screen!="HUD" || S.cell!=slots[1].state.cell) throw new Exception("Load manual failed");
            yield return Press("Pause");
            yield return Press("Main menu");
            yield return Press("Continue");
            if (screen!="HUD" || S.cell!=slots[2].state.cell) throw new Exception("Continue failed");
            Debug.Log("Verified slot picker, overwrite, deletion, load and Continue");
        }
    }
}
#endif
