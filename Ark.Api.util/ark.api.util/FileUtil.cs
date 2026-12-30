using CsvHelper;
using CsvHelper.Configuration;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ark.net.util
{
    /// <summary>
    /// File helpers. Paths passed to these methods are used as given: they must come from trusted code,
    /// never directly from user input. Use <see cref="SanitizeFileName"/> on any user-supplied name and
    /// combine it with a folder you control.
    /// </summary>
    public class FileUtil
    {
        /// <summary>Upper bound for the "_1", "_2" … sequence before giving up.</summary>
        public const int MaxSequence = 10000;

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>
        /// Wrapper for saving a file, with additional features
        /// 1. creates directory if not exist
        /// 2. appends number sequence to file rather than overwriting (ex: filename_1, _2 etc)
        /// The file is created atomically (FileMode.CreateNew), so concurrent callers never overwrite each other.
        /// </summary>
        /// <param name="path">trusted path to be written</param>
        /// <param name="content">file content</param>
        /// <returns>returns the file path, new if sequence generated otherwise the same as input</returns>
        public static string Save(string path, string content)
        {
            return SaveNew(path, fs =>
            {
                using var writer = new StreamWriter(fs, Utf8NoBom);
                writer.Write(content);
            });
        }
        public static string Save(string path, byte[] content)
        {
            return SaveNew(path, fs => fs.Write(content, 0, content.Length));
        }
        private static string SaveNew(string path, Action<FileStream> write)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) CreateIfNotExistDirectory(dir);
            for (int attempt = 0; attempt < MaxSequence; attempt++)
            {
                var candidate = CreateFileSequence(path);
                FileStream fs;
                try
                {
                    fs = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                }
                catch (IOException) when (File.Exists(candidate))
                {
                    // Another writer created this name between the check and the create: try the next one.
                    continue;
                }
                // Outside the try: a failed write (for example a full disk) must surface, not be retried under a new name.
                using (fs)
                    write(fs);
                return candidate;
            }
            throw new IOException($"Could not find a free file name for '{path}' after {MaxSequence} attempts.");
        }
        public static string CreateIfNotExistDirectory(string dirpath)
        {
            if (!Directory.Exists(dirpath))
                Directory.CreateDirectory(dirpath);
            return dirpath;
        }
        /// <summary>
        /// Returns the first path of "name.ext", "name_1.ext", "name_2.ext" … (starting at <paramref name="seq"/>) that does not exist yet.
        /// </summary>
        public static string CreateFileSequence(string fullfilepath, int? seq = null)
        {
            string dir = Path.GetDirectoryName(fullfilepath) ?? string.Empty;
            string name = Path.GetFileNameWithoutExtension(fullfilepath);
            string ext = Path.GetExtension(fullfilepath);
            int start = seq ?? 0;
            for (int n = start; n < start + MaxSequence; n++)
            {
                string candidate = Path.Combine(dir, n == 0 && !seq.HasValue ? name + ext : $"{name}_{n}{ext}");
                if (!File.Exists(candidate))
                    return candidate;
            }
            throw new IOException($"Could not find a free file name for '{fullfilepath}' after {MaxSequence} attempts.");
        }
        public static string AppendToFileName(string fullfilepath, string toappend, string? extn = null)
        {
            return Path.Combine(Path.GetDirectoryName(fullfilepath) ?? string.Empty, Path.GetFileNameWithoutExtension(fullfilepath) + "_" + toappend + (extn ?? Path.GetExtension(fullfilepath)));
        }
        /// <summary>Removes characters that are invalid in file names. Returns empty for "." and "..".</summary>
        public static string RemoveInvalidCharsFromFilename(string file_name)
        {
            if (string.IsNullOrEmpty(file_name))
                return string.Empty;
            var cleaned = string.Concat(file_name.Split(Path.GetInvalidFileNameChars()));
            return cleaned.Trim() is "." or ".." ? string.Empty : cleaned;
        }
        static readonly Regex removeInvalidChars = new Regex($"[{Regex.Escape(new string(Path.GetInvalidFileNameChars())) + ".@"}]",
            RegexOptions.Singleline | RegexOptions.Compiled | RegexOptions.CultureInvariant);
        public static string SanitizeFileName(string filename)
        {
            if (string.IsNullOrEmpty(filename)) return filename;
            return removeInvalidChars.Replace(filename, "_");
        }
        /// <summary>
        /// Writes records to CSV. Cells that start with =, +, -, @, tab or carriage return are escaped so
        /// spreadsheet apps do not run them as formulas (CSV injection).
        /// </summary>
        public static byte[] ExportToCsv(dynamic records)
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                InjectionOptions = InjectionOptions.Escape
            };
            using (MemoryStream ms = new MemoryStream())
            {
                using (var writer = new StreamWriter(ms, Utf8NoBom, leaveOpen: true))
                using (var csv = new CsvWriter(writer, config))
                {
                    csv.WriteRecords(records);
                    csv.Flush();
                    writer.Flush();
                }
                return ms.ToArray();
            }
        }
    }
}
