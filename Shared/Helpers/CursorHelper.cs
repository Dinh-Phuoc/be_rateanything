using System.Text;
using System.Text.Json;

namespace Shared.Helpers;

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
}