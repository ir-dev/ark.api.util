![ARK-RAPID Standard Utilities. Safe-by-default helpers for .NET](https://raw.githubusercontent.com/ir-dev/ark.api.util/main/assets/brand/banner.png)

# ARK-RAPID Utility Library

**The helpers every .NET project ends up writing, written once, with safe defaults.**
Files, uploads, passwords, HTTP, email, dates and CSV in one small package.

[![CI](https://img.shields.io/github/actions/workflow/status/ir-dev/ark.api.util/ci.yml?branch=main&label=CI&logo=githubactions&logoColor=white&labelColor=0E2A47)](https://github.com/ir-dev/ark.api.util/actions/workflows/ci.yml)
[![NuGet downloads](https://img.shields.io/nuget/dt/ark.net.util?label=downloads&labelColor=0E2A47&color=1F6FEB)](https://www.nuget.org/packages/ark.net.util)
[![License: MIT](https://img.shields.io/badge/license-MIT-1F6FEB?labelColor=0E2A47)](https://github.com/ir-dev/ark.api.util/blob/main/LICENSE)

[Full documentation and source on GitHub](https://github.com/ir-dev/ark.api.util#readme)

## Install

```powershell
dotnet add package ark.net.util
```

It supports .NET 9 and .NET 10. The ASP.NET Core runtime must be installed where your app runs.

## Files and CSV

```csharp
using ark.net.util;

FileUtil.Save("reports/today.txt", "first");       // creates the folder and today.txt
FileUtil.Save("reports/today.txt", "second");      // today_1.txt: nothing is overwritten
FileUtil.AppendToFileName("report.csv", "2026");   // report_2026.csv

byte[] csv = FileUtil.ExportToCsv(new[]
{
    new { Id = 1, Name = "Alice" },
    new { Id = 2, Name = "=1+1" }                  // written as '=1+1, so a spreadsheet does not run it
});
```

Paths are used as given, so pass only trusted paths. Clean a name that comes from a user with
`FileUtil.SanitizeFileName()`.

## File upload (ASP.NET Core)

The upload endpoint is opt-in. It requires an authenticated user and an antiforgery token.

```csharp
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();
builder.Services.AddArkUpload(builder.Environment, cfg =>
{
    cfg.MaxFileSizeBytes = 5 * 1024 * 1024;   // default 10 MB
    cfg.AllowedExtensions.Add(".pdf");        // default .jpg .jpeg .png .gif .webp .bmp
});

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapArkUpload();                           // POST api/upload
```

* Files are stored in `App_Data/Upload/<date>/` under a random name. The client's file name is never used as a path.
* Script, markup and executable types (`.html`, `.svg`, `.js`, `.exe`, `.aspx` and more) are always refused.
* Image and PDF contents are checked against their extension.
* To store files yourself, call `ArkUpload.Save(files, config)`.

## Passwords

```csharp
string hash = PwdUtil.Hash(password);         // PBKDF2-SHA256, 600,000 iterations
bool ok = PwdUtil.Verify(password, hash);     // constant-time; false for malformed hashes
if (ok && PwdUtil.NeedsRehash(hash))
    hash = PwdUtil.Hash(password);            // upgrade a hash created by 1.0.x, then store it

var (valid, errors) = PwdUtil.ValidatePolicy(password);
```

## HTTP and email

```csharp
var me = await HttpUtil.Get<User>("https://api.example.com/me", $"Bearer {token}");

var mail = new EmailUtil(account, password, "noreply@example.com", "My App", "Welcome", "smtp.example.com", 587);
mail.SendEmail("user@example.com", "<h1>Hello</h1>");
```

* `HttpUtil` sends the `Authorization` value with that request only. Every call times out after
  `HttpUtil.RequestTimeout` (default 30 seconds).
* JSON names match whatever their case, so `name` in the response fills a property called `Name`.
* `EmailUtil` requires TLS: from the start on port 465, STARTTLS on other ports. Change it with `SocketOptions`.

## Dates, random values and checks

```csharp
DateUtil.CurrentDateStamp();                  // 2026_01_05
DateUtil.EpochToIndiaDateTime(1767225600);    // 2026-01-01 05:30
ArkHelper.RandomString(12);                   // letters from a cryptographically secure generator
ArkHelper.RandomDigits(6);                    // digits, for one-time codes
name.AnyNull();                               // true for null, empty or whitespace
```

## Upgrading from 1.0.x

`UtilController` was removed and `app.UseArkUpload()` is no longer needed: call `app.MapArkUpload()`. The default upload
folder moved from `wwwroot/Upload` to `App_Data/Upload`. Existing password hashes still verify. `HttpUtil` no longer keeps cookies
between calls: if you relied on that, use your own `HttpClient`. More in the
[upgrade notes](https://github.com/ir-dev/ark.api.util#upgrading-from-10x).

## License

MIT. Free to use in personal and commercial projects. If it saves you time,
[star it on GitHub](https://github.com/ir-dev/ark.api.util).
