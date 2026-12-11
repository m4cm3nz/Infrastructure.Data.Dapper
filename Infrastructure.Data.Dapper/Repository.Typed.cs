using Infrastructure.Data.Abstractions;

namespace Infrastructure.Data.Dapper
{
    /// <summary>
    /// Ready-to-use generic repository with a typed key, with no behavior beyond
    /// <see cref="BaseRepository{TEntity, TKey}"/>.
    /// </summary>
    /// <typeparam name="TEntity">Entity type mapped to a table.</typeparam>
    /// <typeparam name="TKey">
    /// Key type of the entity: <see cref="int"/>, <see cref="long"/>, <see cref="Guid"/> or <see cref="string"/>.
    /// </typeparam>
    /// <param name="unitOfWork">Unit of work that provides the connection and the current transaction.</param>
    public class Repository<TEntity, TKey>(IUnitOfWork unitOfWork) :
        BaseRepository<TEntity, TKey>(unitOfWork)
        where TEntity : class;
}
