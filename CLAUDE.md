# CLAUDE.md

Guide for coding agents working in this repository. English only.

## What this is

`Infrastructure.Data.Dapper` is a NuGet package (`net10.0`): a Repository and Unit of Work implementation over
Dapper.Contrib. It implements `IRepository<TEntity>` and `IUnitOfWork` from `Infrastructure.Data.Abstractions`.

## Layout

- `Infrastructure.Data.Dapper/`: the library (`UnitOfWork`, `BaseRepository<TEntity>`, `Repository<TEntity>`).
- `Infrastructure.Data.Dapper.UnitTests/`: unit tests (NSubstitute).
- `Infrastructure.Data.Dapper.IntegrationTests/`: integration tests on in-memory SQLite. No external service.
- `README.md` is also the NuGet package README. Every link in it is absolute.

## Build and test

```bash
dotnet build    # must give 0 warnings
dotnet test
```

## Public API and breaking changes

The major version follows the .NET version (8.x → net8.0, 10.x → net10.0). Minor and patch versions follow
Semantic Versioning: they never break the public API. Breaking changes only ship in a major version, are listed
under "Breaking changes" in the CHANGELOG, and come with migration notes. Members are marked `[Obsolete]` for at
least one minor version before they are removed.

`EnablePackageValidation` is on and `PackageValidationBaselineVersion` is 10.1.0: `dotnet pack` fails on a breaking
change. After each release, set the baseline to the new published version of the current major. Do not set a baseline
from another major.

## Conventions

- Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`, `chore:`, `ci:`). Put the issue number in the PR title.
- Work on a branch and open a PR against `master`. Merge with a merge commit.
- Add every change to `[Unreleased]` in `CHANGELOG.md` in the same PR.
- Everything is in English: code, comments, commits, issues, docs.
- Write XML docs on every public member.

## Workflows and the lockfile

After any change to `uses:` in `.github/workflows`, regenerate `actions.lock` with `gh actions-lock` and run
`gh actions-lock --verify`.

## Release

A tag `vX.Y.Z` on `master` runs the publish workflow (NuGet Trusted Publishing). The tag must equal `<Version>`
in the library csproj. Do not tag or publish unless the maintainer asks.
