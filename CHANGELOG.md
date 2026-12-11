# Changelog

All notable changes to this project are documented in this file. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed
- Package validation baseline set to 10.1.0 (`PackageValidationBaselineVersion`): `dotnet pack` now fails on any breaking change to the public API. The temporary API check against 8.0.0 (`eng/check-api-compat.sh`, `.config/dotnet-tools.json`, CI step) is removed. No public API or behavior change.

## [10.1.0] - 2026-12-11

First `net10.0` version on nuget.org. Versions 10.0.0 and 10.0.1 were never published to nuget.org (10.0.0 was tagged, but its publish run failed; 10.0.1 was never tagged). 10.1.0 includes everything listed under [10.0.1] and [10.0.0] below, plus the changes below. To move from the dynamic API to the typed-key API, see [Migrating to the typed-key API](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/README.md#migrating-to-the-typed-key-api).

### Added
- Typed-key API: `Repository<TEntity, TKey>` and `BaseRepository<TEntity, TKey>`, implementing `IRepository<TEntity, TKey>` from `Infrastructure.Data.Abstractions` 10.1.0. The key is `int`, `long`, `Guid` or `string`. `Add` returns the key (generated for `[Key]`, set by the caller for `[ExplicitKey]`).
- CI check of the public API against the published 8.0.0 package (`eng/check-api-compat.sh`, Microsoft ApiCompat tool pinned in `.config/dotnet-tools.json`, package verified by SHA-512). The `build-and-test` job fails on any break. Temporary: remove it after 10.1.0 is published and set `PackageValidationBaselineVersion` to 10.1.0.
- `CLAUDE.md`: guide for coding agents working in this repository.
- README sections: Quick start, Usage, Compatibility and versioning, Migration (8.x to 10.x), Building and testing. Badges and all links are absolute, because the README is also the NuGet package README.

### Deprecated
- `Repository<TEntity>` and `BaseRepository<TEntity>` (dynamic keys) are marked `[Obsolete]`. Use `Repository<TEntity, TKey>` and `BaseRepository<TEntity, TKey>`. Behavior is unchanged: existing code compiles with warning CS0618.

### Changed
- `Infrastructure.Data.Abstractions` 8.0.0 to 10.1.0 (no breaking change; checked with ApiCompat).
- Tests: both test projects (`UnitTests`, `IntegrationTests`) migrated from xunit v2 to NUnit 5 with per-test instances and parallel execution (`AssemblyConfig.cs`, `ConventionTests.cs`). All test cases kept. Test packages updated (NSubstitute 6, `coverlet.collector`, `Microsoft.NET.Test.Sdk`). No library change.
- `CODE_OF_CONDUCT.md`, issue templates and pull request template now match the shared standard of the `Infrastructure.Data.*` and `Person.Model.*` repositories.
- `CONTRIBUTING.md` follows the shared skeleton.
- Package metadata: `PackageId` and `Title` set explicitly. `GeneratePackageOnBuild` removed: the publish workflow runs `dotnet pack` explicitly. No public API or behavior change.
- `Dapper` 2.1.79 to 2.1.100. `Dapper.Contrib` (2.0.78) was already the latest. No public API or behavior change.

### Documentation
- README section "Migrating to the typed-key API".
- `CONTRIBUTING.md` names NUnit 5 and the shared test standard.
- CHANGELOG history corrected against nuget.org: the 5.0.0 entry is 2.0.0, and the dates of 2.0.0, 6.0.0 and 8.0.0 are the real publish dates. Version 1.0.1 added.

## [10.0.1] - 2026-12-10

> Never published to nuget.org and never tagged. These changes ship in 10.1.0.

Version 10.0.0 was tagged (`v10.0.0`) but never published to nuget.org: the publish run of 2026-07-03 failed at the NuGet login step. 10.0.1 contains all the changes listed under 10.0.0, plus the changes below. No public API or behavior change from 10.0.0.

### Added
- `LICENSE` file (MIT). The package already declared `PackageLicenseExpression` MIT; GitHub now detects the license too.
- `.github/dependabot.yml`: weekly NuGet and GitHub Actions updates, minor and patch grouped. Major updates of `Microsoft.*`, `System.*` and `Infrastructure.Data.*` packages are ignored, because the major version follows .NET.
- `.editorconfig`, shared by the `Infrastructure.Data.*` and `Person.Model.*` repositories. Style rules are suggestions only.
- Package validation (`EnablePackageValidation`) in the library project. The baseline version is added after the first 10.x is on nuget.org; from then on, `dotnet pack` fails on an accidental breaking change in a minor or patch release.

### Changed
- Package metadata: `NeutralLanguage` set to `en`. The library has no resources, so this has no runtime effect.
- CI and publish workflows: `actions/checkout@v7.0.1` and `actions/setup-dotnet@v6.1.0` (were `v4`), .NET `10.0.x`.
- Publish workflow: fails when the tag is not `v` + the csproj `<Version>`.

### Fixed
- Package readme: `PackageReadmeFile` and the packed file now use `README.md`, the real file name. The package entry was `readme.md`.

### Security
- GitHub Actions lockfile (`.github/workflows/actions.lock`, generated by `gh actions-lock`): every action is pinned to an exact commit and repository identity.
- `verify-lockfile.yml` workflow: on push and pull request to `master`, it fails when the workflows and the lockfile disagree.
- Least-privilege workflows: top-level `permissions: contents: read` in every workflow (publish adds only `id-token: write` at job level), `persist-credentials: false` on every checkout, and the short-lived NuGet API key goes through `env:` instead of a `${{ }}` expression inside `run:`.
- Test projects: `Microsoft.Data.Sqlite` updated from `10.0.9` to `10.0.16`. It brings `SQLitePCLRaw.lib.e_sqlite3` `2.1.14` and removes the vulnerable `2.1.11` ([GHSA-2m69-gcr7-jv3q](https://github.com/advisories/GHSA-2m69-gcr7-jv3q), CVE-2025-6965, high). The library package never shipped this dependency; only the tests used it.

## [10.0.0] - 2026-07-02

> Tagged as `v10.0.0` but never published to nuget.org. These changes ship in 10.1.0.

### Breaking changes
- `BaseRepository<TEntity>` constructor parameter changed from `IUnitOfWork` field assignment to primary constructor — subclasses using `_unitOfWork` directly should switch to the `UnitOfWork` property. The `_unitOfWork` field is kept as `[Obsolete]` for this transition.
- `UnitOfWork` constructor now requires `DbConnection` instead of `IDbConnection`. Replace `new UnitOfWork(connection)` where `connection` is typed as `IDbConnection` with a concrete `DbConnection` subclass (e.g. `SqlConnection`, `NpgsqlConnection`).
- `UnitOfWork.Commit()` and `UnitOfWork.Rollback()` now throw `InvalidOperationException` when called without an active transaction (previously undefined behavior).

### Added
- `Infrastructure.Data.Dapper.UnitTests` project with 22 unit tests covering `UnitOfWork` and `BaseRepository` guard clauses and behavioral contracts.
- `Infrastructure.Data.Dapper.IntegrationTests` project with 14 integration tests covering full CRUD cycle, transaction commit/rollback, and multi-key identity support — all running against SQLite in-memory (no external database required).
- XML documentation on all public and protected members.
- `UnitOfWork.Id` property — unique `Guid` per instance, useful for correlation in logs and diagnostics.
- CI workflow (`.github/workflows/ci.yml`) — build and test on every push and pull request to `master`.
- Publish workflow (`.github/workflows/publish.yml`) — packs and publishes the NuGet package automatically when a `v*.*.*` tag is pushed to `master`.
- Community health files: issue templates (bug report, feature request), pull request template, `CONTRIBUTING.md` and `CODE_OF_CONDUCT.md`.

### Changed
- Target framework updated from `net8.0` to `net10.0`.
- `BaseRepository<TEntity>` rewritten with primary constructor syntax. The `_unitOfWork` field is now marked `[Obsolete]` for source compatibility; use the `UnitOfWork` property instead. The field will be removed in the next major version.
- `UnitOfWork` now accepts `DbConnection` (instead of `IDbConnection`) so async open/close APIs (`OpenAsync`, `CloseAsync`) are available.
- `UnitOfWork.Begin()` is now idempotent — calling it when a transaction is already active is a no-op (the existing transaction is reused). Previously this would have started a second transaction or thrown, depending on the provider.
- `GetByID` no longer casts the identity parameter to `(int)` — any key type supported by Dapper.Contrib (int, long, Guid, string) is passed through as-is.
- Guard clauses migrated to `ArgumentNullException.ThrowIfNull` and `ObjectDisposedException.ThrowIf` (.NET 6+ APIs).
- Nullable reference types enabled across the library.
- `AnalysisLevel` set to `latest-recommended` — 0 warnings, 0 errors with production analyzers.
- Packages updated: Dapper `2.1.79`, Dapper.Contrib `2.0.78`.

### Fixed
- `UnitOfWork.Dispose()` called twice no longer throws.
- `UnitOfWork.Dispose()` with an active transaction no longer throws — the transaction is disposed cleanly before the connection.
- `UnitOfWork.GetOpenedConnectionAsync()` now reopens broken connections instead of returning them in a broken state.

## [8.0.0] - 2024-01-29

### Changed
- Target framework updated to `net8.0`.
- Dependencies updated to .NET 8 compatible versions.

## [6.0.0] - 2022-01-25

### Changed
- Target framework updated to `net6.0`.

## [2.0.0] - 2021-10-25

### Changed
- Target framework updated to `net5.0`.

## [1.0.1] - 2021-01-21

First package with a published date on nuget.org. Version 1.0.0 is also on nuget.org, but with a placeholder date (1900-01-01).
