<div align="center">

<img src="assets/brand/banner.svg" alt="ARK-RAPID Standard Utilities. Safe-by-default helpers for .NET" width="100%">

# ARK-RAPID Utility Library

**The helpers every .NET project ends up writing, written once, with safe defaults.**<br>
Files, uploads, passwords, HTTP, email, dates and CSV in one small package: `ark.net.util`.

[![ARK score](https://ark-repo-tracer.immanuel.co/github/ir-dev/ark.api.util/ark-badge.svg)](https://ark-repo-tracer.immanuel.co/github/ir-dev/ark.api.util)
[![CI](https://img.shields.io/github/actions/workflow/status/ir-dev/ark.api.util/ci.yml?branch=main&label=CI&logo=githubactions&logoColor=white&labelColor=0E2A47)](https://github.com/ir-dev/ark.api.util/actions/workflows/ci.yml)
[![NuGet version](https://img.shields.io/nuget/v/ark.net.util?label=NuGet&logo=nuget&labelColor=0E2A47&color=1F6FEB)](https://www.nuget.org/packages/ark.net.util)
[![NuGet downloads](https://img.shields.io/nuget/dt/ark.net.util?label=downloads&labelColor=0E2A47&color=1F6FEB)](https://www.nuget.org/packages/ark.net.util)
[![.NET 9 and .NET 10](https://img.shields.io/badge/.NET-9%20%7C%2010-1F6FEB?logo=dotnet&labelColor=0E2A47)](#quick-start)
[![License: MIT](https://img.shields.io/badge/license-MIT-1F6FEB?labelColor=0E2A47)](LICENSE)
[![Last commit](https://img.shields.io/github/last-commit/ir-dev/ark.api.util?labelColor=0E2A47&color=1F6FEB)](https://github.com/ir-dev/ark.api.util/commits/main)

[Quick start](#quick-start) ·
[Why it is different](#why-it-is-different) ·
[Features](#features) ·
[Upgrading](#upgrading-from-10x) ·
[Build and test](#build-and-test) ·
[Contributing](#contributing)

</div>

## Quick start

```powershell
dotnet add package ark.net.util
```

```csharp
using ark.net.util;

FileUtil.Save("reports/today.txt", "first");     // creates the folder and today.txt
FileUtil.Save("reports/today.txt", "second");    // today_1.txt: nothing is overwritten

string hash = PwdUtil.Hash("Tr0ub4dor&3x");      // salted PBKDF2-SHA256, 600,000 iterations
PwdUtil.Verify("Tr0ub4dor&3x", hash);            // true

byte[] csv = FileUtil.ExportToCsv(rows);         // a cell like =1+1 stays text in a spreadsheet
string code = ArkHelper.RandomDigits(6);         // one-time code from a secure generator
```

It supports .NET 9 and .NET 10, in web apps, services and console tools. The package builds on ASP.NET Core, so the
ASP.NET Core runtime must be installed where your app runs.

> [!NOTE]
> This page describes version **1.1.0**. The NuGet badge above shows the latest published version. In 1.0.x the upload,
> password, HTTP and email helpers behave differently: see [Upgrading](#upgrading-from-10x).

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

## Features

<table>
  <tr>
    <td width="33%" valign="top">
      <a href="#files"><img src="assets/brand/icons/files.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#files">Files</a></b><br>
      Save without overwriting, clean file names, find the next free name.
    </td>
    <td width="33%" valign="top">
      <a href="#file-uploads-aspnet-core"><img src="assets/brand/icons/upload.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#file-uploads-aspnet-core">Uploads</a></b><br>
      A validated ASP.NET Core upload endpoint in one line.
    </td>
    <td width="33%" valign="top">
      <a href="#passwords"><img src="assets/brand/icons/password.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#passwords">Passwords</a></b><br>
      Hash, verify, upgrade old hashes and check a policy.
    </td>
  </tr>
  <tr>
    <td valign="top">
      <a href="#http"><img src="assets/brand/icons/http.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#http">HTTP</a></b><br>
      Typed GET and POST, forms, tokens and timeouts.
    </td>
    <td valign="top">
      <a href="#email"><img src="assets/brand/icons/email.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#email">Email</a></b><br>
      HTML mail over SMTP, always encrypted.
    </td>
    <td valign="top">
      <a href="#csv-export"><img src="assets/brand/icons/csv.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#csv-export">CSV export</a></b><br>
      Any list of objects to CSV, safe to open in a spreadsheet.
    </td>
  </tr>
  <tr>
    <td valign="top">
      <a href="#dates-and-time"><img src="assets/brand/icons/dates.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#dates-and-time">Dates and time</a></b><br>
      Sortable stamps, epoch conversion and time zones.
    </td>
    <td valign="top">
      <a href="#random-values"><img src="assets/brand/icons/random.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#random-values">Random values</a></b><br>
      Secure tokens and one-time codes, plus test data.
    </td>
    <td valign="top">
      <a href="#quick-checks"><img src="assets/brand/icons/checks.svg" width="48" height="48" alt=""></a><br>
      <b><a href="#quick-checks">Quick checks</a></b><br>
      Short tests for empty text and phone numbers.
    </td>
  </tr>
</table>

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
Which characters count as invalid depends on the operating system: Linux allows `:`, `*` and `?` in file names, so they
are kept there.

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

Set up your own authentication scheme as usual. Every upload then passes the same checks:

```mermaid
flowchart LR
    A([POST api/upload]) --> B{Signed in?}
    B -- yes --> C{Antiforgery<br>token valid?}
    C -- yes --> D{Count, type, size<br>and content OK?}
    D -- yes --> E[(Saved in App_Data/Upload<br>under a random name)]
    B -- no --> X[Refused:<br>nothing is saved]
    C -- no --> X
    D -- no --> X
```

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

JSON names match whatever their case, so `name` in the response fills a property called `Name`.

### Email

```csharp
var mail = new EmailUtil(account, password, "noreply@example.com", "My App", "Welcome", "smtp.example.com", 587);

mail.SendEmail("user@example.com", "<h1>Hello</h1>");
mail.SendEmail(to, cc, bcc, html, "Subject", "Display name");   // to, cc and bcc are string[]

EmailUtil.IsValidFormat("user@example.com");   // true
```

Port 465 uses TLS from the start and other ports use STARTTLS; change it with `SocketOptions`. Read the account and
password from user secrets or environment variables, and HTML-encode user values that you place in the body.

### CSV export

```csharp
byte[] csv = FileUtil.ExportToCsv(new[]
{
    new { Id = 1, Name = "Alice" },
    new { Id = 2, Name = "=1+1" }       // written as '=1+1, so it stays text
});
```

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
- **HTTP:** `Get<T>` now matches JSON names whatever their case, as `Post` already did.
- **Cookies:** `HttpUtil` no longer keeps cookies between calls, because one user's session could reach another user's
  request. If you relied on that, use your own `HttpClient` with a `CookieContainer` for each user.
- **Tokens:** an `Authorization` value that contains a line break now throws `ArgumentException`.
- **Obsolete:** `Logic` and `UseArkUpload()` still work but give a compiler warning.

## Build and test

You need the .NET 10 SDK or later.

```powershell
git clone https://github.com/ir-dev/ark.api.util.git
cd ark.api.util
dotnet test Ark.Api.util/Ark.Api.util.sln
```

| Folder | What it holds |
|---|---|
| [`Ark.Api.util/ark.api.util`](Ark.Api.util/ark.api.util) | The library and its [package README](Ark.Api.util/ark.api.util/README.md) |
| [`Ark.Api.util/Ark.Api.util.Tests`](Ark.Api.util/Ark.Api.util.Tests) | Unit tests |
| [`Ark.Api.util/Ark.Test.Web`](Ark.Api.util/Ark.Test.Web) | Sample web app with a working upload endpoint |
| [`assets/brand`](assets/brand) | Logos, icons and colours |

Every restore audits direct and transitive NuGet packages, and the build fails on high or critical advisories.

## Contributing

Bug reports, fixes and new helpers are welcome: start with [CONTRIBUTING.md](CONTRIBUTING.md). Please report security
problems privately, as described in [SECURITY.md](SECURITY.md).

If this library saves you time, [star the repository](https://github.com/ir-dev/ark.api.util). It helps other .NET
developers find it.

## License

[MIT](LICENSE). Free to use in personal and commercial projects.
