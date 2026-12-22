<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/ark-mark-dark.svg">
  <img src="assets/ark-mark.svg" alt="The ARK mark" width="130">
</picture>

# ARK-RAPID Utility Library

**The helpers every .NET project ends up writing, written once, with safe defaults.**<br>
Files, uploads, passwords, HTTP, email, dates and CSV in one small package: `ark.net.util`.

[![ARK score](https://ark-repo-tracer.immanuel.co/github/ir-dev/ark.api.util/ark-badge.svg)](https://ark-repo-tracer.immanuel.co/github/ir-dev/ark.api.util)
[![NuGet](https://img.shields.io/nuget/v/ark.net.util?logo=nuget&color=2a5d66)](https://www.nuget.org/packages/ark.net.util)
[![Downloads](https://img.shields.io/nuget/dt/ark.net.util?color=2a5d66)](https://www.nuget.org/packages/ark.net.util)
[![.NET 9](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/9.0)
[![Last commit](https://img.shields.io/github/last-commit/ir-dev/ark.api.util)](https://github.com/ir-dev/ark.api.util/commits/main)

[Why it is different](#why-it-is-different) ·
[Install](#install) ·
[Features](#features) ·
[Upgrading](#upgrading-from-10x) ·
[Build and test](#build-and-test)

</div>

## Why it is different

Most utility libraries save you typing. This one also covers the mistakes that hand-written helpers tend to make.

| You call | What it takes care of |
|---|---|
| `FileUtil.Save` | Never overwrites: creates the folder, then `report.txt`, `report_1.txt`, `report_2.txt`, even with concurrent writers |
| `FileUtil.ExportToCsv` | Escapes cells that a spreadsheet would run as formulas |
| `MapArkUpload` | Requires sign-in and an antiforgery token, stores under random names, checks type, size, count and content |
| `PwdUtil.Hash` | PBKDF2-SHA256 with 600,000 iterations and a random salt; verification is constant-time |
| `HttpUtil` | One shared client, a timeout on every call, and an `Authorization` value that never carries over to the next request |
| `EmailUtil` | Requires TLS, so credentials are not sent in clear text |
| `ArkHelper.RandomString` | Uses a cryptographically secure generator |

## Install

```powershell
dotnet add package ark.net.util
```

```csharp
using ark.net.util;
```

The package targets .NET 9 and uses the ASP.NET Core shared framework.

> [!NOTE]
> This page describes version **1.1.0**. The NuGet badge above shows the latest published version. In 1.0.x the upload,
> password, HTTP and email helpers behave differently: see [Upgrading](#upgrading-from-10x).

## Features

[Files](#files) · [CSV](#csv-export) · [Uploads](#file-uploads-aspnet-core) · [Passwords](#passwords) ·
[HTTP](#http) · [Email](#email) · [Dates](#dates-and-time) · [Random values](#random-values) · [Checks](#quick-checks)

### Files

```csharp
FileUtil.Save(@"C:\Data\report.txt", "first");       // C:\Data\report.txt
FileUtil.Save(@"C:\Data\report.txt", "second");      // C:\Data\report_1.txt
FileUtil.Save(@"C:\Data\photo.png", bytes);          // byte[] works too

FileUtil.AppendToFileName("report.csv", "2026");     // report_2026.csv
FileUtil.SanitizeFileName("inv@lid:fi*le?.txt");     // inv_lid_fi_le__txt  (dots and @ are replaced too)
FileUtil.RemoveInvalidCharsFromFilename("inv:al*id?.txt");   // invalid.txt  (keeps the extension)

FileUtil.CreateIfNotExistDirectory(@"C:\Data\Out");
FileUtil.CreateFileSequence(@"C:\Data\report.txt");  // next free name, without creating the file
```

Paths are used exactly as given. Clean any name that comes from a user, and combine it with a folder you control.

### CSV export

```csharp
byte[] csv = FileUtil.ExportToCsv(new[]
{
    new { Id = 1, Name = "Alice" },
    new { Id = 2, Name = "=1+1" }       // written as '=1+1, so it stays text
});
```

### File uploads (ASP.NET Core)

```csharp
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();
builder.Services.AddArkUpload(builder.Environment, cfg =>
{
    cfg.MaxFileSizeBytes = 5 * 1024 * 1024;   // default 10 MB
    cfg.MaxFileCount = 3;                     // default 10
    cfg.AllowedExtensions.Add(".pdf");        // default .jpg .jpeg .png .gif .webp .bmp
});

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapArkUpload();                           // POST api/upload
// app.MapArkUpload("files", "UploadPolicy"); // your own route and authorization policy
```

Set up your own authentication scheme as usual. Then, for every upload:

- Files go to `App_Data/Upload/<date>/`, outside the public web root, under a random name.
- The client's file name is returned for display only and is never used as a path.
- Script, markup and executable types (`.html`, `.svg`, `.js`, `.exe`, `.aspx` and more) are refused, even if you allow them by mistake.
- The first bytes of images and PDFs must match their extension.
- All files are validated before any is written.

To handle the request yourself, call `ArkUpload.Save(files, config)`. It throws `UploadValidationException` when a file is refused.

### Passwords

```csharp
string hash = PwdUtil.Hash(password);

if (PwdUtil.Verify(password, hash) && PwdUtil.NeedsRehash(hash))
    hash = PwdUtil.Hash(password);            // upgrade an older hash at sign-in, then store it

var (valid, errors) = PwdUtil.ValidatePolicy(password);
var (strict, _) = PwdUtil.ValidatePolicy(password, new PwdPolicy { MinimumLength = 12 });
```

The default policy asks for 8 to 64 characters with upper case, lower case, a digit and a special character, at least
4 different characters, and no more than 2 repeats in a row. It also refuses common passwords. Every rule can be
changed, and `LoadCommonPasswords(path)` adds a longer list of your own.

### HTTP

```csharp
var user  = await HttpUtil.Get<User>("https://api.example.com/users/1");
var mine  = await HttpUtil.Get<User>("https://api.example.com/me", $"Bearer {token}");
var saved = await HttpUtil.Post<NewUser, User>("https://api.example.com/users", $"Bearer {token}", newUser);
var text  = await HttpUtil.PostForm("https://api.example.com/form", new() { ["name"] = "Alice" });

HttpUtil.RequestTimeout = TimeSpan.FromSeconds(10);   // default 30 seconds, applies to all calls
```

Error status codes throw `HttpRequestException`. Validate any URL that comes from a user before calling it.

### Email

```csharp
var mail = new EmailUtil(account, password, "noreply@example.com", "My App", "Welcome", "smtp.example.com", 587);

mail.SendEmail("user@example.com", "<h1>Hello</h1>");
mail.SendEmail(to, cc, bcc, html, "Subject", "Display name");   // to, cc and bcc are string[]

EmailUtil.IsValidFormat("user@example.com");   // true
```

Port 465 uses TLS from the start and other ports use STARTTLS; change it with `SocketOptions`. Read the account and
password from user secrets or environment variables, and HTML-encode user values that you place in the body.

### Dates and time

```csharp
DateUtil.CurrentDateStamp();                          // 2026_01_05
DateUtil.CurrentTimeStamp();                          // 2026_01_05_14_35_12_000417  (milliseconds, padded to 6 digits)
DateUtil.MonthStamp(new DateTime(2026, 1, 5));        // 2026_01

double now = DateUtil.CurrentEpochTime();             // seconds since 1970, UTC
DateUtil.EpochToDateTime(1767225600);                 // 2026-01-01 00:00 (UTC)
DateUtil.EpochToIndiaDateTime(1767225600);            // 2026-01-01 05:30
DateUtil.EpochToZoneDateTime(1767225600, "Central Standard Time");   // 2025-12-31 18:00
```

`YearStamp`, `DateStamp`, `CurrentYearStamp`, `CurrentMonthStamp`, `CurrentTimeOnlyStamp` and `CurrentTimeOnlyMsStamp`
are there too. An unknown time zone returns `null`.

### Random values

```csharp
ArkHelper.RandomString(12);              // letters, secure: tokens, temporary passwords
ArkHelper.RandomDigits(6);               // digits, secure: one-time codes
ArkHelper.Random(1, 10);                 // 1 to 9, not for secrets
ArkHelper.GetRandomDate(2000, 2010);     // handy for test data
```

### Quick checks

```csharp
string? name = "  ";
name.AnyNull();                  // true for null, empty or whitespace
"9876543210".IsValidPhone();     // true: only checks for at least 10 characters
```

## Upgrading from 1.0.x

- **Uploads:** `UtilController` is gone and the endpoint is no longer registered for you. Call `app.MapArkUpload()`.
- **Upload folder:** the default moved from `wwwroot/Upload` to `App_Data/Upload`.
- **Passwords:** existing hashes still verify. Use `NeedsRehash` to upgrade them at sign-in.
- **Email:** the connection now fails if the server does not offer TLS.
- **Obsolete:** `Logic` and `UseArkUpload()` still work but give a compiler warning.

## Build and test

```powershell
git clone https://github.com/ir-dev/ark.api.util.git
cd ark.api.util
dotnet test Ark.Api.util/Ark.Api.util.Tests
```

| Folder | What it holds |
|---|---|
| [`Ark.Api.util/ark.api.util`](Ark.Api.util/ark.api.util) | The library and its [package README](Ark.Api.util/ark.api.util/README.md) |
| [`Ark.Api.util/Ark.Api.util.Tests`](Ark.Api.util/Ark.Api.util.Tests) | Unit tests |
| [`Ark.Api.util/Ark.Test.Web`](Ark.Api.util/Ark.Test.Web) | Sample web app with a working upload endpoint |

Every restore audits direct and transitive NuGet packages, and the build fails on high or critical advisories.

**Contributing:** this repository is public. Keep real settings in `dotnet user-secrets` or environment variables,
never in `appsettings.json`, tests or samples.

## License

MIT. Free to use in personal and commercial projects.
