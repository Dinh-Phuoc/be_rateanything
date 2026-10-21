namespace Shared.Responses;

public class BaseResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Error { get; set; }
    public List<string>? Errors { get; set; }
}

public class BaseResponse<T> : BaseResponse
{
    public T? Data { get; set; }
}

public class PagePaginationMeta
{
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasNext { get; set; }
    public bool HasPrev { get; set; }
}

public class PagePaginatedResponse<T> : BaseResponse
{
    public List<T>? Data { get; set; } = [];
    public PagePaginationMeta? PagePagination { get; set; } = new();
}

public class CursorPaginationMeta
{
    public string? NextCursor { get; set; }
    public bool HasNext { get; set; }
    public int Total { get; set; }
}

public class CursorPaginatedResponse<T> : BaseResponse
{
    public List<T> Data { get; set; } = [];
    public CursorPaginationMeta CursorPagination { get; set; } = new();
}