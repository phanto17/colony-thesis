using System;
using System.IO;
using Colony.Persistence;
using NUnit.Framework;

namespace Colony.Tests.Persistence
{
    /// <summary>
    /// The save file on disk, in a fresh temporary folder for each test: what is written is
    /// read back, a new save replaces the old one, no temporary file is left behind, and a
    /// missing file is reported.
    /// </summary>
    public sealed class SaveFileStoreTests
    {
        private const string FOLDER_NAME_PREFIX = "colony-save-tests-";
        private const string FILE_NAME = "colony-save.json";
        private const string FIRST_TEXT = "{\"first\": 1}";
        private const string SECOND_TEXT = "{\"second\": 2}";

        private string _folderPath;

        [SetUp]
        public void CreateFolderPath()
        {
            _folderPath = Path.Combine(Path.GetTempPath(), FOLDER_NAME_PREFIX + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(_folderPath))
            {
                Directory.Delete(_folderPath, recursive: true);
            }
        }

        [Test]
        public void Read_AfterWrite_ReturnsWrittenText()
        {
            SaveFileStore store = CreateStore();

            store.Write(FIRST_TEXT);

            Assert.That(store.Read(), Is.EqualTo(FIRST_TEXT));
        }

        [Test]
        public void Write_FileAlreadyThere_ReplacesIt()
        {
            SaveFileStore store = CreateStore();
            store.Write(FIRST_TEXT);

            store.Write(SECOND_TEXT);

            Assert.That(store.Read(), Is.EqualTo(SECOND_TEXT));
        }

        [Test]
        public void Write_FolderMissing_CreatesFolder()
        {
            SaveFileStore store = CreateStore();

            store.Write(FIRST_TEXT);

            Assert.That(File.Exists(store.FilePath), Is.True);
        }

        [Test]
        public void Write_TwoSaves_LeavesOnlyTheSaveFile()
        {
            SaveFileStore store = CreateStore();

            store.Write(FIRST_TEXT);
            store.Write(SECOND_TEXT);

            Assert.That(Directory.GetFiles(_folderPath), Is.EqualTo(new[] { store.FilePath }));
        }

        [Test]
        public void Read_NoFile_ThrowsSaveFileExceptionNamingPath()
        {
            SaveFileStore store = CreateStore();

            SaveFileException exception = Assert.Throws<SaveFileException>(() => store.Read());
            Assert.That(exception.Message, Does.Contain(store.FilePath));
        }

        [Test]
        public void Write_NullText_ThrowsArgumentNullException()
        {
            SaveFileStore store = CreateStore();

            Assert.Throws<ArgumentNullException>(() => store.Write(null));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void Constructor_NoPath_ThrowsArgumentException(string filePath)
        {
            Assert.Throws<ArgumentException>(() => new SaveFileStore(filePath));
        }

        private SaveFileStore CreateStore()
        {
            return new SaveFileStore(Path.Combine(_folderPath, FILE_NAME));
        }
    }
}
