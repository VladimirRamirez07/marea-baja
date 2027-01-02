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
        const string IconPath = "Assets/_Project/UI/Icon.png";

        [MenuItem("Marea Baja/Hacer el juego para Windows")]
        public static void Windows() => Make("Builds/Windows/Marea Baja.exe");

        /// <summary>The same game with FrameCheck inside, to measure it on a real screen.</summary>
        public static void WindowsCheck() => Make("Builds/Check/Marea Baja.exe", "MAREA_CHECK");

        static void Make(string path, params string[] defines)
        {
            UseIcon();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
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
            var icons = new Texture2D[PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length];
            System.Array.Fill(icons, icon);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
        }
    }
}
