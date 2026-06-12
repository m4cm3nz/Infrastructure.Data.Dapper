using Infrastructure.Data.Abstractions;
using System.Data;
using System.Data.Common;

namespace Infrastructure.Data.Dapper
{
    /// <summary>
    /// Unidade de trabalho que gerencia o ciclo de vida de uma conexão
    /// e de sua transação, compartilhadas entre os repositórios.
    /// </summary>
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly DbConnection _connection;
        private bool _disposed;

        /// <summary>
        /// Cria uma unidade de trabalho sobre a conexão informada.
        /// A conexão passa a ser de propriedade desta instância e será
        /// liberada junto com ela no <see cref="Dispose"/>.
        /// </summary>
        /// <param name="connection">Conexão com o banco de dados.</param>
        /// <exception cref="ArgumentNullException">Caso <paramref name="connection"/> seja nula.</exception>
        public UnitOfWork(DbConnection connection)
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        }

        /// <summary>
        /// Identificador único desta unidade de trabalho.
        /// </summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary>
        /// Transação corrente, ou <see langword="null"/> caso nenhuma esteja ativa.
        /// </summary>
        public IDbTransaction? Transaction { get; private set; }

        /// <summary>
        /// Retorna a conexão garantindo que ela esteja aberta e utilizável.
        /// Conexões fechadas são abertas e conexões interrompidas são reabertas.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Caso esta instância já tenha sido liberada.</exception>
        public async Task<IDbConnection> GetOpenedConnectionAsync()
        {
            ThrowIfDisposed();

            if (_connection.State == ConnectionState.Closed)
                await _connection.OpenAsync();
            else if (_connection.State == ConnectionState.Broken)
            {
                await _connection.CloseAsync();
                await _connection.OpenAsync();
            }
            return _connection;
        }

        /// <summary>
        /// Inicia uma nova transação, abrindo a conexão caso necessário.
        /// Caso já exista uma transação ativa, retorna sem criar uma nova —
        /// o trabalho seguinte entra na transação corrente.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Caso esta instância já tenha sido liberada.</exception>
        public void Begin()
        {
            ThrowIfDisposed();

            if (Transaction != null)
                return;

            if (_connection.State == ConnectionState.Closed)
                _connection.Open();

            Transaction = _connection.BeginTransaction();
        }

        /// <summary>
        /// Efetiva a transação corrente e a libera.
        /// </summary>
        /// <exception cref="InvalidOperationException">Caso não exista transação ativa.</exception>
        public void Commit()
        {
            var transaction = Transaction ?? throw new InvalidOperationException(
                "There is no active transaction to commit. Call Begin() first.");

            try
            {
                transaction.Commit();
            }
            finally
            {
                DisposeTransaction();
            }
        }

        /// <summary>
        /// Desfaz a transação corrente e a libera.
        /// </summary>
        /// <exception cref="InvalidOperationException">Caso não exista transação ativa.</exception>
        public void Rollback()
        {
            var transaction = Transaction ?? throw new InvalidOperationException(
                "There is no active transaction to rollback. Call Begin() first.");

            try
            {
                transaction.Rollback();
            }
            finally
            {
                DisposeTransaction();
            }
        }

        /// <summary>
        /// Libera a transação corrente (caso exista) e a conexão.
        /// Chamadas subsequentes são ignoradas.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            DisposeTransaction();
            _connection.Dispose();
        }

        private void DisposeTransaction()
        {
            Transaction?.Dispose();
            Transaction = null;
        }

        private void ThrowIfDisposed() =>
            ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
