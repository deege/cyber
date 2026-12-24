using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Cyber
{
    /// <summary>Local players only. Keep replay code out of the distributable demo.</summary>
    internal static class LocalBuild
    {
        /// <summary>Allow headless input injection even when a player opens behind another window.</summary>
        static void Smoke()
        {
            bool background=PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.runInBackground=true;
                Build(true);
            }
            finally { PlayerSettings.runInBackground=background; }
        }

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

#if UNITY_IOS
        /// <summary>Export a replay-only development app with its own save container and signing identity.</summary>
        static void IPhone()
        {
            var target=NamedBuildTarget.iOS;
            string original=PlayerSettings.GetApplicationIdentifier(target);
            try
            {
                PlayerSettings.SetApplicationIdentifier(target,"games.deege.cyber.qa");
                Build(true,BuildTarget.iOS,"Builds/iOS/QA-"+PlayerSettings.bundleVersion);
            }
            finally { PlayerSettings.SetApplicationIdentifier(target,original); }
        }

        /// <summary>Only request permission to add a player-initiated capture, never to read the library.</summary>
        [UnityEditor.Callbacks.PostProcessBuild]
        static void ConfigureScreenshots(BuildTarget target,string path)
        {
            if (target!=BuildTarget.iOS) return;
            string file=System.IO.Path.Combine(path,"Info.plist");
            var plist=new UnityEditor.iOS.Xcode.PlistDocument();
            plist.ReadFromFile(file);
            plist.root.SetString("CFBundleDisplayName","Terms of Survival");
            plist.root.SetString("NSPhotoLibraryAddUsageDescription","Save screenshots you take in Terms of Survival to Photos.");
            plist.WriteToFile(file);
        }
#endif

        static void Build(bool smoke, BuildTarget target=BuildTarget.StandaloneOSX, string path=null)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                target = target,
                locationPathName = path ?? "Builds/Mac/" + PlayerSettings.productName + (smoke ? " QA v" : " Demo v") + PlayerSettings.bundleVersion + ".app",
                extraScriptingDefines = smoke ? new[] { "CYBER_SMOKE" } : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        }
    }
}
