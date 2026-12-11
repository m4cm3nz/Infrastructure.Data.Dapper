using Dapper;
using Dapper.Contrib.Extensions;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Data.Dapper.IntegrationTests
{
    [Table("Tags")]
    public class Tag
    {
        [ExplicitKey]
        public string Code { get; set; } = "";
        public string Label { get; set; } = "";
    }

    [Table("Documents")]
    public class Document
    {
        [ExplicitKey]
        public Guid Id { get; set; }
        public string Title { get; set; } = "";
    }

    [Table("Events")]
    public class Event
    {
        [Key]
        public long Id { get; set; }
        public string Name { get; set; } = "";
    }

    // SQLite stores a Guid as TEXT, and Dapper needs a handler to read it back. This is a SQLite detail, not a library one.
    internal sealed class GuidTextHandler : SqlMapper.TypeHandler<Guid>
    {
        public override Guid Parse(object value) => Guid.Parse((string)value);

        public override void SetValue(System.Data.IDbDataParameter parameter, Guid value) =>
            parameter.Value = value.ToString();
    }

    public sealed class TypedRepositoryIntegrationTests : IDisposable
    {
        static TypedRepositoryIntegrationTests() => SqlMapper.AddTypeHandler(new GuidTextHandler());

        private readonly UnitOfWork _unitOfWork;
        private readonly Repository<Person, int> _people;
        private readonly Repository<Tag, string> _tags;
        private readonly Repository<Document, Guid> _documents;
        private readonly Repository<Event, long> _events;

        public TypedRepositoryIntegrationTests()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();
            connection.Execute("""
                CREATE TABLE People (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Age INTEGER NOT NULL);
                CREATE TABLE Tags (Code TEXT PRIMARY KEY, Label TEXT NOT NULL);
                CREATE TABLE Documents (Id TEXT PRIMARY KEY, Title TEXT NOT NULL);
                CREATE TABLE Events (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL);
                """);

            _unitOfWork = new UnitOfWork(connection);
            _people = new Repository<Person, int>(_unitOfWork);
            _tags = new Repository<Tag, string>(_unitOfWork);
            _documents = new Repository<Document, Guid>(_unitOfWork);
            _events = new Repository<Event, long>(_unitOfWork);
        }

        public void Dispose() => _unitOfWork.Dispose();

        // int key

        [Test]
        public async Task Add_IntKey_ReturnsGeneratedKeyAsInt()
        {
            int id = await _people.Add(new Person { Name = "Ada Lovelace", Age = 36 });

            Assert.That(id, Is.GreaterThan(0));
        }

        [Test]
        public async Task GetByID_IntKey_ReturnsEntity()
        {
            var id = await _people.Add(new Person { Name = "Grace Hopper", Age = 85 });

            var person = await _people.GetByID(id);

            Assert.That(person.Name, Is.EqualTo("Grace Hopper"));
            Assert.That(person.Age, Is.EqualTo(85));
        }

        [Test]
        public async Task GetByID_IntKey_MissingKey_ReturnsNull()
        {
            Assert.That(await _people.GetByID(999), Is.Null);
        }

        [Test]
        public async Task FindByID_IntKey_ReportsExistence()
        {
            var id = await _people.Add(new Person { Name = "Alan Turing", Age = 41 });

            Assert.That(await _people.FindByID(id), Is.True);
            Assert.That(await _people.FindByID(id + 100), Is.False);
        }

        [Test]
        public async Task Update_IntKey_PersistsChanges()
        {
            var id = await _people.Add(new Person { Name = "Edsger", Age = 30 });
            var person = await _people.GetByID(id);
            person.Age = 72;

            await _people.Update(person, id);

            Assert.That((await _people.GetByID(id)).Age, Is.EqualTo(72));
        }

        [Test]
        public async Task DeleteBy_IntKey_RemovesEntity()
        {
            var id = await _people.Add(new Person { Name = "Barbara Liskov", Age = 80 });

            await _people.DeleteBy(id);

            Assert.That(await _people.FindByID(id), Is.False);
        }

        [Test]
        public async Task DeleteBy_Entity_RemovesEntity()
        {
            var id = await _people.Add(new Person { Name = "Linus", Age = 55 });

            await _people.DeleteBy(await _people.GetByID(id));

            Assert.That(await _people.FindByID(id), Is.False);
        }

        [Test]
        public async Task DeleteBy_IntKey_MissingKey_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _people.DeleteBy(999));
        }

        [Test]
        public async Task GetAll_ReturnsAllAndFiltersByPredicate()
        {
            await _people.Add(new Person { Name = "Young", Age = 20 });
            await _people.Add(new Person { Name = "Old", Age = 70 });

            Assert.That(await _people.GetAll(), Has.Exactly(2).Items);
            Assert.That((await _people.GetAll(p => p.Age > 50)).Select(p => p.Name), Is.EqualTo(new[] { "Old" }));
        }

        // long key

        [Test]
        public async Task Add_LongKey_ReturnsGeneratedKeyAsLong()
        {
            long id = await _events.Add(new Event { Name = "Launch" });

            Assert.That(id, Is.GreaterThan(0));
            Assert.That((await _events.GetByID(id)).Name, Is.EqualTo("Launch"));
        }

        // string key

        [Test]
        public async Task Add_StringKey_ReturnsTheKeySetByTheCaller()
        {
            var key = await _tags.Add(new Tag { Code = "net", Label = ".NET" });

            Assert.That(key, Is.EqualTo("net"));
        }

        [Test]
        public async Task StringKey_RoundTrip()
        {
            await _tags.Add(new Tag { Code = "sql", Label = "SQL" });

            var tag = await _tags.GetByID("sql");
            tag.Label = "Structured Query Language";
            await _tags.Update(tag, "sql");

            Assert.That((await _tags.GetByID("sql")).Label, Is.EqualTo("Structured Query Language"));
            Assert.That(await _tags.FindByID("sql"), Is.True);

            await _tags.DeleteBy("sql");

            Assert.That(await _tags.FindByID("sql"), Is.False);
        }

        // Guid key

        [Test]
        public async Task GuidKey_RoundTrip()
        {
            var id = Guid.NewGuid();

            var key = await _documents.Add(new Document { Id = id, Title = "Spec" });
            var document = await _documents.GetByID(id);

            Assert.That(key, Is.EqualTo(id));
            Assert.That(document.Title, Is.EqualTo("Spec"));

            await _documents.DeleteBy(id);

            Assert.That(await _documents.FindByID(id), Is.False);
        }

        // transactions

        [Test]
        public async Task Rollback_UndoesTypedAdd()
        {
            _unitOfWork.Begin();
            var id = await _people.Add(new Person { Name = "Temp", Age = 1 });
            _unitOfWork.Rollback();

            Assert.That(await _people.FindByID(id), Is.False);
        }
    }
}
