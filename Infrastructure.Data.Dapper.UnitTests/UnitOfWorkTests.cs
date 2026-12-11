using Microsoft.Data.Sqlite;
using System.Data;

namespace Infrastructure.Data.Dapper.UnitTests
{
    public class UnitOfWorkTests
    {
        private static UnitOfWork CreateUnitOfWork() =>
            new(new SqliteConnection("Data Source=:memory:"));

        [Test]
        public void Constructor_NullConnection_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitOfWork(null!));
        }

        [Test]
        public void Id_IsUniquePerInstance()
        {
            using var first = CreateUnitOfWork();
            using var second = CreateUnitOfWork();

            Assert.That(first.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(second.Id, Is.Not.EqualTo(first.Id));
        }

        [Test]
        public async Task GetOpenedConnectionAsync_ClosedConnection_OpensIt()
        {
            using var unitOfWork = CreateUnitOfWork();

            var connection = await unitOfWork.GetOpenedConnectionAsync();

            Assert.That(connection.State, Is.EqualTo(ConnectionState.Open));
        }

        [Test]
        public async Task GetOpenedConnectionAsync_AlreadyOpen_ReturnsSameConnection()
        {
            using var unitOfWork = CreateUnitOfWork();

            var first = await unitOfWork.GetOpenedConnectionAsync();
            var second = await unitOfWork.GetOpenedConnectionAsync();

            Assert.That(second, Is.SameAs(first));
            Assert.That(second.State, Is.EqualTo(ConnectionState.Open));
        }

        [Test]
        public void Begin_OpensConnectionAndStartsTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();

            unitOfWork.Begin();

            Assert.That(unitOfWork.Transaction, Is.Not.Null);
        }

        [Test]
        public void Begin_WithActiveTransaction_IsNoOp()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();
            var first = unitOfWork.Transaction;

            unitOfWork.Begin();

            Assert.That(unitOfWork.Transaction, Is.SameAs(first));
        }

        [Test]
        public void Commit_WithoutActiveTransaction_ThrowsInvalidOperationException()
        {
            using var unitOfWork = CreateUnitOfWork();

            Assert.Throws<InvalidOperationException>(unitOfWork.Commit);
        }

        [Test]
        public void Rollback_WithoutActiveTransaction_ThrowsInvalidOperationException()
        {
            using var unitOfWork = CreateUnitOfWork();

            Assert.Throws<InvalidOperationException>(unitOfWork.Rollback);
        }

        [Test]
        public void Commit_ClearsTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();

            unitOfWork.Commit();

            Assert.That(unitOfWork.Transaction, Is.Null);
        }

        [Test]
        public void Rollback_ClearsTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();

            unitOfWork.Rollback();

            Assert.That(unitOfWork.Transaction, Is.Null);
        }

        [Test]
        public void Commit_AllowsStartingNewTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();
            unitOfWork.Commit();

            unitOfWork.Begin();

            Assert.That(unitOfWork.Transaction, Is.Not.Null);
        }

        [Test]
        public void Dispose_CalledTwice_DoesNotThrow()
        {
            var unitOfWork = CreateUnitOfWork();

            unitOfWork.Dispose();
            unitOfWork.Dispose();
        }

        [Test]
        public void Dispose_WithActiveTransaction_DoesNotThrow()
        {
            var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();

            unitOfWork.Dispose();
        }

        [Test]
        public async Task GetOpenedConnectionAsync_AfterDispose_ThrowsObjectDisposedException()
        {
            var unitOfWork = CreateUnitOfWork();
            unitOfWork.Dispose();

            await Assert.ThrowsAsync<ObjectDisposedException>(
                unitOfWork.GetOpenedConnectionAsync);
        }

        [Test]
        public void Begin_AfterDispose_ThrowsObjectDisposedException()
        {
            var unitOfWork = CreateUnitOfWork();
            unitOfWork.Dispose();

            Assert.Throws<ObjectDisposedException>(unitOfWork.Begin);
        }
    }
}
