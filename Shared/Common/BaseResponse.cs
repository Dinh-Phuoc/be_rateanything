namespace Shared.Responses;

public class BaseResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? TraceId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class ErrorResponse : BaseResponse
{
    public string? Error { get; set; }
    public List<string>? Errors { get; set; }
}

public class DataResponse<T> : BaseResponse
{
    public T? Data { get; set; }
}

public class PaginationMeta
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasNext { get; set; }
    public bool HasPrev { get; set; }
}

public class PaginatedResponse<T> : BaseResponse
{
    public List<T> Data { get; set; } = new();
    public PaginationMeta Pagination { get; set; } = new();
}