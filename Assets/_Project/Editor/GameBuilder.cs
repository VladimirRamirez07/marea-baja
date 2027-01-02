using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Makes the finished game, outside Assets, in Builds.</summary>
    public static class GameBuilder
    {
        const string Scene = "Assets/_Project/Scenes/Sandbox.unity";
        const string PackageName = "com.vladimirramirez.mareabaja";
        const string IconPath = "Assets/_Project/UI/Icon.png";

        [MenuItem("Marea Baja/Hacer el juego para Windows")]
        public static void Windows() => Make("Builds/Windows/Marea Baja.exe", BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);

        /// <summary>The same game with FrameCheck inside, to measure it on a real screen.</summary>
        public static void WindowsCheck() => Make("Builds/Check/Marea Baja.exe", BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "MAREA_CHECK");

        [MenuItem("Marea Baja/Hacer el juego para Android")]
        public static void Android() => MakeForPhones("Builds/Android/MareaBaja.apk");

        /// <summary>The same game with the frames per second in a corner.</summary>
        public static void AndroidTest() => MakeForPhones("Builds/Android/MareaBaja-prueba.apk", "MAREA_TEST");

        static void MakeForPhones(string path, params string[] defines)
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;
            Make(path, BuildTarget.Android, BuildTargetGroup.Android, defines);
        }

        static void Make(string path, BuildTarget target, BuildTargetGroup group, params string[] defines)
        {
            UseIcon();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = BuildOptions.CompressWithLz4HC,
                extraScriptingDefines = defines
            });
            var summary = report.summary;
            Debug.Log($"GAME_BUILT {summary.result} {summary.totalSize / 1048576} MB in {summary.totalTime.TotalMinutes:0.0} minutes, {summary.totalErrors} errors");
            if (summary.result != BuildResult.Succeeded) throw new BuildFailedException("The game was not built");
        }

        static void UseIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) throw new BuildFailedException("There is no icon in " + IconPath);
            // Without an icon of its own, every platform takes this one.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var icons = new Texture2D[PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length];
            System.Array.Fill(icons, icon);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
        }
    }
}
