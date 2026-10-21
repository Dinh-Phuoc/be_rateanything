using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Shared.Helpers;

public record CursorPage<T>(List<T> Items, string? NextCursor, bool HasNextPage);

public static class CursorHelper
{
    public static string Encode<T>(T value)
    {
        var json = JsonSerializer.Serialize(value);

        return Convert.ToBase64String(
            Encoding.UTF8.GetBytes(json)
        );
    }

    public static T? Decode<T>(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
            return default;

        try
        {
            var json = Encoding.UTF8.GetString(
                Convert.FromBase64String(cursor)
            );

            return JsonSerializer.Deserialize<T>(json);
        }
        catch
        {
            return default;
        }
    }

    public static async Task<CursorPage<TDto>> BuildCursorPaginateAsync<TDto, TCursor>(
            IQueryable<TDto> orderedQuery,
            int pageSize,
            Func<TDto, TCursor> cursorSelector,
            CancellationToken ct = default)
    {
        var items = await orderedQuery.Take(pageSize + 1).ToListAsync(ct);

        var hasNextPage = items.Count > pageSize;
        if (hasNextPage) items = [.. items.Take(pageSize)];

        string? nextCursor = hasNextPage && items.Count > 0
            ? Encode(cursorSelector(items[^1]))
            : null;

        return new CursorPage<TDto>(items, nextCursor, hasNextPage);
    }
}