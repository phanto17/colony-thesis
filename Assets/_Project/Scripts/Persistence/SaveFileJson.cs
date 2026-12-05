using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>
    /// Writes a save file as JSON text and reads it back, rejecting text that is not a save
    /// file of <see cref="SaveFile.CURRENT_FORMAT_VERSION"/>.
    /// </summary>
    internal static class SaveFileJson
    {
        // Indented, so a team member can open the file and read what was saved.
        private const bool PRETTY_PRINT = true;

        public static string ToJson(SaveFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            return JsonUtility.ToJson(file, PRETTY_PRINT);
        }

        /// <exception cref="SaveFileException">The text is empty, is not JSON, or has another format version.</exception>
        public static SaveFile FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new SaveFileException("The save file is empty.");
            }

            SaveFile file;
            try
            {
                file = JsonUtility.FromJson<SaveFile>(json);
            }
            catch (ArgumentException exception)
            {
                throw new SaveFileException($"The save file is not valid JSON: {exception.Message}", exception);
            }

            if (file == null)
            {
                throw new SaveFileException("The save file holds no saved game.");
            }

            if (file.FormatVersion != SaveFile.CURRENT_FORMAT_VERSION)
            {
                throw new SaveFileException(
                    $"The save file has format version {file.FormatVersion}; this game reads version " +
                    $"{SaveFile.CURRENT_FORMAT_VERSION}.");
            }

            return file;
        }
    }
}
