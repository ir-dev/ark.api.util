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

1. Optional: describe the changes at the top of `<PackageReleaseNotes>` in
   `Ark.Api.util/ark.api.util/ark.net.util.csproj`, under a line that says `Next release:`. The workflow puts the version
   number there.
2. Merge to `main`, then open **Actions > Publish to NuGet > Run workflow** and keep the branch on `main`.
3. Choose which part of the last release's number to raise, and run it:

   | bump | After 1.1.0 |
   |---|---|
   | patch | 1.1.1 |
   | minor | 1.2.0 |
   | major | 2.0.0 |

   To release some other number, type it under **version**. To rehearse, tick **Dry run**: it builds, tests and packs, but
   publishes nothing, so the last two jobs show as skipped.

The workflow publishes the package to nuget.org, then creates the tag and the GitHub release. It stops before publishing
if the commit is already released or the version is already taken.

It commits nothing, so the tags are the record of what was released, and `<Version>` in the project file can stay as it
is. A `<Version>` higher than the automatic number is released as it stands. If you wrote notes under `Next release:`,
change that line to the released version before you write the next ones.

Pushing a tag such as `v1.2.0` also works, and releases exactly that version.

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
