using ark.net.util;
using Microsoft.AspNetCore.Http;
using System.Text;

namespace Ark.Api.util.Tests;

public sealed class ArkUploadTests : IDisposable
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D };

    private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "arkupload-" + Guid.NewGuid().ToString("N"));
    private readonly string _root;

    public ArkUploadTests()
    {
        _root = Path.Combine(_sandbox, "a", "b", "upload");
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_sandbox)) Directory.Delete(_sandbox, recursive: true);
    }

    private UploadConfig Config() => new() { FullPath = _root };

    private static FormFileCollection Files(params (string name, byte[] content)[] files)
    {
        var collection = new FormFileCollection();
        foreach (var (name, content) in files)
        {
            var stream = new MemoryStream(content);
            collection.Add(new FormFile(stream, 0, content.Length, "file", name));
        }
        return collection;
    }

    private string[] StoredFiles() => Directory.GetFiles(_sandbox, "*", SearchOption.AllDirectories);

    [Theory]
    [InlineData("../../../escape.png")]
    [InlineData("..\\..\\..\\escape.png")]
    [InlineData("C:\\Windows\\Temp\\escape.png")]
    [InlineData("/tmp/escape.png")]
    public void Traversal_names_are_stored_inside_the_root_under_a_random_name(string name)
    {
        var result = ArkUpload.Save(Files((name, Png)), Config());

        var stored = Assert.Single(StoredFiles());
        Assert.StartsWith(Path.GetFullPath(_root), Path.GetFullPath(stored));
        Assert.DoesNotContain("escape", Path.GetFileName(stored));
        Assert.Equal(Path.GetFileName(stored), result[0].FileName);
    }

    [Fact]
    public void Same_file_name_twice_does_not_crash_and_stores_two_files()
    {
        ArkUpload.Save(Files(("dup.png", Png)), Config());
        ArkUpload.Save(Files(("dup.png", Png)), Config());

        Assert.Equal(2, StoredFiles().Length);
    }

    [Theory]
    [InlineData("x.html")]
    [InlineData("x.svg")]
    [InlineData("x.exe")]
    [InlineData("x.aspx")]
    [InlineData("noextension")]
    public void Disallowed_types_are_rejected(string name)
    {
        Assert.Throws<UploadValidationException>(() => ArkUpload.Save(Files((name, Png)), Config()));
        Assert.Empty(StoredFiles());
    }

    [Fact]
    public void Blocked_types_stay_blocked_even_if_allowlisted()
    {
        var config = Config();
        config.AllowedExtensions.Add(".html");

        Assert.Throws<UploadValidationException>(() => ArkUpload.Save(Files(("x.html", Png)), config));
    }

    [Fact]
    public void Content_that_does_not_match_the_extension_is_rejected()
    {
        var html = Encoding.UTF8.GetBytes("<script>alert(1)</script>");

        Assert.Throws<UploadValidationException>(() => ArkUpload.Save(Files(("x.png", html)), Config()));
    }

    [Fact]
    public void Oversized_files_and_too_many_files_are_rejected()
    {
        var config = Config();
        config.MaxFileSizeBytes = 8;
        Assert.Throws<UploadValidationException>(() => ArkUpload.Save(Files(("x.png", Png)), config));

        config = Config();
        config.MaxFileCount = 1;
        Assert.Throws<UploadValidationException>(() => ArkUpload.Save(Files(("a.png", Png), ("b.png", Png)), config));
        Assert.Empty(StoredFiles());
    }

    [Fact]
    public void Nothing_is_written_when_any_file_in_the_batch_is_invalid()
    {
        Assert.Throws<UploadValidationException>(() => ArkUpload.Save(Files(("ok.png", Png), ("bad.html", Png)), Config()));
        Assert.Empty(StoredFiles());
    }

    [Fact]
    public void Default_upload_folder_is_outside_wwwroot()
    {
        Assert.DoesNotContain("wwwroot", new UploadConfig().FullPath);
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddArkUpload();
        var config = (UploadConfig)services.Single(s => s.ServiceType == typeof(UploadConfig)).ImplementationInstance!;
        Assert.Contains(Path.Combine("App_Data", "Upload"), config.FullPath);
    }
}
