using NUnit.Framework;

/// <summary>
/// Runs every EditMode test against a process-local <see cref="BreezeHelper.MemoryFileStore"/>.
/// In the editor, Application.persistentDataPath is shared by every editor open on this project,
/// so a test that wrote AudioSettings.json could collide with another editor's save or overwrite
/// the developer's real audio settings. Declared outside any namespace so NUnit applies it to the
/// whole assembly.
/// </summary>
[SetUpFixture]
public class EditModeFileStoreIsolation
{
    [OneTimeSetUp]
    public void InstallMemoryStore() => BreezeHelper.FileStore = new BreezeHelper.MemoryFileStore();

    [OneTimeTearDown]
    public void RestorePersistentStore() => BreezeHelper.FileStore = null;
}
