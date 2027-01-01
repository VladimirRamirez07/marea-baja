using System;
using System.IO;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>The saved game on disk. The previous copy stays as a backup, in case the computer turns off while writing.</summary>
    public static class SaveFile
    {
        const string FileName = "partida.json";

        static string folder;

        /// <summary>Tests use a folder of their own, so they never touch a real game.</summary>
        public static string Folder
        {
            get => folder ?? Application.persistentDataPath;
            set => folder = value;
        }

        static string MainPath => Path.Combine(Folder, FileName);
        static string BackupPath => MainPath + ".bak";
        static string NewPath => MainPath + ".new";

        public static bool Write(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(NewPath, JsonUtility.ToJson(data));
                if (File.Exists(MainPath)) File.Replace(NewPath, MainPath, BackupPath);
                else File.Move(NewPath, MainPath);
                return true;
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("The game could not be saved: " + problem.Message);
                return false;
            }
        }

        /// <summary>The saved game, or null if there is none that works.</summary>
        public static SaveData Read() => Read(MainPath) ?? Read(BackupPath);

        static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null && data.version == SaveData.CurrentVersion ? data : null;
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException || problem is ArgumentException)
            {
                Debug.LogWarning("A saved game could not be read: " + problem.Message);
                return null;
            }
        }
    }
}
