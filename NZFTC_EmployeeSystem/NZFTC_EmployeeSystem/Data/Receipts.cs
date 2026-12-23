using System;
using System.IO;
using System.Linq;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>Keeps copies of receipts in a Receipts folder beside the database.</summary>
    public static class Receipts
    {
        private const long BiggestFile = 10 * 1024 * 1024; // 10 MB

        // How each kind of file starts. The name can say .pdf and still be anything
        private static readonly (string Extension, byte[] Start)[] Kinds =
        {
            (".pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 }),
            (".png", new byte[] { 0x89, 0x50, 0x4E, 0x47 }),
            (".jpg", new byte[] { 0xFF, 0xD8, 0xFF })
        };

        private static string Folder => Path.Combine(AppDbContext.DataFolder, "Receipts");

        /// <summary>Says why a file can't be used, or null when it can.</summary>
        public static string? Problem(string path)
        {
            if (!File.Exists(path))
                return "That file can't be found any more. Please choose it again.";
            if (new FileInfo(path).Length > BiggestFile)
                return "That file is too big. Please choose one under 10 MB.";
            if (RealExtension(path) == null)
                return "Receipts need to be a PDF, JPG or PNG file.";
            return null;
        }

        /// <summary>Copies the file into the Receipts folder and returns its new name.</summary>
        public static string Keep(string path)
        {
            Directory.CreateDirectory(Folder);
            string name = Guid.NewGuid().ToString("N") + RealExtension(path);
            File.Copy(path, Path.Combine(Folder, name));
            return name;
        }

        /// <summary>The full path of a saved receipt, or null when the file is gone.</summary>
        public static string? Find(string? name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            // Only ever look inside the folder, and only for the kinds that can be saved
            string path = Path.Combine(Folder, Path.GetFileName(name));
            return File.Exists(path) && Kinds.Any(k => k.Extension == Path.GetExtension(path)) ? path : null;
        }

        public static void Delete(string? name)
        {
            if (Find(name) is string path)
                File.Delete(path);
        }

        private static string? RealExtension(string path)
        {
            var start = new byte[4];
            using (var file = File.OpenRead(path))
                file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);

            return Kinds.FirstOrDefault(k => start.AsSpan().StartsWith(k.Start)).Extension;
        }
    }
}
