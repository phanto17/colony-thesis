using System;
using System.IO;

namespace Colony.Persistence
{
    /// <summary>
    /// One save file on disk. Writing never damages the file already there: the new text goes
    /// to a temporary file next to it first, which then replaces the old file in one step.
    /// </summary>
    public sealed class SaveFileStore
    {
        private const string TEMPORARY_FILE_SUFFIX = ".tmp";

        /// <param name="filePath">Where the file lives; its folder is created on the first write.</param>
        public SaveFileStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A save file needs a path.", nameof(filePath));
            }

            FilePath = Path.GetFullPath(filePath);
        }

        public string FilePath { get; }

        private string TemporaryFilePath => FilePath + TEMPORARY_FILE_SUFFIX;

        /// <exception cref="SaveFileException">The file or its folder could not be written.</exception>
        public void Write(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(TemporaryFilePath, text);
                MoveTemporaryFileIntoPlace();
            }
            catch (Exception exception) when (IsFileSystemFailure(exception))
            {
                throw new SaveFileException($"The game could not be saved to '{FilePath}': {exception.Message}", exception);
            }
        }

        /// <summary>
        /// Reads the saved text. Returns false when no game has been saved yet: loading before
        /// the first save is an ordinary thing for a player to do, not an error.
        /// </summary>
        /// <exception cref="SaveFileException">The file is there but could not be read.</exception>
        public bool TryRead(out string text)
        {
            text = null;
            if (!File.Exists(FilePath))
            {
                return false;
            }

            try
            {
                text = File.ReadAllText(FilePath);
                return true;
            }
            catch (Exception exception) when (IsFileSystemFailure(exception))
            {
                throw new SaveFileException($"The saved game at '{FilePath}' could not be read: {exception.Message}", exception);
            }
        }

        private static bool IsFileSystemFailure(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException;
        }

        private void MoveTemporaryFileIntoPlace()
        {
            if (File.Exists(FilePath))
            {
                File.Replace(TemporaryFilePath, FilePath, destinationBackupFileName: null);
            }
            else
            {
                File.Move(TemporaryFilePath, FilePath);
            }
        }
    }
}
