#if CYBER_SMOKE
using System;
using System.Collections;
using UnityEngine;

namespace Cyber
{
    internal sealed partial class Shell
    {
        string capturedReport;

        IEnumerator CheckCredits()
        {
            yield return Press("Credits");
            yield return Capture("credits");
            yield return Press("Back");
            if (screen!="Menu") throw new Exception("Lost main menu");
            Debug.Log("Verified studio credits and menu return");
        }

        /// <summary>Exercise the exact preview and encoded mail request, with no mail client or clipboard side effects.</summary>
        IEnumerator CheckReport()
        {
            var parent=screen;
            var state=JsonUtility.ToJson(S);
            yield return Press("Feedback");
            if (includeDetails || topic!=0 || Language.Show(Report()).Contains(PlatformName))
                throw new Exception("Details not opt-in");
            yield return Press(parent=="Menu"?"Suggestion":"Balance");
            yield return Press("Details");
            yield return Capture("feedback-"+parent);
            string preview=Language.Show(Report());
            if (!preview.Contains(Application.version) || !preview.Contains(PlatformName) ||
                preview.Contains("Party ")!=(parent!="Menu") || preview.Contains(game.Lead.name))
                throw new Exception("Unexpected report details");
            yield return Press("Copy report");
            if (capturedReport!=preview) throw new Exception("Copy mismatch");
            yield return Press("Open email draft");
            if (!capturedReport.StartsWith("mailto:"+SupportAddress+"?subject=") ||
                !capturedReport.EndsWith("&body="+Uri.EscapeDataString(preview)))
                throw new Exception("Draft mismatch");
            yield return Press("Back");
            if (screen!=parent || JsonUtility.ToJson(S)!=state) throw new Exception("Feedback affected run");
            Debug.Log("Verified offline feedback from "+parent);
        }
    }
}
#endif
