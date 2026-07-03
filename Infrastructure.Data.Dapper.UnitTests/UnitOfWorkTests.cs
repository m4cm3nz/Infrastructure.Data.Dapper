using Microsoft.Data.Sqlite;
using System.Data;

namespace Infrastructure.Data.Dapper.UnitTests
{
    public class UnitOfWorkTests
    {
        private static UnitOfWork CreateUnitOfWork() =>
            new(new SqliteConnection("Data Source=:memory:"));

        [Fact]
        public void Constructor_NullConnection_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitOfWork(null!));
        }

        [Fact]
        public void Id_IsUniquePerInstance()
        {
            using var first = CreateUnitOfWork();
            using var second = CreateUnitOfWork();

            Assert.NotEqual(Guid.Empty, first.Id);
            Assert.NotEqual(first.Id, second.Id);
        }

        [Fact]
        public async Task GetOpenedConnectionAsync_ClosedConnection_OpensIt()
        {
            using var unitOfWork = CreateUnitOfWork();

            var connection = await unitOfWork.GetOpenedConnectionAsync();

            Assert.Equal(ConnectionState.Open, connection.State);
        }

        [Fact]
        public async Task GetOpenedConnectionAsync_AlreadyOpen_ReturnsSameConnection()
        {
            using var unitOfWork = CreateUnitOfWork();

            var first = await unitOfWork.GetOpenedConnectionAsync();
            var second = await unitOfWork.GetOpenedConnectionAsync();

            Assert.Same(first, second);
            Assert.Equal(ConnectionState.Open, second.State);
        }

        [Fact]
        public void Begin_OpensConnectionAndStartsTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();

            unitOfWork.Begin();

            Assert.NotNull(unitOfWork.Transaction);
        }

        [Fact]
        public void Begin_WithActiveTransaction_IsNoOp()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();
            var first = unitOfWork.Transaction;

            unitOfWork.Begin();

            Assert.Same(first, unitOfWork.Transaction);
        }

        [Fact]
        public void Commit_WithoutActiveTransaction_ThrowsInvalidOperationException()
        {
            using var unitOfWork = CreateUnitOfWork();

            Assert.Throws<InvalidOperationException>(unitOfWork.Commit);
        }

        [Fact]
        public void Rollback_WithoutActiveTransaction_ThrowsInvalidOperationException()
        {
            using var unitOfWork = CreateUnitOfWork();

            Assert.Throws<InvalidOperationException>(unitOfWork.Rollback);
        }

        [Fact]
        public void Commit_ClearsTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();

            unitOfWork.Commit();

            Assert.Null(unitOfWork.Transaction);
        }

        [Fact]
        public void Rollback_ClearsTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();

            unitOfWork.Rollback();

            Assert.Null(unitOfWork.Transaction);
        }

        [Fact]
        public void Commit_AllowsStartingNewTransaction()
        {
            using var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();
            unitOfWork.Commit();

            unitOfWork.Begin();

            Assert.NotNull(unitOfWork.Transaction);
        }

        [Fact]
        public void Dispose_CalledTwice_DoesNotThrow()
        {
            var unitOfWork = CreateUnitOfWork();

            unitOfWork.Dispose();
            unitOfWork.Dispose();
        }

        [Fact]
        public void Dispose_WithActiveTransaction_DoesNotThrow()
        {
            var unitOfWork = CreateUnitOfWork();
            unitOfWork.Begin();

            unitOfWork.Dispose();
        }

        [Fact]
        public async Task GetOpenedConnectionAsync_AfterDispose_ThrowsObjectDisposedException()
        {
            var unitOfWork = CreateUnitOfWork();
            unitOfWork.Dispose();

            await Assert.ThrowsAsync<ObjectDisposedException>(
                unitOfWork.GetOpenedConnectionAsync);
        }

        [Fact]
        public void Begin_AfterDispose_ThrowsObjectDisposedException()
        {
            var unitOfWork = CreateUnitOfWork();
            unitOfWork.Dispose();

            Assert.Throws<ObjectDisposedException>(unitOfWork.Begin);
        }
    }
}
