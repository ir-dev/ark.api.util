using ark.net.util;
using MailKit.Security;
using System.Reflection;
using System.Text;

namespace Ark.Api.util.Tests;

public sealed class UtilTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "arkfile-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void FileUtil_Save_never_overwrites_and_numbers_files()
    {
        var path = Path.Combine(_dir, "log.txt");

        Assert.Equal(path, FileUtil.Save(path, "one"));
        Assert.Equal(Path.Combine(_dir, "log_1.txt"), FileUtil.Save(path, "two"));
        Assert.Equal(Path.Combine(_dir, "log_2.txt"), FileUtil.Save(path, Encoding.UTF8.GetBytes("three")));
        Assert.Equal("one", File.ReadAllText(path));
    }

    [Fact]
    public void FileUtil_Save_does_not_retry_a_failed_write()
    {
        // A full disk cannot be produced here, so the private writer is called with a write that fails.
        var saveNew = typeof(FileUtil).GetMethod("SaveNew", BindingFlags.NonPublic | BindingFlags.Static)!;
        int attempts = 0;
        Action<FileStream> write = _ =>
        {
            if (++attempts > 3) throw new InvalidOperationException("The write was retried.");
            throw new IOException("Disk full.");
        };

        var ex = Assert.Throws<TargetInvocationException>(() => saveNew.Invoke(null, new object[] { Path.Combine(_dir, "log.txt"), write }));

        Assert.IsType<IOException>(ex.InnerException);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public void Legacy_Logic_GetFile_no_longer_recurses_forever()
    {
        var path = Path.Combine(_dir, "dup.png");
        Directory.CreateDirectory(_dir);
        File.WriteAllText(path, "x");

#pragma warning disable CS0618 // testing the obsolete API on purpose
        Assert.Equal(Path.Combine(_dir, "dup_1.png"), new Logic().GetFile(path));
#pragma warning restore CS0618
    }

    [Fact]
    public void Parallel_saves_to_the_same_name_all_get_distinct_files()
    {
        var path = Path.Combine(_dir, "race.txt");
        var results = new string[20];
        Parallel.For(0, results.Length, i => results[i] = FileUtil.Save(path, i.ToString()));

        Assert.Equal(results.Length, results.Distinct().Count());
        Assert.Equal(results.Length, Directory.GetFiles(_dir).Length);
    }

    [Theory]
    [InlineData("..", "")]
    [InlineData(".", "")]
    [InlineData("a/b.txt", "ab.txt")]
    public void RemoveInvalidCharsFromFilename_drops_dot_segments(string input, string expected)
    {
        Assert.Equal(expected, FileUtil.RemoveInvalidCharsFromFilename(input));
    }

    [Fact]
    public void Csv_export_is_complete_and_escapes_formulas()
    {
        var rows = new[] { new { Id = 1, Name = "=HYPERLINK(\"http://x\")" }, new { Id = 2, Name = "Bob" } };

        var csv = Encoding.UTF8.GetString(FileUtil.ExportToCsv(rows));

        Assert.Contains("Bob", csv);                       // output was empty before the flush fix
        Assert.DoesNotContain(",=", csv);                   // formula not at the start of a cell
        Assert.DoesNotContain(",\"=", csv);
        Assert.Contains("'=HYPERLINK", csv);                // escaped with a leading quote
    }

    [Fact]
    public void RandomString_has_requested_length_and_alphabet()
    {
        var s = ArkHelper.RandomString(32);
        Assert.Equal(32, s.Length);
        Assert.All(s, c => Assert.True(char.IsAsciiLetter(c)));
        Assert.All(ArkHelper.RandomString(16, only_alphabets: true), c => Assert.True(char.IsAsciiLetterUpper(c)));
        Assert.All(ArkHelper.RandomDigits(6), c => Assert.True(char.IsAsciiDigit(c)));
    }

    [Fact]
    public void GetRandomDate_can_return_december_and_month_end()
    {
        var dates = Enumerable.Range(0, 20000).Select(_ => ArkHelper.GetRandomDate(2000, 2001)).ToList();
        Assert.Contains(dates, d => d.Month == 12);
        Assert.Contains(dates, d => d.Day == DateTime.DaysInMonth(d.Year, d.Month));
    }

    [Fact]
    public void Unknown_time_zone_returns_null()
    {
        Assert.Null(DateUtil.EpochToZoneDateTime(0, "Not/AZone"));
        Assert.NotNull(DateUtil.EpochToZoneDateTime(0, "UTC"));
    }

    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    [InlineData(2525, SecureSocketOptions.StartTls)]
    [InlineData(25, SecureSocketOptions.StartTls)]
    public void EmailUtil_requires_tls(int port, SecureSocketOptions expected)
    {
        var util = new EmailUtil("a@example.com", "pw", "a@example.com", "A", "S", "smtp.example.com", port);
        Assert.Equal(expected, util.SocketOptions);
    }
}
