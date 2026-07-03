using Infrastructure.Data.Abstractions;
using NSubstitute;

namespace Infrastructure.Data.Dapper.UnitTests
{
    public class RepositoryTests
    {
        public class Person
        {
            public int Id { get; set; }
            public string? Name { get; set; }
        }

        private sealed class StubRepository(IUnitOfWork unitOfWork, Person? result) :
            BaseRepository<Person>(unitOfWork)
        {
            public override Task<Person> GetByID(dynamic identity) =>
                Task.FromResult(result!);
        }

        private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

        [Fact]
        public void Constructor_NullUnitOfWork_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new Repository<Person>(null!));
        }

        [Fact]
        public async Task Add_NullEntity_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.Add(null!));
        }

        [Fact]
        public async Task Update_NullEntity_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.Update(null!, 1));
        }

        [Fact]
        public async Task DeleteBy_NullEntity_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.DeleteBy((Person)null!));
        }

        [Fact]
        public async Task GetAll_NullPredicate_ThrowsArgumentNullException()
        {
            var repository = new Repository<Person>(_unitOfWork);

            await Assert.ThrowsAsync<ArgumentNullException>(() => repository.GetAll(null!));
        }

        [Fact]
        public async Task FindByID_ExistingEntity_ReturnsTrue()
        {
            var repository = new StubRepository(_unitOfWork, new Person { Id = 1 });

            Assert.True(await repository.FindByID(1));
        }

        [Fact]
        public async Task FindByID_MissingEntity_ReturnsFalse()
        {
            var repository = new StubRepository(_unitOfWork, null);

            Assert.False(await repository.FindByID(42));
        }
    }
}
