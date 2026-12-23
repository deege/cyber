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
        /// <summary>Exercise the user-facing shortcut or Pause button, separate from the automation gallery.</summary>
        IEnumerator CheckScreenshot()
        {
            var before=JsonUtility.ToJson(S);
            string directory=ScreenshotDirectory();
            int count=Directory.Exists(directory)?Directory.GetFiles(directory,"*.png").Length:0;
            if (keys!=null) yield return Shortcut(Key.P,GamepadButton.North);
            else
            {
                yield return Press("Pause");
                if (touch!=null) yield return Press("Screenshot");
                else yield return Shortcut(Key.P,GamepadButton.North);
            }
            yield return null;
            var files=new DirectoryInfo(directory).GetFiles("*.png");
            if (files.Length!=count+1 || screen!="HUD" || shotNotice.Empty || before!=JsonUtility.ToJson(S))
                throw new Exception("Screenshot shortcut or turn preservation failed");
            var image=new Texture2D(2,2);
            if (!image.LoadImage(File.ReadAllBytes(files.OrderByDescending(f=>f.LastWriteTimeUtc).First().FullName))
                || image.width!=Screen.width || image.height!=Screen.height)
                throw new Exception("Invalid screenshot");
            Destroy(image);
            yield return Capture("screenshot-saved");
            Debug.Log("Verified player screenshot and unchanged turn");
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
