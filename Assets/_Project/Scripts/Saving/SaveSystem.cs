using System;
using System.IO;
using UnityEngine;

namespace LastEmber.Saving
{
    /// <summary>
    /// Reads and writes the save file as JSON in Application.persistentDataPath.
    /// The file is first written next to the real one and then swapped in,
    /// so quitting in the middle of a save never leaves a broken file behind.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "save.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => FilePath + ".tmp";

        public static bool HasSave => File.Exists(FilePath) || File.Exists(TempPath);

        public static bool Write(SaveData data)
        {
            try
            {
                data.Version = SaveData.CurrentVersion;
                data.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }

                File.Move(TempPath, FilePath);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"SaveSystem: could not write the save file.\n{exception}");
                return false;
            }
        }

        public static bool TryLoad(out SaveData data)
        {
            data = null;

            // If the game was closed between deleting the old file and renaming the new one,
            // only the temporary file is left, and it is complete.
            string path = File.Exists(FilePath) ? FilePath : TempPath;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"SaveSystem: the save file is damaged, starting a new game.\n{exception}");
                return false;
            }

            if (data == null || data.Version != SaveData.CurrentVersion)
            {
                Debug.LogWarning("SaveSystem: the save file is from another version of the game, starting a new game.");
                data = null;
                return false;
            }

            return true;
        }

        public static void Delete()
        {
            try
            {
                File.Delete(FilePath);
                File.Delete(TempPath);
            }
            catch (Exception exception)
            {
                Debug.LogError($"SaveSystem: could not delete the save file.\n{exception}");
            }
        }
    }
}
