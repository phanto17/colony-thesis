using System;

namespace Colony.Persistence
{
    /// <summary>
    /// A saved game cannot be used: the file is missing, cannot be read or written, is not a
    /// save file of this version, or describes a colony that cannot exist. The message says
    /// what is wrong, so the game can show it to the player.
    /// </summary>
    public sealed class SaveFileException : Exception
    {
        public SaveFileException(string message)
            : base(message)
        {
        }

        public SaveFileException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
