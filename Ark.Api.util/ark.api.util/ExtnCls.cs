using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;

namespace ark.net.util
{
    public static class ServiceActivator
    {
        internal static IServiceProvider? _serviceProvider = null;

        /// <summary>Only needed by the obsolete <see cref="Logic.PersistImage(Microsoft.AspNetCore.Http.IFormFileCollection)"/>.</summary>
        [Obsolete("Not needed with endpoints.MapArkUpload(); kept for backward compatibility.")]
        public static void UseArkUpload(this IApplicationBuilder app)
        {
            _serviceProvider = app.ApplicationServices;
        }
        public static IServiceScope? GetScope(IServiceProvider? serviceProvider = null)
        {
            var provider = serviceProvider ?? _serviceProvider;
            return provider?
                .GetRequiredService<IServiceScopeFactory>()
                .CreateScope();
        }
    }
    public static class ExtnCls
    {
        /// <summary>Stores uploads in <c>&lt;current directory&gt;/App_Data/Upload</c>, outside the public web root.</summary>
        public static void AddArkUpload(this IServiceCollection service)
        {
            service.AddArkUpload(new UploadConfig() { FullPath = System.IO.Path.Combine(Environment.CurrentDirectory, "App_Data", "Upload") });
        }
        public static void AddArkUpload(this IServiceCollection service, UploadConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);
            service.AddSingleton<UploadConfig>(config);
        }
        public static void AddArkUpload(this IServiceCollection service, string fullpath)
        {
            service.AddArkUpload(new UploadConfig() { FullPath = fullpath });
        }
        /// <summary>Stores uploads in <c>&lt;content root&gt;/App_Data/Upload</c>, outside the public web root.</summary>
        public static void AddArkUpload(this IServiceCollection service, IWebHostEnvironment env)
        {
            service.AddArkUpload(new UploadConfig() { FullPath = System.IO.Path.Combine(env.ContentRootPath, "App_Data", "Upload") });
        }
        public static void AddArkUpload(this IServiceCollection service, IWebHostEnvironment env, Action<UploadConfig> configure)
        {
            var config = new UploadConfig() { FullPath = System.IO.Path.Combine(env.ContentRootPath, "App_Data", "Upload") };
            configure(config);
            service.AddArkUpload(config);
        }
    }
    public class UploadConfig
    {
        public string? RelativePath { get; set; }

        /// <summary>Folder that uploads are stored in. Keep it outside wwwroot so uploads are never served as active content.</summary>
        public string FullPath { get; set; } = string.Empty;

        /// <summary>Extensions accepted (lower case, with dot). Default: common image types.</summary>
        public HashSet<string> AllowedExtensions { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp"
        };

        /// <summary>Extensions always refused, even if added to <see cref="AllowedExtensions"/>: script, markup and executable types.</summary>
        public HashSet<string> BlockedExtensions { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ".html", ".htm", ".xhtml", ".shtml", ".svg", ".svgz", ".xml", ".js", ".mjs", ".css",
            ".exe", ".dll", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".sh", ".msi", ".jar",
            ".asp", ".aspx", ".ashx", ".asmx", ".axd", ".cshtml", ".razor", ".config", ".php", ".jsp", ".cgi", ".pl", ".py"
        };

        /// <summary>Maximum size of one file in bytes. Default 10 MB.</summary>
        public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;

        /// <summary>Maximum number of files per request. Default 10.</summary>
        public int MaxFileCount { get; set; } = 10;

        /// <summary>Check leading bytes against the extension for known types. Default true.</summary>
        public bool VerifyFileSignature { get; set; } = true;
    }
}
