namespace Infrastructure.Data.Dapper.IntegrationTests
{
    /// <summary>
    /// Proves that code written against the dynamic API of 10.0.x still compiles (CS0618 is suppressed in
    /// this project) and behaves the same next to the typed API.
    /// </summary>
    public sealed class DynamicApiCompatibilityTests
    {
        [Test]
        public async Task DynamicAndTypedRepositories_ShareTheSameTable()
        {
            using var unitOfWork = new UnitOfWork(new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:"));
            var connection = await unitOfWork.GetOpenedConnectionAsync();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "CREATE TABLE People (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Age INTEGER NOT NULL)";
                command.ExecuteNonQuery();
            }

            var dynamicRepository = new Repository<Person>(unitOfWork);
            var typedRepository = new Repository<Person, int>(unitOfWork);

            var id = await dynamicRepository.Add(new Person { Name = "Old API", Age = 1 });
            int typedId = await typedRepository.Add(new Person { Name = "New API", Age = 2 });

            Assert.That((int)id, Is.EqualTo(1));
            Assert.That(typedId, Is.EqualTo(2));
            Assert.That((await typedRepository.GetByID((int)id)).Name, Is.EqualTo("Old API"));
            Assert.That((await dynamicRepository.GetByID(typedId)).Name, Is.EqualTo("New API"));
        }
    }
}
