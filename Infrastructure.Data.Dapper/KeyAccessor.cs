using Dapper.Contrib.Extensions;
using System.Reflection;

namespace Infrastructure.Data.Dapper
{
    /// <summary>
    /// Reads the key of an entity the way Dapper.Contrib resolves it: the single property marked with
    /// <c>[Key]</c> or <c>[ExplicitKey]</c>, or else a property named <c>Id</c>.
    /// </summary>
    internal static class KeyAccessor<TEntity>
        where TEntity : class
    {
        private static readonly PropertyInfo? KeyProperty = Resolve();

        public static TKey Read<TKey>(TEntity entity)
        {
            var property = KeyProperty ?? throw new InvalidOperationException(
                $"{typeof(TEntity).Name} must have exactly one key property: mark it with [Key] or [ExplicitKey], or name it Id.");

            var value = property.GetValue(entity);
            if (value is TKey typed)
                return typed;

            var target = Nullable.GetUnderlyingType(typeof(TKey)) ?? typeof(TKey);
            return (TKey)Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture)!;
        }

        private static PropertyInfo? Resolve()
        {
            var properties = typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            var marked = properties
                .Where(p => p.IsDefined(typeof(KeyAttribute), false) || p.IsDefined(typeof(ExplicitKeyAttribute), false))
                .ToList();
            if (marked.Count > 0)
                return marked.Count == 1 ? marked[0] : null;

            return properties.FirstOrDefault(p => string.Equals(p.Name, "id", StringComparison.OrdinalIgnoreCase));
        }
    }
}
