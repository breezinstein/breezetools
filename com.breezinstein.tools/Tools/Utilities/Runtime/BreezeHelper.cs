using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using System.IO;

public static class BreezeHelper
{
    /// <summary>
    /// Key/value store behind the file helpers. Production uses <see cref="PersistentFileStore"/>
    /// (<c>Application.persistentDataPath</c>); tests install a <see cref="MemoryFileStore"/>.
    /// </summary>
    public interface IFileStore
    {
        bool Exists(string fileName);
        string Load(string fileName);
        void Save(string fileName, string contents);
        bool Delete(string fileName);
        string GetFilePath(string fileName);
    }

    /// <summary>Writes JSON files under a root folder; the game uses <c>Application.persistentDataPath</c>.</summary>
    public sealed class PersistentFileStore : IFileStore
    {
        private const string FileExtension = "json";
        private readonly string rootPath;

        public PersistentFileStore() : this(Application.persistentDataPath) { }

        public PersistentFileStore(string rootPath)
        {
            this.rootPath = rootPath;
        }

        public string GetFilePath(string fileName) => Path.Combine(rootPath, $"{fileName}.{FileExtension}");
        public bool Exists(string fileName) => File.Exists(GetFilePath(fileName));
        public string Load(string fileName) => File.ReadAllText(GetFilePath(fileName));
        public void Save(string fileName, string contents) => File.WriteAllText(GetFilePath(fileName), contents);

        public bool Delete(string fileName)
        {
            string path = GetFilePath(fileName);
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }
    }

    /// <summary>Process-local store that never touches disk; tests install one for the whole run.</summary>
    public sealed class MemoryFileStore : IFileStore
    {
        private const string FileExtension = "json";
        private readonly Dictionary<string, string> files = new Dictionary<string, string>();

        public string GetFilePath(string fileName) => $"memory://{fileName}.{FileExtension}";
        public bool Exists(string fileName) => files.ContainsKey(fileName);
        public string Load(string fileName) => files.TryGetValue(fileName, out string contents) ? contents : null;
        public void Save(string fileName, string contents) => files[fileName] = contents;
        public bool Delete(string fileName) => files.Remove(fileName);
    }

    private static IFileStore s_fileStoreOverride;

    /// <summary>The persistent store used when no override is installed.</summary>
    public static readonly IFileStore DefaultFileStore = new PersistentFileStore();

    /// <summary>Test seam: install a store; null restores <see cref="DefaultFileStore"/>.</summary>
    public static IFileStore FileStore
    {
        get => s_fileStoreOverride ?? DefaultFileStore;
        set => s_fileStoreOverride = value;
    }

    public static string Serialize<T>(this T toSerialize)
    {
        //return JsonUtility.ToJson(toSerialize);
        return JsonConvert.SerializeObject(toSerialize);
    }

    public static T Deserialize<T>(this string toDeSerialize)
    {
        return JsonConvert.DeserializeObject<T>(toDeSerialize);
    }

    public static bool FileExists(string fileName)
    {
        return FileStore.Exists(fileName);
    }

    public static string LoadFile(string fileName)
    {
        if (FileStore.Exists(fileName))
        {
            return FileStore.Load(fileName);
        }

        Debug.Log($"File: {FileStore.GetFilePath(fileName)} does not exist");
        return null;
    }

    public static void SaveFile(string fileName, string fileContent)
    {
        FileStore.Save(fileName, fileContent);
    }

    public static bool DeleteFile(string fileName)
    {
        return FileStore.Delete(fileName);
    }

    /// <summary>
    ///Fibonacci number at n in sequence
    /// </summary>
    /// <param name="n">nth number</param>
    /// <returns></returns>
    public static int Fib(int n)
    {
        return (n < 2) ? n : Fib(n - 1) + Fib(n - 2);
    }

    public static string RemoveSpecialCharacters(string str)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char c in str)
        {
            if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '.' || c == '_')
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    static string Md5Sum(string strToEncrypt)
    {
        byte[] asciiBytes = System.Text.ASCIIEncoding.ASCII.GetBytes(strToEncrypt);
        byte[] hashedBytes = System.Security.Cryptography.MD5CryptoServiceProvider.Create().ComputeHash(asciiBytes);
        string hashedString = BitConverter.ToString(hashedBytes).Replace("-", "").ToLower();
        return hashedString;
    }
}
