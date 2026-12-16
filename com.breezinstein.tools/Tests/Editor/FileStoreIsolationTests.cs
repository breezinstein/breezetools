using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Breezinstein.Tools.Tests
{
    /// <summary>
    /// Coverage for the file-store seam behind <see cref="BreezeHelper"/>: the test run is isolated
    /// from the shared <c>Application.persistentDataPath</c> JSON files, and game and test code reach
    /// saved files only through that seam.
    /// </summary>
    [TestFixture]
    public class FileStoreIsolationTests
    {
        private const string AdapterPathSuffix = "Tools/Utilities/Runtime/BreezeHelper.cs";
        private const string GuardPathSuffix = "Tests/Editor/FileStoreIsolationTests.cs";

        private static readonly Regex DirectFileAccess = new Regex(
            @"Application\s*\.\s*persistentDataPath|\bPersistentFileScope\b|\bnew\s+FileStream\b" +
            @"|\bFile\s*\.\s*(Exists|Delete|Move|Copy|ReadAllText|WriteAllText|ReadAllBytes|WriteAllBytes|Open)\b" +
            @"|\bDirectory\s*\.\s*(CreateDirectory|Delete|Exists|GetFiles|Move)\b");

        private static readonly Regex DirectPersistentPath = new Regex(
            @"Application\s*\.\s*persistentDataPath|\bnew\s+FileStream\b" +
            @"|\bFile\s*\.\s*(Exists|Delete|Move|Copy|ReadAllText|WriteAllText|ReadAllBytes|WriteAllBytes|Open)\b");

        [Test]
        public void TestRun_UsesAProcessLocalFileStore()
        {
            Assert.IsInstanceOf<BreezeHelper.MemoryFileStore>(BreezeHelper.FileStore,
                "EditModeFileStoreIsolation must install a MemoryFileStore for the whole run");
        }

        [Test]
        public void TestCode_DoesNotTouchTheRealSavedFiles()
        {
            string root = PackageRoot();
            var findings = Scan(Path.Combine(root, "Tests"), DirectFileAccess,
                path => path.EndsWith(GuardPathSuffix, StringComparison.Ordinal));

            Assert.IsEmpty(findings,
                "Let the test assemblies install a MemoryFileStore and reach saved files through " +
                "BreezeHelper, so tests never read or write AudioSettings.json or other real saves:\n" +
                string.Join("\n", findings.Take(20)));
        }

        [Test]
        public void PackageCode_ReachesSavedFilesOnlyThroughBreezeHelper()
        {
            string root = PackageRoot();
            var findings = new List<string>();
            foreach (string folder in new[] { "Tools", "Experimental" })
            {
                findings.AddRange(Scan(Path.Combine(root, folder), DirectPersistentPath,
                    path => path.EndsWith(AdapterPathSuffix, StringComparison.Ordinal)));
            }

            Assert.IsEmpty(findings,
                "Read and write saved files through BreezeHelper.FileStore, so tests can swap in a " +
                "MemoryFileStore:\n" + string.Join("\n", findings.Take(20)));
        }

        private static string PackageRoot()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(BreezeHelper).Assembly);
            Assert.IsNotNull(package, "Could not resolve the com.breezinstein.tools package path");
            Assert.IsFalse(string.IsNullOrEmpty(package.resolvedPath),
                "com.breezinstein.tools has no resolved path");
            return package.resolvedPath.Replace('\\', '/');
        }

        private static List<string> Scan(string root, Regex pattern, Func<string, bool> skip)
        {
            Assert.IsTrue(Directory.Exists(root), "Missing package test or source folder: " + root);

            var findings = new List<string>();
            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (skip(path)) continue;

                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].TrimStart();
                    if (trimmed.StartsWith("//") || trimmed.StartsWith("*")) continue;
                    if (pattern.IsMatch(lines[i]))
                        findings.Add($"{path}:{i + 1}: {trimmed}");
                }
            }
            return findings;
        }
    }
}
