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
    /// <summary>
    /// Parses a query string into a dictionary of key-value pairs.
    /// </summary>
    /// <param name="query">
    /// A query string containing key-value pairs separated by '&amp;'.
    /// </param>
    /// <returns>
    /// A dictionary containing the parsed key-value pairs.
    /// </returns>
    public static Dictionary<string, string> ParseQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        return query
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(
                parts => Uri.UnescapeDataString(parts[0]),
                parts => Uri.UnescapeDataString(parts[1])
            );
    }
}