using System;
using System.IO;
using Ducks.Data;
using UnityEngine;

namespace Ducks.Save
{
    /// <summary>Writes to a temporary file and swaps it in, so a crash never leaves half a save.</summary>
    public class SaveSystem
    {
        private const string FileName = "save.json";

        private readonly string _path;
        private readonly string _backup;
        private readonly string _next;

        public SaveSystem(string folder)
        {
            _path = Path.Combine(folder, FileName);
            _backup = _path + ".old";
            _next = _path + ".new";
        }

        public SaveData Load(GameConfig config)
        {
            SaveData data = Read(_path) ?? Read(_backup) ?? SaveData.Fresh(config);
            data.Repair(config);
            return data;
        }

        public void Write(SaveData data)
        {
            try
            {
                File.WriteAllText(_next, JsonUtility.ToJson(data));
                if (File.Exists(_path)) File.Replace(_next, _path, _backup);
                else File.Move(_next, _path);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("The game could not be saved: " + problem.Message);
            }
        }

        private static SaveData Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception problem) when (problem is IOException || problem is ArgumentException || problem is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
