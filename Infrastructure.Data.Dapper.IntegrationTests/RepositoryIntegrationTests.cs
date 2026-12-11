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

        [Test]
        public async Task Add_ReturnsGeneratedId()
        {
            var id = await AddPerson("Ada Lovelace", 36);

            Assert.That((int)id > 0, Is.True);
        }

        [Test]
        public async Task GetByID_ExistingId_ReturnsEntity()
        {
            var id = await AddPerson("Grace Hopper", 85);

            var person = await _repository.GetByID((int)id);

            Assert.That(person, Is.Not.Null);
            Assert.That(person.Name, Is.EqualTo("Grace Hopper"));
            Assert.That(person.Age, Is.EqualTo(85));
        }

        [Test]
        public async Task GetByID_MissingId_ReturnsNull()
        {
            var person = await _repository.GetByID(999);

            Assert.That(person, Is.Null);
        }

        [Test]
        public async Task GetByID_LongIdentity_IsSupported()
        {
            var id = await AddPerson("Alan Turing", 41);

            var person = await _repository.GetByID((long)(int)id);

            Assert.That(person, Is.Not.Null);
            Assert.That(person.Name, Is.EqualTo("Alan Turing"));
        }

        [Test]
        public async Task GetAll_ReturnsAllEntities()
        {
            await AddPerson("Ada Lovelace", 36);
            await AddPerson("Grace Hopper", 85);

            var people = await _repository.GetAll();

            Assert.That(people.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task GetAll_WithPredicate_FiltersResults()
        {
            await AddPerson("Ada Lovelace", 36);
            await AddPerson("Grace Hopper", 85);

            var people = await _repository.GetAll(person => person.Age > 50);

            Assert.That(people, Has.Exactly(1).Items);
            var single = people.Single();
            Assert.That(single.Name, Is.EqualTo("Grace Hopper"));
        }

        [Test]
        public async Task Update_PersistsChanges()
        {
            var id = (int)await AddPerson("Ada", 30);
            var person = await _repository.GetByID(id);
            person.Name = "Ada Lovelace";
            person.Age = 36;

            await _repository.Update(person, id);

            var updated = await _repository.GetByID(id);
            Assert.That(updated.Name, Is.EqualTo("Ada Lovelace"));
            Assert.That(updated.Age, Is.EqualTo(36));
        }

        [Test]
        public async Task DeleteBy_Entity_RemovesIt()
        {
            var id = (int)await AddPerson("Ada Lovelace", 36);
            var person = await _repository.GetByID(id);

            await _repository.DeleteBy(person);

            Assert.That(await _repository.GetByID(id), Is.Null);
        }

        [Test]
        public async Task DeleteBy_Id_RemovesIt()
        {
            var id = (int)await AddPerson("Ada Lovelace", 36);

            await _repository.DeleteBy(id);

            Assert.That(await _repository.GetByID(id), Is.Null);
        }

        [Test]
        public async Task DeleteBy_MissingId_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _repository.DeleteBy(999));
        }

        [Test]
        public async Task FindByID_ReflectsExistence()
        {
            var id = (int)await AddPerson("Ada Lovelace", 36);

            Assert.That(await _repository.FindByID(id), Is.True);
            Assert.That(await _repository.FindByID(999), Is.False);
        }

        [Test]
        public async Task Commit_PersistsChangesMadeInTransaction()
        {
            _unitOfWork.Begin();
            var id = (int)await AddPerson("Ada Lovelace", 36);
            _unitOfWork.Commit();

            Assert.That(await _repository.GetByID(id), Is.Not.Null);
        }

        [Test]
        public async Task Rollback_DiscardsChangesMadeInTransaction()
        {
            _unitOfWork.Begin();
            var id = (int)await AddPerson("Ada Lovelace", 36);
            _unitOfWork.Rollback();

            Assert.That(await _repository.GetByID(id), Is.Null);
        }

        [Test]
        public async Task Rollback_DiscardsUpdateMadeInTransaction()
        {
            var id = (int)await AddPerson("Ada", 30);

            _unitOfWork.Begin();
            var person = await _repository.GetByID(id);
            person.Name = "Renamed";
            await _repository.Update(person, id);
            _unitOfWork.Rollback();

            var current = await _repository.GetByID(id);
            Assert.That(current.Name, Is.EqualTo("Ada"));
        }
    }
}
