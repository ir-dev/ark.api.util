using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ark.net.util
{
    /// <summary>
    /// Result of a stored upload. <see cref="FileName"/> is the server-generated name on disk;
    /// <see cref="OriginalFileName"/> is the client's name, sanitized, for display only.
    /// </summary>
    public sealed record UploadResult(string FileName, string OriginalFileName, long Size, string DownloadUrl);

    /// <summary>Thrown when an upload is rejected (type, size, count or content checks).</summary>
    public sealed class UploadValidationException : Exception
    {
        public UploadValidationException(string message) : base(message) { }
    }

    /// <summary>
    /// Validates and stores uploaded files.
    /// Files are saved under a random name with an allowlisted extension, inside <see cref="UploadConfig.FullPath"/>;
    /// the client-supplied file name is never used as a path.
    /// </summary>
    public static class ArkUpload
    {
        public static IReadOnlyList<UploadResult> Save(IFormFileCollection? files, UploadConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);
            if (string.IsNullOrWhiteSpace(config.FullPath))
                throw new InvalidOperationException("UploadConfig.FullPath is not set. Register it with services.AddArkUpload(...).");
            if (files == null || files.Count == 0)
                throw new UploadValidationException("No files were sent.");
            if (files.Count > config.MaxFileCount)
                throw new UploadValidationException($"Too many files: at most {config.MaxFileCount} per request.");

            // Validate every file before writing any of them.
            var extensions = new string[files.Count];
            for (int i = 0; i < files.Count; i++)
                extensions[i] = Validate(files[i], config);

            string root = Path.GetFullPath(config.FullPath);
            string dir = Path.GetFullPath(Path.Combine(root, DateUtil.CurrentDateStamp()));
            EnsureUnderRoot(root, dir);
            Directory.CreateDirectory(dir);

            var results = new List<UploadResult>(files.Count);
            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                string storedName = Guid.NewGuid().ToString("N") + extensions[i];
                string target = Path.GetFullPath(Path.Combine(dir, storedName));
                EnsureUnderRoot(root, target);

                using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    file.CopyTo(stream);

                string original = FileUtil.SanitizeFileName(Path.GetFileName(file.FileName ?? string.Empty)) ?? string.Empty;
                results.Add(new UploadResult(storedName, original, file.Length, string.Empty));
            }
            return results;
        }

        private static string Validate(IFormFile file, UploadConfig config)
        {
            string ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || config.BlockedExtensions.Contains(ext) || !config.AllowedExtensions.Contains(ext))
                throw new UploadValidationException($"File type '{ext}' is not allowed.");
            if (file.Length <= 0)
                throw new UploadValidationException("Empty files are not allowed.");
            if (file.Length > config.MaxFileSizeBytes)
                throw new UploadValidationException($"File is too large: the limit is {config.MaxFileSizeBytes} bytes.");
            if (config.VerifyFileSignature && !FileSignature.Matches(file, ext))
                throw new UploadValidationException($"File content does not match the '{ext}' file type.");
            return ext;
        }

        internal static void EnsureUnderRoot(string root, string fullPath)
        {
            string rootWithSep = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!fullPath.StartsWith(rootWithSep, comparison))
                throw new UploadValidationException("Invalid upload path.");
        }
    }

    /// <summary>Checks a file's leading "magic bytes" against its extension.</summary>
    internal static class FileSignature
    {
        private static readonly Dictionary<string, byte[][]> Signatures = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
            [".jpeg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
            [".png"] = new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } },
            [".gif"] = new[] { Encoding.ASCII.GetBytes("GIF87a"), Encoding.ASCII.GetBytes("GIF89a") },
            [".bmp"] = new[] { Encoding.ASCII.GetBytes("BM") },
            [".pdf"] = new[] { Encoding.ASCII.GetBytes("%PDF-") },
        };

        /// <summary>
        /// Returns false when the extension has a known signature and the content does not match it.
        /// Extensions without a known signature rely on the allowlist alone.
        /// </summary>
        public static bool Matches(IFormFile file, string ext)
        {
            Span<byte> header = stackalloc byte[12];
            int read;
            using (var s = file.OpenReadStream())
                read = s.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
            header = header[..read];

            if (ext == ".webp")
                return read >= 12 && header[..4].SequenceEqual("RIFF"u8) && header.Slice(8, 4).SequenceEqual("WEBP"u8);

            if (!Signatures.TryGetValue(ext, out var candidates))
                return true;
            foreach (var sig in candidates)
                if (header.StartsWith(sig))
                    return true;
            return false;
        }
    }

    public static class ArkUploadEndpointExtensions
    {
        /// <summary>
        /// Maps the upload endpoint (POST, multipart form). It is opt-in and secure by default:
        /// it requires an authenticated user (or the given policy) and a valid antiforgery token,
        /// so the app must call <c>app.UseAuthentication()</c>, <c>app.UseAuthorization()</c> and
        /// <c>app.UseAntiforgery()</c>. Request and form size limits follow <see cref="UploadConfig"/>.
        /// </summary>
        /// <param name="endpoints">The endpoint route builder.</param>
        /// <param name="pattern">Route pattern, default <c>api/upload</c>.</param>
        /// <param name="authorizationPolicy">Optional authorization policy name; the default policy is used when null.</param>
        public static RouteHandlerBuilder MapArkUpload(this IEndpointRouteBuilder endpoints, string pattern = "api/upload", string? authorizationPolicy = null)
        {
            var config = endpoints.ServiceProvider.GetService<UploadConfig>()
                ?? throw new InvalidOperationException("Call services.AddArkUpload(...) before MapArkUpload().");
            long limit = checked(config.MaxFileSizeBytes * config.MaxFileCount + 64 * 1024);

            var builder = endpoints.MapPost(pattern, (IFormFileCollection files, [FromServices] UploadConfig uploadConfig) =>
            {
                try
                {
                    return Results.Ok(ArkUpload.Save(files, uploadConfig));
                }
                catch (UploadValidationException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            });

            builder.WithMetadata(new RequestSizeLimitAttribute(limit));
            builder.WithFormOptions(multipartBodyLengthLimit: limit);
            if (string.IsNullOrEmpty(authorizationPolicy))
                builder.RequireAuthorization();
            else
                builder.RequireAuthorization(authorizationPolicy);
            return builder;
        }
    }
}
