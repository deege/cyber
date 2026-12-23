using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Cyber
{
    /// <summary>Local smoke player only. No publishing, menu hooks or permanent build flags.</summary>
    internal static class LocalBuild
    {
        static void Smoke()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                target = BuildTarget.StandaloneOSX,
                locationPathName = "Builds/Mac/cyber_v" + PlayerSettings.bundleVersion + ".app",
                extraScriptingDefines = new[] { "CYBER_SMOKE" }
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        }
    }
}
