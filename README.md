# Infrastructure.Data.Dapper

[![CI](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/actions/workflows/ci.yml/badge.svg)](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/actions/workflows/ci.yml) [![NuGet](https://img.shields.io/nuget/v/Infrastructure.Data.Dapper)](https://www.nuget.org/packages/Infrastructure.Data.Dapper) [![NuGet downloads](https://img.shields.io/nuget/dt/Infrastructure.Data.Dapper)](https://www.nuget.org/packages/Infrastructure.Data.Dapper) [![License](https://img.shields.io/github/license/m4cm3nz/Infrastructure.Data.Dapper)](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/LICENSE)

A Repository and Unit of Work implementation over [Dapper.Contrib](https://www.nuget.org/packages/Dapper.Contrib) for .NET 10 (`net10.0`).
It implements the `IRepository<TEntity, TKey>` and `IUnitOfWork` interfaces of
[Infrastructure.Data.Abstractions](https://www.nuget.org/packages/Infrastructure.Data.Abstractions) and works with
any ADO.NET `DbConnection` that Dapper.Contrib supports, such as SQL Server, PostgreSQL, MySQL or SQLite.

## Installation

```shell
dotnet add package Infrastructure.Data.Dapper
```

Also add the ADO.NET provider of your database, for example `Microsoft.Data.SqlClient` (SQL Server),
`Npgsql` (PostgreSQL) or `Microsoft.Data.Sqlite` (SQLite).

## Quick start

This program uses an in-memory SQLite database, so it runs without a database server
(`dotnet add package Microsoft.Data.Sqlite`):

```csharp
using Dapper;
using Dapper.Contrib.Extensions;
using Infrastructure.Data.Dapper;
using Microsoft.Data.Sqlite;

using var unitOfWork = new UnitOfWork(new SqliteConnection("Data Source=:memory:"));

// An in-memory database exists while its connection is open. The unit of work keeps the connection open.
var connection = await unitOfWork.GetOpenedConnectionAsync();
await connection.ExecuteAsync(
    "CREATE TABLE People (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Age INTEGER NOT NULL)");

var repository = new Repository<Person>(unitOfWork);

var id = await repository.Add(new Person { Name = "Ada Lovelace", Age = 36 });
Person person = await repository.GetByID(id);

Console.WriteLine($"{person.Id}: {person.Name}, {person.Age}"); // 1: Ada Lovelace, 36

[Table("People")]
public class Person
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Age { get; set; }
}
```

## Usage

### Mapping entities

Map your entity with Dapper.Contrib attributes:

```csharp
using Dapper.Contrib.Extensions;

[Table("People")]
public class Person
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Age { get; set; }
}
```

- `[Table("People")]` sets the table name. Without it, Dapper.Contrib uses the class name plus `s` (`Persons`).
- `[Key]` marks a key that the database generates (identity or autoincrement). A property named `Id` is a key by
  convention.
- `[ExplicitKey]` marks a key that your code sets, for example a `Guid` or a `string`.

See [Dapper.Contrib](https://github.com/DapperLib/Dapper.Contrib) for all the attributes.

### Repository operations

This section shows the deprecated dynamic API. See [Typed-key API](#typed-key-api) below for the replacement.

Create a `UnitOfWork` over any `DbConnection` and use the generic `Repository<T>`:

```csharp
using Infrastructure.Data.Dapper;
using Microsoft.Data.SqlClient;

using var unitOfWork = new UnitOfWork(new SqlConnection(connectionString));
var repository = new Repository<Person>(unitOfWork);

var id = await repository.Add(new Person { Name = "Ada Lovelace", Age = 36 });
var person = await repository.GetByID(id);
var all = await repository.GetAll();
await repository.Update(person, id);
await repository.DeleteBy(person);
```

The `UnitOfWork` owns the connection: `Dispose()` disposes the active transaction (if any) and the connection.
Repositories open the connection when they need it.

| Member | Returns | Behavior |
|---|---|---|
| `Add(entity)` | `Task<dynamic>` | Inserts the entity. For a `[Key]` property, returns the generated key. |
| `GetByID(id)` | `Task<TEntity>` | Returns the entity with this key, or `null`. The key can be any type that Dapper.Contrib supports (`int`, `long`, `Guid`, `string`). |
| `FindByID(id)` | `Task<bool>` | Returns `true` when an entity with this key exists. |
| `GetAll()` | `Task<IEnumerable<TEntity>>` | Returns all the rows of the table. |
| `GetAll(predicate)` | `Task<IEnumerable<TEntity>>` | Loads all the rows of the table, then filters them in memory (see the note below). |
| `Update(entity, id)` | `Task` | Updates the row of the entity. The entity's own key selects the row; `id` is not used, it is part of the `IRepository<TEntity>` contract. |
| `DeleteBy(entity)` | `Task` | Deletes the row of the entity. |
| `DeleteBy(id)` | `Task` | Loads the entity with this key and deletes it. Throws `ArgumentNullException` when no entity has this key. |

### Typed-key API

`Repository<TEntity, TKey>` and `BaseRepository<TEntity, TKey>` implement `IRepository<TEntity, TKey>`. The key
type is `int`, `long`, `Guid` or `string`, and `Add`, `GetByID`, `FindByID`, `Update` and `DeleteBy(id)` use it
instead of `dynamic`:

```csharp
var repository = new Repository<Person, int>(unitOfWork);

int id = await repository.Add(new Person { Name = "Ada Lovelace", Age = 36 });
Person? person = await repository.GetByID(id);
await repository.Update(person!, id);
await repository.DeleteBy(id);
```

`Add` returns the key. For a `[Key]` property, this is the key that the database generates. For an `[ExplicitKey]`
property, it is the key that your code set. The entity must have exactly one key property (`[Key]`, `[ExplicitKey]`
or a property named `Id`).

The dynamic API (`Repository<TEntity>` and `BaseRepository<TEntity>`, with `dynamic` keys) is deprecated. It is
marked `[Obsolete]`: your code still compiles, with warning CS0618, and behaves the same. Use the typed classes
for new code.

### Transactions

The `UnitOfWork` shares a single connection and transaction across all
repositories created from it:

```csharp
unitOfWork.Begin();
try
{
    await personRepository.Add(person);
    await orderRepository.Add(order);
    unitOfWork.Commit();
}
catch
{
    unitOfWork.Rollback();
    throw;
}
```

- `Begin()` opens the connection if it is closed and starts a transaction. If a transaction is already active,
  `Begin()` does nothing and the next operations join that transaction.
- `Commit()` and `Rollback()` throw `InvalidOperationException` when no transaction is active.
- After `Commit()` or `Rollback()`, `Transaction` is `null` again.

### Custom repositories

Inherit from `BaseRepository<T>` to add entity-specific queries:

```csharp
using Dapper;
using Infrastructure.Data.Abstractions;
using Infrastructure.Data.Dapper;

public class PersonRepository(IUnitOfWork unitOfWork) : BaseRepository<Person>(unitOfWork)
{
    public async Task<IEnumerable<Person>> GetAdults()
    {
        var connection = await UnitOfWork.GetOpenedConnectionAsync();
        return await connection.QueryAsync<Person>(
            "SELECT * FROM People WHERE Age >= 18", transaction: UnitOfWork.Transaction);
    }
}
```

> **Note:** `GetAll(predicate)` loads the whole table and filters in memory,
> since Dapper.Contrib does not translate expressions to SQL. For large tables
> prefer a dedicated SQL query as shown above.

## Compatibility and versioning

| Package version | Target framework | Status |
|---|---|---|
| 10.x | net10.0 | Supported (first on nuget.org: 10.1.0) |
| 8.x | net8.0 | Not supported (.NET 8 support ended on 2026-11-10) |
| 6.x | net6.0 | Not supported |
| 2.x | net5.0 | Not supported |
| 1.x | netcoreapp3.1 | Not supported |

Versions 10.0.0 and 10.0.1 were never published to nuget.org. 10.1.0 is the first 10.x package.

The major version follows the .NET version (8.x → net8.0, 10.x → net10.0). Minor and patch versions follow
Semantic Versioning: they never break the public API. Breaking changes only ship in a major version, are listed
under "Breaking changes" in the [CHANGELOG](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/CHANGELOG.md), and come with migration notes. Members are marked
`[Obsolete]` for at least one minor version before they are removed.

## Migrating to the typed-key API

Since 10.1.0, `Repository<TEntity>` and `BaseRepository<TEntity>` (with `dynamic` keys) are marked `[Obsolete]`.
Your code still compiles and behaves the same, with warning CS0618.

### Timeline

| Version | What happens |
|---|---|
| 10.1.0 | The dynamic API is deprecated. The compiler shows warnings. Nothing breaks. |
| 11.0.0 or later | The dynamic API can be removed. Removal will not happen before 11.0.0. There is no fixed removal version yet. |

### What to replace

| Obsolete | Replacement |
|---|---|
| `Repository<TEntity>` | `Repository<TEntity, TKey>` |
| `BaseRepository<TEntity>` | `BaseRepository<TEntity, TKey>` |
| `IRepository<TEntity>` (in DI registrations and constructor parameters) | `IRepository<TEntity, TKey>` |
| `Add(entity)` returning `dynamic` | `Add(entity)` returning `TKey` |
| `GetByID(dynamic id)`, `FindByID(dynamic id)`, `DeleteBy(dynamic id)` | The same methods, with `TKey id` |
| `Update(entity, dynamic id)` | `Update(entity, TKey id)` |

### Choose `TKey`

Use the type of the key property of the entity: `int` or `long` for a `[Key]` identity column, `Guid` or `string` for an
`[ExplicitKey]` property. The entity must have exactly one key property.

```csharp
// before
public class PersonRepository(IUnitOfWork unitOfWork) : BaseRepository<Person>(unitOfWork) { }

// after: Person.Id is an int
public class PersonRepository(IUnitOfWork unitOfWork) : BaseRepository<Person, int>(unitOfWork) { }
```

### Subclasses that override `dynamic` members

Change the type of the parameters and of the return value in the `override`:

```csharp
// before
public override async Task<dynamic> Add(Person entity) { /* ... */ }
public override async Task<Person> GetByID(dynamic id) { /* ... */ }

// after
public override async Task<int> Add(Person entity) { /* ... */ }
public override async Task<Person> GetByID(int id) { /* ... */ }
```

### DI registrations

```csharp
// before
services.AddScoped<IRepository<Person>, PersonRepository>();

// after
services.AddScoped<IRepository<Person, int>, PersonRepository>();
```

Change every constructor parameter and field of type `IRepository<Person>` to `IRepository<Person, int>` too.

## Migration

### From 8.x to 10.x

These are the breaking changes and deprecations of 10.x. The
[CHANGELOG](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/CHANGELOG.md#1000---2026-07-02) has the full list.

1. **Target framework.** 10.x targets `net10.0` only. Move your project to `net10.0`, or stay on 8.x.
2. **`Commit()` and `Rollback()` without a transaction.** They now throw `InvalidOperationException` when no
   transaction is active (the behavior was undefined in 8.x). Call `Begin()` first.
3. **`BaseRepository<TEntity>._unitOfWork` is obsolete.** The field still works, but the compiler shows warning
   `CS0618`. In your subclasses, use the `UnitOfWork` property instead. The field will be removed in the next
   major version.

   ```csharp
   // 8.x
   var connection = await _unitOfWork.GetOpenedConnectionAsync();

   // 10.x
   var connection = await UnitOfWork.GetOpenedConnectionAsync();
   ```

The library now has nullable annotations: `UnitOfWork.Transaction` is `IDbTransaction?`. If your project enables
nullable reference types, you can get new nullable warnings.

These behavior changes need no code change: `Begin()` opens a closed connection and reuses an active
transaction, `GetByID` accepts `long`, `Guid` and `string` keys (8.x converted every key to `int`), and calling
`UnitOfWork.Dispose()` twice no longer throws.

## Building and testing

```shell
dotnet build
dotnet test
```

The tests need no database server. The tests use NUnit 5, run in parallel, and the unit tests use NSubstitute, and the integration tests use an in-memory
SQLite database to cover CRUD operations and transaction commit/rollback behavior.

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/CONTRIBUTING.md).

## License

MIT. See [LICENSE](https://github.com/m4cm3nz/Infrastructure.Data.Dapper/blob/master/LICENSE).
