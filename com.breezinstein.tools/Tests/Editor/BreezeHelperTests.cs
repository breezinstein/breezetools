using System;
using NUnit.Framework;

namespace Breezinstein.Tools.Tests
{
    [TestFixture]
    public class BreezeHelperTests
    {
        private class Sample
        {
            public string Name;
            public int Value;
            public Sample[] Children;
        }

        private BreezeHelper.IFileStore previousStore;

        [SetUp]
        public void SetUp()
        {
            previousStore = BreezeHelper.FileStore;
            BreezeHelper.FileStore = new BreezeHelper.MemoryFileStore();
        }

        [TearDown]
        public void TearDown()
        {
            BreezeHelper.FileStore = previousStore;
        }

        [Test]
        public void Serialize_ProducesJsonStringContainingValues()
        {
            var sample = new Sample { Name = "Alice", Value = 42 };

            string json = BreezeHelper.Serialize(sample);

            Assert.IsNotNull(json);
            StringAssert.Contains("Alice", json);
            StringAssert.Contains("42", json);
        }

        [Test]
        public void Deserialize_RoundTripsObject()
        {
            var sample = new Sample
            {
                Name = "Root",
                Value = 7,
                Children = new[]
                {
                    new Sample { Name = "Child1", Value = 1 },
                    new Sample { Name = "Child2", Value = 2 },
                },
            };

            string json = BreezeHelper.Serialize(sample);
            var loaded = json.Deserialize<Sample>();

            Assert.AreEqual(sample.Name, loaded.Name);
            Assert.AreEqual(sample.Value, loaded.Value);
            Assert.AreEqual(2, loaded.Children.Length);
            Assert.AreEqual("Child1", loaded.Children[0].Name);
            Assert.AreEqual(2, loaded.Children[1].Value);
        }

        [Test]
        public void SaveFile_ThenLoadFile_RoundTripsContent()
        {
            string key = "breeze_helper_test_" + Guid.NewGuid().ToString("N");
            const string payload = "{\"hello\":\"world\"}";
            BreezeHelper.SaveFile(key, payload);

            Assert.IsTrue(BreezeHelper.FileExists(key));
            Assert.AreEqual(payload, BreezeHelper.LoadFile(key));
        }

        [Test]
        public void DeleteFile_RemovesSavedFile_AndReturnsWhetherItExisted()
        {
            string key = "breeze_helper_delete_" + Guid.NewGuid().ToString("N");
            BreezeHelper.SaveFile(key, "{}");

            Assert.IsTrue(BreezeHelper.DeleteFile(key));
            Assert.IsFalse(BreezeHelper.FileExists(key));
            Assert.IsFalse(BreezeHelper.DeleteFile(key), "deleting a missing file returns false");
        }

        [Test]
        public void FileExists_ReturnsFalseForMissingFile()
        {
            string key = "breeze_helper_missing_" + Guid.NewGuid().ToString("N");
            Assert.IsFalse(BreezeHelper.FileExists(key));
        }

        [Test]
        public void LoadFile_MissingFile_ReturnsNull()
        {
            string key = "breeze_helper_load_missing_" + Guid.NewGuid().ToString("N");
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Log, new System.Text.RegularExpressions.Regex(".*does not exist.*"));
            string raw = BreezeHelper.LoadFile(key);
            Assert.IsNull(raw);
        }

        [Test]
        public void MemoryFileStore_BehavesLikeAPersistentFileStore()
        {
            var store = new BreezeHelper.MemoryFileStore();

            Assert.IsFalse(store.Exists("k"));
            Assert.IsNull(store.Load("k"));
            Assert.IsFalse(store.Delete("k"));

            store.Save("k", "value");
            Assert.IsTrue(store.Exists("k"));
            Assert.AreEqual("value", store.Load("k"));
            Assert.IsTrue(store.Delete("k"));
            Assert.IsFalse(store.Exists("k"));
        }

        [Test]
        public void PersistentFileStore_ResolvesKeysUnderItsRoot()
        {
            string root = System.IO.Path.Combine("some", "root");
            var store = new BreezeHelper.PersistentFileStore(root);

            Assert.AreEqual(System.IO.Path.Combine(root, "example.json"), store.GetFilePath("example"));
        }

        [Test]
        public void FileStoreSetter_NullRestoresPersistentStore()
        {
            BreezeHelper.IFileStore previous = BreezeHelper.FileStore;
            try
            {
                var replacement = new BreezeHelper.MemoryFileStore();
                BreezeHelper.FileStore = replacement;
                Assert.AreSame(replacement, BreezeHelper.FileStore);

                BreezeHelper.FileStore = null;
                Assert.AreSame(BreezeHelper.DefaultFileStore, BreezeHelper.FileStore);
                Assert.IsInstanceOf<BreezeHelper.PersistentFileStore>(BreezeHelper.FileStore);
            }
            finally
            {
                BreezeHelper.FileStore = previous;
            }
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 3)]
        [TestCase(5, 5)]
        [TestCase(6, 8)]
        [TestCase(7, 13)]
        [TestCase(10, 55)]
        public void Fib_MatchesKnownSequence(int n, int expected)
        {
            Assert.AreEqual(expected, BreezeHelper.Fib(n));
        }

        [Test]
        public void RemoveSpecialCharacters_KeepsLettersDigitsDotUnderscore()
        {
            string input = "Hello, World! 123_abc.txt @#$%";
            string cleaned = BreezeHelper.RemoveSpecialCharacters(input);
            Assert.AreEqual("HelloWorld123_abc.txt", cleaned);
        }

        [Test]
        public void RemoveSpecialCharacters_EmptyInput_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, BreezeHelper.RemoveSpecialCharacters(string.Empty));
        }

        [Test]
        public void RemoveSpecialCharacters_StripsUnicode()
        {
            string input = "café";
            string cleaned = BreezeHelper.RemoveSpecialCharacters(input);
            Assert.AreEqual("caf", cleaned);
        }
    }
}
