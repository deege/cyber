using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Cyber
{
    /// <summary>Local Mac players only. Keep replay code out of the distributable demo.</summary>
    internal static class LocalBuild
    {
        static void Smoke() => Build(true);

        /// <summary>Give the local demo its own bundle ID without moving existing player preferences.</summary>
        static void Demo()
        {
            var target = NamedBuildTarget.Standalone;
            string original = PlayerSettings.GetApplicationIdentifier(target);
            try
            {
                PlayerSettings.SetApplicationIdentifier(target,"games.deege.cyber.demo");
                Build(false);
            }
            finally { PlayerSettings.SetApplicationIdentifier(target,original); }
        }

        static void Build(bool smoke)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                target = BuildTarget.StandaloneOSX,
                locationPathName = (smoke ? "Builds/Mac/cyber_v" : "Builds/Mac/cyber_demo_v") + PlayerSettings.bundleVersion + ".app",
                extraScriptingDefines = smoke ? new[] { "CYBER_SMOKE" } : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        }
    }
}
