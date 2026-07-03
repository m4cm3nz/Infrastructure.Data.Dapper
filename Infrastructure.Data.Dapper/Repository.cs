using Infrastructure.Data.Abstractions;

namespace Infrastructure.Data.Dapper
{
    /// <summary>
    /// Repositório genérico pronto para uso, sem comportamento adicional
    /// além do definido em <see cref="BaseRepository{TEntity}"/>.
    /// </summary>
    /// <typeparam name="TEntity">Tipo da entidade mapeada para uma tabela.</typeparam>
    /// <param name="unitOfWork">Unidade de trabalho que fornece a conexão e a transação corrente.</param>
    public class Repository<TEntity>(IUnitOfWork unitOfWork) :
        BaseRepository<TEntity>(unitOfWork)
        where TEntity : class;
}
