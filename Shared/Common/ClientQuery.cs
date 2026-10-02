using System.Linq.Expressions;
namespace Shared.Common;

public class ClientQuery
{
    public string? Search { get; set; }
    public string? Sort { get; set; } = "-CreatedAt";
    public string? Query { get; set; }
    public bool IsPaginated { get; set; } = true;
    public int PageSize { get; set; } = 50;
    public int CurrentPage { get; set; } = 1;
    public string? Fields { get; set; }
    public string? Cursor { get; set; }
}





public static class ClientQueryParser
{
    public static Dictionary<string, string?> ParseQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        return query
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(
                parts => Uri.UnescapeDataString(parts[0]),
                parts =>
                {
                    var value = Uri.UnescapeDataString(parts[1]);

                    return string.Equals(
                        value,
                        "null",
                        StringComparison.OrdinalIgnoreCase
                    )
                        ? null
                        : value;
                }
            );
    }

    public static Expression<Func<T, bool>> BuildFilterExpression<T>(
        Dictionary<string, string?> filters)
    {
        var parameter = Expression.Parameter(typeof(T), "x");

        Expression? body = null;

        foreach (var filter in filters)
        {
            var condition = BuildEqualExpression<T>(
                parameter,
                filter.Key,
                filter.Value
            );

            body = body is null
                ? condition
                : Expression.AndAlso(body, condition);
        }

        return Expression.Lambda<Func<T, bool>>(
            body ?? Expression.Constant(true),
            parameter
        );
    }

    private static Expression BuildEqualExpression<T>(
        ParameterExpression parameter,
        string propertyName,
        string? value)
    {
        var propertyInfo = typeof(T)
            .GetProperties()
            .FirstOrDefault(p =>
                string.Equals(
                    p.Name,
                    propertyName,
                    StringComparison.OrdinalIgnoreCase
                )
            );

        if (propertyInfo is null)
        {
            throw new ArgumentException(
                $"Property '{propertyName}' does not exist on {typeof(T).Name}."
            );
        }

        var property = Expression.Property(
            parameter,
            propertyInfo
        );

        var propertyType = propertyInfo.PropertyType;

        // NULL
        if (value is null)
        {
            if (propertyType.IsValueType &&
                Nullable.GetUnderlyingType(propertyType) is null)
            {
                throw new ArgumentException(
                    $"Property '{propertyName}' cannot be null."
                );
            }

            return Expression.Equal(
                property,
                Expression.Constant(null, propertyType)
            );
        }

        // Nullable<T> -> T
        var targetType =
            Nullable.GetUnderlyingType(propertyType)
            ?? propertyType;

        object convertedValue;

        if (targetType == typeof(Guid))
        {
            convertedValue = Guid.Parse(value);
        }
        else if (targetType == typeof(DateTime))
        {
            convertedValue = DateTime.Parse(value);
        }
        else if (targetType == typeof(DateTimeOffset))
        {
            convertedValue = DateTimeOffset.Parse(value);
        }
        else if (targetType.IsEnum)
        {
            convertedValue = Enum.Parse(
                targetType,
                value,
                ignoreCase: true
            );
        }
        else
        {
            convertedValue = Convert.ChangeType(
                value,
                targetType
            )!;
        }

        Expression constant = Expression.Constant(
            convertedValue,
            targetType
        );

        if (propertyType != targetType)
        {
            constant = Expression.Convert(
                constant,
                propertyType
            );
        }

        return Expression.Equal(
            property,
            constant
        );
    }
}