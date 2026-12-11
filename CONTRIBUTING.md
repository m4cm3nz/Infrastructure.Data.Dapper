# Contributing

Thank you for your interest in contributing to **Infrastructure.Data.Dapper**.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Any editor — Visual Studio, Rider, or VS Code with the C# extension

## Setting up

```bash
git clone https://github.com/m4cm3nz/Infrastructure.Data.Dapper.git
cd Infrastructure.Data.Dapper
dotnet build
dotnet test
```

All tests run without any external dependency — unit tests use NSubstitute mocks and
integration tests use SQLite in-memory databases, so `dotnet test` always passes locally.

## How to contribute

### Reporting a bug

Open an issue using the **Bug report** template. Include a minimal reproduction snippet.

### Proposing a feature

Open an issue using the **Feature request** template **before writing any code**, so the
design can be discussed first.

### Submitting a pull request

1. Fork the repository and create a branch from `master`.
2. Make your changes following the conventions below.
3. Run `dotnet build` and `dotnet test` — both must pass with zero warnings.
4. Open a PR against `master` using the provided template.

---

## Conventions

### Testing

- Every public behavior must have at least one test.
- Unit tests (`Infrastructure.Data.Dapper.UnitTests`) must not depend on a live database —
  mock or override the protected members exposed by the repository base class.
- Integration tests (`Infrastructure.Data.Dapper.IntegrationTests`) use SQLite in-memory
  and require no external infrastructure.
- Use NUnit 5. Follow the naming pattern in existing test files. Each test runs on a new fixture instance and tests run in parallel (`AssemblyConfig.cs` in each test project); `ConventionTests.cs` fails if someone turns this off. Do not share mutable state between tests. These rules come from the shared test standard of the `Infrastructure.Data.*` and `Person.Model.*` repositories.
- Run `dotnet test` before every PR. A bug fix needs a test that fails without the fix.

`dotnet pack` runs package validation against the last published version (`PackageValidationBaselineVersion` in the
library csproj, now 10.1.0) and fails on a breaking change. Run `dotnet pack` locally before a PR that changes the
public API.

### Commit messages

Use the conventional commits format:

```
feat: add async Begin overload
fix: handle broken connection state in GetOpenedConnectionAsync
docs: update README with custom repository example
chore: bump version to 10.1.0
perf: cache connection state check
```

Put the issue number in the PR title, for example `feat: add async Begin overload (#42)`.

### Breaking changes

- A breaking change to the public API ships only in a major version. The major version follows .NET.
- Mark a member `[Obsolete]` for at least one minor version before you remove it.
- List the change under `### Breaking changes` in the [CHANGELOG](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/CHANGELOG.md) and add migration notes to the README.
- Package validation (`EnablePackageValidation`) fails `dotnet pack` on an accidental break.

### Comments

Write no comments unless the *why* is non-obvious — a hidden constraint, an ADO.NET edge
case, or a workaround for a specific bug. Do not describe what the code does.

---

## Branch and release model

- `master` is the stable branch. All PRs target `master`.
- Versions follow [Semantic Versioning](https://semver.org). Breaking changes increment the major version.
- Merge PRs with a merge commit. Do not squash.
- Add your change to `[Unreleased]` in the CHANGELOG in the same PR.
- A NuGet package is published when a `vX.Y.Z` tag is pushed to `master`. The tag must equal the `<Version>` in the csproj. The publish workflow uses NuGet Trusted Publishing.
