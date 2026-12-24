#if CYBER_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Cyber
{
    internal sealed partial class Shell
    {
        /// <summary>Capture selected beats of the seed-one demo, with hard cuts between real commands.</summary>
        IEnumerator RecordTrailer()
        {
            Time.captureFramerate=30;
            string path=Path.Combine(folder,"frames");
            Directory.CreateDirectory(path);
            var end=new WaitForEndOfFrame();
            int index=0;
            IEnumerator Record(string shot,int count)
            {
                Debug.Log($"Shot {index} {shot}");
                for (int i=0;i<count;i++)
                {
                    yield return end;
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(path,$"{index++:D5}.jpg"),frame.EncodeToJPG(95));
                    Destroy(frame);
                }
            }

            yield return Record("login",96);
            while (coverVisible) yield return null;
            S.guided=false;
            Open("Talk");
            yield return Record("invoice",79);
            var commands=File.ReadAllLines(Path.Combine(folder,"commands.txt"));
            for (int i=0;i<commands.Length;i++)
            {
                var command=commands[i];
                if (command.StartsWith("choose")) Open("Talk");
                if (i==7)
                {
                    Primary();
                    yield return Record("sponsor",72);
                    while (coverVisible) yield return null;
                }
                else Play(command);
                if (i==0) yield return Record("refusal",61);
                if (screen=="Talk") Open("HUD");
                if (i==0) ToggleHud();
                if (i==8 || i==89) ToggleHud();
                int frames=(i+1) switch
                {
                    1=>27, 2 or 3=>38, 5 or 6 or 7=>25,
                    8=>48, 9 or 10=>33, 11=>42, 12=>47,
                    46=>36, 47=>44, 91=>39, 92=>41, 93=>30, 94 or 95=>43,
                    123=>55, 124=>44, 125=>45,
                    _=>0
                };
                if (frames>0) yield return Record(S.area+" / "+command,frames);
                else yield return null;
            }
            if (!S.success || !game.Events.SequenceEqual(File.ReadAllLines(Path.Combine(folder,"expected.txt"))))
                throw new Exception("Trailer route diverged");
            ReturnToTitle();
            yield return Record("title",114);
            Debug.Log("Verified trailer / "+index+" frames");
            Application.Quit();
        }
    }
}
#endif
