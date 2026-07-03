# Infrastructure.Data.Dapper

A .NET 10.0 Repository and UnitOfWork implementation over [Dapper.Contrib](https://www.nuget.org/packages/Dapper.Contrib).

[![NuGet](https://img.shields.io/nuget/v/Infrastructure.Data.Dapper.svg)](https://www.nuget.org/packages/Infrastructure.Data.Dapper)

## Installation

```shell
dotnet add package Infrastructure.Data.Dapper
```

## Usage

Map your entity with Dapper.Contrib attributes:

```csharp
using Dapper.Contrib.Extensions;

[Table("People")]
public class Person
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; }
    public int Age { get; set; }
}
```

Create a `UnitOfWork` over any `DbConnection` and use the generic `Repository<T>`:

```csharp
using Infrastructure.Data.Dapper;

using var unitOfWork = new UnitOfWork(new SqlConnection(connectionString));
var repository = new Repository<Person>(unitOfWork);

var id = await repository.Add(new Person { Name = "Ada Lovelace", Age = 36 });
var person = await repository.GetByID(id);
var all = await repository.GetAll();
await repository.Update(person, id);
await repository.DeleteBy(person);
```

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

### Custom repositories

Inherit from `BaseRepository<T>` to add entity-specific queries:

```csharp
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

## Building and testing

```shell
dotnet build
dotnet test
```

The test suite includes unit tests and SQLite in-memory integration tests
covering CRUD operations and transaction commit/rollback behavior.

## License

[MIT](https://opensource.org/licenses/MIT)
