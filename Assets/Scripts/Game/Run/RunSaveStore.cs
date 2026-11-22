using System;
using System.IO;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The run's save file: <c>run.json</c> in one folder, written with <see cref="JsonUtility"/>. The folder is a
    /// constructor argument so tests can point it at a scratch folder and never touch the real one.
    /// </summary>
    public sealed class RunSaveStore
    {
        private const string FILE_STEM = "run";
        private const string FILE_EXTENSION = ".json";
        private const string TEMP_SUFFIX = ".tmp";

        private readonly string folder;

        public RunSaveStore(string folder)
        {
            if (string.IsNullOrEmpty(folder))
            {
                throw new ArgumentException("A save store needs a folder.", nameof(folder));
            }

            this.folder = folder;
        }

        public string FilePath => Path.Combine(folder, FILE_STEM + FILE_EXTENSION);
        public bool Exists => File.Exists(FilePath);

        /// <summary>The real save folder: <c>saves</c> under the persistent data path.</summary>
        public static RunSaveStore ForPlayer()
        {
            return new RunSaveStore(Path.Combine(Application.persistentDataPath, "saves"));
        }

        /// <summary>Writes the save to a temporary file first, then swaps it in, so a crash mid-write never leaves half a save.</summary>
        public void Write(RunSaveData data)
        {
            Directory.CreateDirectory(folder);
            string temp = FilePath + TEMP_SUFFIX;
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }

            File.Move(temp, FilePath);
        }

        /// <summary>Reads the save. False (with the reason) when there is no file or it is not a readable save.</summary>
        public bool TryRead(out RunSaveData data, out string problem)
        {
            data = null;
            problem = null;
            if (!Exists)
            {
                problem = "There is no save file.";
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<RunSaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception exception) when (exception is ArgumentException || exception is IOException)
            {
                problem = exception.Message;
                return false;
            }

            if (data == null)
            {
                problem = "The save file is empty.";
                return false;
            }

            return true;
        }

        public void Delete()
        {
            if (Exists)
            {
                File.Delete(FilePath);
            }
        }
    }
}
