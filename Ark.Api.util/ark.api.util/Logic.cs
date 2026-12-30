using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ark.net.util
{
    [Obsolete("Use ArkUpload.Save(files, config) or endpoints.MapArkUpload() instead.")]
    public class Logic
    {
        /// <summary>
        /// Stores uploaded files using <see cref="ArkUpload.Save"/>: random file names, allowlisted types and size limits.
        /// </summary>
        public List<dynamic> PersistImage(Microsoft.AspNetCore.Http.IFormFileCollection files)
        {
            using var scope = ServiceActivator.GetScope()
                ?? throw new InvalidOperationException("Upload is not configured. Call app.UseArkUpload() or use endpoints.MapArkUpload().");
            var uplConfig = scope.ServiceProvider.GetService<UploadConfig>()
                ?? throw new InvalidOperationException("Upload is not configured. Call services.AddArkUpload(...).");
            return ArkUpload.Save(files, uplConfig).Cast<dynamic>().ToList();
        }
        public string GetDirectory(string dirpath)
        {
            return FileUtil.CreateIfNotExistDirectory(dirpath);
        }
        public string GetFile(string fullfilepath, int? seq = null)
        {
            return FileUtil.CreateFileSequence(fullfilepath, seq);
        }
    }
}
