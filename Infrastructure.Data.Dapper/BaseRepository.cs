using Dapper.Contrib.Extensions;
using Infrastructure.Data.Abstractions;
using System.Linq.Expressions;

namespace Infrastructure.Data.Dapper
{
    /// <summary>
    /// Repositório genérico base que implementa as operações CRUD
    /// sobre Dapper.Contrib, coordenadas por um <see cref="IUnitOfWork"/>.
    /// </summary>
    /// <typeparam name="TEntity">Tipo da entidade mapeada para uma tabela.</typeparam>
    /// <param name="unitOfWork">Unidade de trabalho que fornece a conexão e a transação corrente.</param>
    /// <exception cref="ArgumentNullException">Caso <paramref name="unitOfWork"/> seja nulo.</exception>
    [Obsolete("Use BaseRepository<TEntity, TKey> instead. It has the same operations with a typed key.")]
    public abstract class BaseRepository<TEntity>(IUnitOfWork unitOfWork) :
        IRepository<TEntity>
        where TEntity : class
    {
        /// <summary>
        /// Unidade de trabalho que fornece a conexão e a transação corrente.
        /// </summary>
        protected IUnitOfWork UnitOfWork { get; } =
            unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));

#pragma warning disable CS1591, CA1051
        /// <inheritdoc cref="UnitOfWork"/>
        [Obsolete("Use the UnitOfWork property instead. This field will be removed in the next major version.")]
        protected readonly IUnitOfWork _unitOfWork = unitOfWork!;
#pragma warning restore CS1591, CA1051

        /// <summary>
        /// Insere a entidade informada e retorna o identificador gerado.
        /// </summary>
        /// <param name="entity">Entidade a ser inserida.</param>
        /// <returns>O identificador gerado pelo banco de dados.</returns>
        /// <exception cref="ArgumentNullException">Caso <paramref name="entity"/> seja nula.</exception>
        public virtual async Task<dynamic> Add(TEntity entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var connection = await UnitOfWork.GetOpenedConnectionAsync();
            return await connection.InsertAsync(entity, UnitOfWork.Transaction);
        }

        /// <summary>
        /// Atualiza a entidade informada. A chave é resolvida pelo mapeamento
        /// da própria entidade (atributo <c>[Key]</c> ou convenção <c>Id</c>);
        /// o parâmetro <paramref name="identity"/> é mantido por contrato da interface.
        /// </summary>
        /// <param name="entity">Entidade com os valores atualizados.</param>
        /// <param name="identity">Identificador único da entidade.</param>
        /// <exception cref="ArgumentNullException">Caso <paramref name="entity"/> seja nula.</exception>
        public virtual async Task Update(TEntity entity, dynamic identity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var connection = await UnitOfWork.GetOpenedConnectionAsync();
            await connection.UpdateAsync(entity, UnitOfWork.Transaction);
        }

        /// <summary>
        /// Busca o objeto correspondente ao id informado e exclui caso encontrado.
        /// </summary>
        /// <param name="id">Identificador único do objeto.</param>
        /// <remarks>Caso você já possua a instância do objeto que deseja excluir utilize:
        /// <code>Task DeleteBy(TEntity entity)</code>
        /// </remarks>
        /// <exception cref="ArgumentNullException">Caso nenhum registro seja encontrado para o id informado.</exception>
        public async Task DeleteBy(dynamic id)
        {
            var entity = await GetByID(id);
            await DeleteBy(entity);
        }

        /// <summary>
        /// Exclui a entidade informada.
        /// </summary>
        /// <param name="entity">Entidade a ser excluída.</param>
        /// <exception cref="ArgumentNullException">Caso <paramref name="entity"/> seja nula.</exception>
        public async Task DeleteBy(TEntity entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var connection = await UnitOfWork.GetOpenedConnectionAsync();
            await connection.DeleteAsync(entity, UnitOfWork.Transaction);
        }

        /// <summary>
        /// Retorna a entidade correspondente ao identificador informado,
        /// ou <see langword="null"/> caso não exista.
        /// </summary>
        /// <param name="identity">Identificador único da entidade (int, long, Guid etc.).</param>
        public virtual async Task<TEntity> GetByID(dynamic identity)
        {
            var connection = await UnitOfWork.GetOpenedConnectionAsync();
            return await SqlMapperExtensions.GetAsync<TEntity>(
                connection, identity as object, UnitOfWork.Transaction);
        }

        /// <summary>
        /// Retorna todas as entidades da tabela.
        /// </summary>
        public async Task<IEnumerable<TEntity>> GetAll()
        {
            var connection = await UnitOfWork.GetOpenedConnectionAsync();
            return await connection.GetAllAsync<TEntity>(UnitOfWork.Transaction);
        }

        /// <summary>
        /// Retorna as entidades que satisfazem o predicado informado.
        /// </summary>
        /// <param name="predicate">Condição de filtro.</param>
        /// <remarks>
        /// Atenção: o Dapper.Contrib não traduz expressões para SQL; este método
        /// carrega todos os registros da tabela e aplica o filtro em memória.
        /// Para tabelas grandes prefira uma consulta SQL dedicada.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Caso <paramref name="predicate"/> seja nulo.</exception>
        public async Task<IEnumerable<TEntity>> GetAll(Expression<Func<TEntity, bool>> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            return (await GetAll()).Where(predicate.Compile());
        }

        /// <summary>
        /// Indica se existe uma entidade com o identificador informado.
        /// </summary>
        /// <param name="identity">Identificador único da entidade.</param>
        public async Task<bool> FindByID(dynamic identity)
        {
            return (await GetByID(identity)) != null;
        }
    }
}
