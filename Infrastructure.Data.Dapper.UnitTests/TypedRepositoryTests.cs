using Dapper.Contrib.Extensions;
using Infrastructure.Data.Abstractions;
using NSubstitute;

namespace Infrastructure.Data.Dapper.UnitTests
{
    public class TypedRepositoryTests
    {
        public class Person
        {
            public int Id { get; set; }
            public string? Name { get; set; }
        }

        public class Tag
        {
            [ExplicitKey]
            public string Code { get; set; } = "";
        }

        public class NoKey
        {
            public string? Name { get; set; }
        }

        private sealed class StubRepository(IUnitOfWork unitOfWork, Person? result) :
            BaseRepository<Person, int>(unitOfWork)
        {
            public override Task<Person> GetByID(int identity) => Task.FromResult(result!);
        }

        private IUnitOfWork _unitOfWork = null!;

        [SetUp]
        public void SetUp() => _unitOfWork = Substitute.For<IUnitOfWork>();

        [TearDown]
        public void TearDown() => _unitOfWork.Dispose();

        [Test]
        public void Constructor_NullUnitOfWork_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new Repository<Person, int>(null!));
        }

        [Test]
        public async Task Add_NullEntity_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person, int>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.Add(null!));
        }

        [Test]
        public async Task Add_EntityWithoutKey_ThrowsInvalidOperationException()
        {
            var repository = new Repository<NoKey, int>(_unitOfWork);

            await Assert.ThrowsAsync<InvalidOperationException>(() => repository.Add(new NoKey()));
        }

        [Test]
        public async Task Update_NullEntity_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person, int>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.Update(null!, 1));
        }

        [Test]
        public async Task DeleteBy_NullEntity_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person, int>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.DeleteBy((Person)null!));
        }

        [Test]
        public async Task DeleteBy_MissingKey_ThrowsArgumentNullException()
        {
            var repository = new StubRepository(_unitOfWork, null);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.DeleteBy(1));
        }

        [Test]
        public async Task GetAll_NullPredicate_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person, int>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.GetAll(null!));
        }

        [Test]
        public async Task FindByID_ExistingEntity_ReturnsTrue()
        {
            var repository = new StubRepository(_unitOfWork, new Person { Id = 1 });

            Assert.That(await repository.FindByID(1), Is.True);
        }

        [Test]
        public async Task FindByID_MissingEntity_ReturnsFalse()
        {
            var repository = new StubRepository(_unitOfWork, null);

            Assert.That(await repository.FindByID(42), Is.False);
        }

        [Test]
        public void Repository_ImplementsTheTypedInterface()
        {
            Assert.That(new Repository<Tag, string>(_unitOfWork), Is.InstanceOf<IRepository<Tag, string>>());
        }
    }
}
