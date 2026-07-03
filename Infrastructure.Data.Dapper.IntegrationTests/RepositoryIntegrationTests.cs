using Dapper.Contrib.Extensions;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Data.Dapper.IntegrationTests
{
    [Table("People")]
    public class Person
    {
        [Key]
        public int Id { get; set; }
        public string? Name { get; set; }
        public int Age { get; set; }
    }

    public sealed class RepositoryIntegrationTests : IDisposable
    {
        private readonly UnitOfWork _unitOfWork;
        private readonly Repository<Person> _repository;

        public RepositoryIntegrationTests()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    CREATE TABLE People (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        Age INTEGER NOT NULL
                    );
                    """;
                command.ExecuteNonQuery();
            }

            _unitOfWork = new UnitOfWork(connection);
            _repository = new Repository<Person>(_unitOfWork);
        }

        public void Dispose() => _unitOfWork.Dispose();

        private Task<dynamic> AddPerson(string name, int age) =>
            _repository.Add(new Person { Name = name, Age = age });

        [Fact]
        public async Task Add_ReturnsGeneratedId()
        {
            var id = await AddPerson("Ada Lovelace", 36);

            Assert.True((int)id > 0);
        }

        [Fact]
        public async Task GetByID_ExistingId_ReturnsEntity()
        {
            var id = await AddPerson("Grace Hopper", 85);

            var person = await _repository.GetByID((int)id);

            Assert.NotNull(person);
            Assert.Equal("Grace Hopper", person.Name);
            Assert.Equal(85, person.Age);
        }

        [Fact]
        public async Task GetByID_MissingId_ReturnsNull()
        {
            var person = await _repository.GetByID(999);

            Assert.Null(person);
        }

        [Fact]
        public async Task GetByID_LongIdentity_IsSupported()
        {
            var id = await AddPerson("Alan Turing", 41);

            var person = await _repository.GetByID((long)(int)id);

            Assert.NotNull(person);
            Assert.Equal("Alan Turing", person.Name);
        }

        [Fact]
        public async Task GetAll_ReturnsAllEntities()
        {
            await AddPerson("Ada Lovelace", 36);
            await AddPerson("Grace Hopper", 85);

            var people = await _repository.GetAll();

            Assert.Equal(2, people.Count());
        }

        [Fact]
        public async Task GetAll_WithPredicate_FiltersResults()
        {
            await AddPerson("Ada Lovelace", 36);
            await AddPerson("Grace Hopper", 85);

            var people = await _repository.GetAll(person => person.Age > 50);

            var single = Assert.Single(people);
            Assert.Equal("Grace Hopper", single.Name);
        }

        [Fact]
        public async Task Update_PersistsChanges()
        {
            var id = (int)await AddPerson("Ada", 30);
            var person = await _repository.GetByID(id);
            person.Name = "Ada Lovelace";
            person.Age = 36;

            await _repository.Update(person, id);

            var updated = await _repository.GetByID(id);
            Assert.Equal("Ada Lovelace", updated.Name);
            Assert.Equal(36, updated.Age);
        }

        [Fact]
        public async Task DeleteBy_Entity_RemovesIt()
        {
            var id = (int)await AddPerson("Ada Lovelace", 36);
            var person = await _repository.GetByID(id);

            await _repository.DeleteBy(person);

            Assert.Null(await _repository.GetByID(id));
        }

        [Fact]
        public async Task DeleteBy_Id_RemovesIt()
        {
            var id = (int)await AddPerson("Ada Lovelace", 36);

            await _repository.DeleteBy(id);

            Assert.Null(await _repository.GetByID(id));
        }

        [Fact]
        public async Task DeleteBy_MissingId_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _repository.DeleteBy(999));
        }

        [Fact]
        public async Task FindByID_ReflectsExistence()
        {
            var id = (int)await AddPerson("Ada Lovelace", 36);

            Assert.True(await _repository.FindByID(id));
            Assert.False(await _repository.FindByID(999));
        }

        [Fact]
        public async Task Commit_PersistsChangesMadeInTransaction()
        {
            _unitOfWork.Begin();
            var id = (int)await AddPerson("Ada Lovelace", 36);
            _unitOfWork.Commit();

            Assert.NotNull(await _repository.GetByID(id));
        }

        [Fact]
        public async Task Rollback_DiscardsChangesMadeInTransaction()
        {
            _unitOfWork.Begin();
            var id = (int)await AddPerson("Ada Lovelace", 36);
            _unitOfWork.Rollback();

            Assert.Null(await _repository.GetByID(id));
        }

        [Fact]
        public async Task Rollback_DiscardsUpdateMadeInTransaction()
        {
            var id = (int)await AddPerson("Ada", 30);

            _unitOfWork.Begin();
            var person = await _repository.GetByID(id);
            person.Name = "Renamed";
            await _repository.Update(person, id);
            _unitOfWork.Rollback();

            var current = await _repository.GetByID(id);
            Assert.Equal("Ada", current.Name);
        }
    }
}
