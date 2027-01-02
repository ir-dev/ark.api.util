# Contributing

Bug reports, fixes and new helpers are welcome. For a security problem, follow [SECURITY.md](SECURITY.md) instead of
opening an issue.

## Set up

You need the .NET 10 SDK or later.

```powershell
git clone https://github.com/ir-dev/ark.api.util.git
cd ark.api.util
dotnet test Ark.Api.util/Ark.Api.util.sln
```

## Before you open a pull request

- Add or update a test in `Ark.Api.util/Ark.Api.util.Tests` for the behaviour you change.
- Keep existing calls working. If one has to go, mark it `[Obsolete]` first and add a line to "Upgrading" in the README.
- Keep real settings in `dotnet user-secrets` or environment variables, never in `appsettings.json`, tests or samples.
  This repository is public.

Every pull request is built and tested on Linux and Windows, for .NET 9 and .NET 10.

## Release a version

For maintainers. The [Publish to NuGet](.github/workflows/publish.yml) workflow does the work.

1. Set `<Version>` and `<PackageReleaseNotes>` in `Ark.Api.util/ark.api.util/ark.net.util.csproj` and merge to `main`.
2. Publish that commit in one of two ways:

   - Tag it with the same version and push the tag:

     ```powershell
     git tag v1.1.0
     git push origin v1.1.0
     ```

   - Or open **Actions > Publish to NuGet > Run workflow**, keep the branch on `main` and tick **Publish to nuget.org**.
     The workflow creates the tag for you.

The workflow tests and packs the library, publishes it to nuget.org and creates the GitHub release with the notes from
the project file. It stops before publishing if the tag and `<Version>` differ, or if that version was already released
from another commit.

To rehearse, run it by hand without ticking the box. It builds the package but does not publish it, so the
"Push to nuget.org" and "Create the GitHub release" jobs show as skipped.

### One-time setup

Publishing uses [NuGet trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing), so there is
no API key to store or renew.

1. On nuget.org, open your account menu, choose **Trusted Publishing** and add a policy:

   | Field | Value |
   |---|---|
   | Repository owner | `ir-dev` |
   | Repository | `ark.api.util` |
   | Workflow file | `publish.yml` |
   | Environment | `release` |
   | Scope | Push, new versions of existing packages only |
   | Package or glob pattern | `ark.net.util` |

2. In the GitHub repository, add an Actions secret named `NUGET_USER` with the nuget.org profile name that owns the
   policy (not the email address).
3. In **Settings > Environments**, create an environment named `release`. To control who can publish, limit it to the
   branch `main` and tags matching `v*`, or add yourself as a required reviewer.
