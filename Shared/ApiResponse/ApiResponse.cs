namespace Shared.Responses;

public static class ApiResponse
{
    public static BaseResponse<T> Success<T>(T data, string message = "Thành công", int statusCode = 200) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Success = true,
            Data = data
        };

    public static BaseResponse Success(string message = "Thành công") =>
        new()
        {
            StatusCode = 200,
            Message = message,
            Success = true
        };

    public static BaseResponse Empty(string message = "Không có hành động nào xảy ra") => Success(message);

    public static PagePaginatedResponse<T> PagePaginated<T>(
        List<T> data, int currentPage, int pageSize, int totalItems, string message = "Thành công")
    {
        var totalPages = pageSize > 0 ? (int)Math.Ceiling(totalItems / (double)pageSize) : 0;

        return new PagePaginatedResponse<T>
        {
            StatusCode = 200,
            Message = message,
            Success = true,
            Data = data,
            Error = null,
            Errors = null,
            PagePagination = new PagePaginationMeta
            {
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages,
                HasNext = currentPage < totalPages,
                HasPrev = currentPage > 1,
            },
        };
    }

    public static CursorPaginatedResponse<T> CursorPaginated<T>(
        List<T> data, string? nextCursor, bool hasNext, int total, string message = "Thành công")
    {
        Console.WriteLine($"Total: {total}");
        return new CursorPaginatedResponse<T>
        {
            StatusCode = 200,
            Message = message,
            Success = true,
            Data = data,
            Error = null,
            Errors = null,
            CursorPagination = new CursorPaginationMeta
            {
                NextCursor = nextCursor,
                HasNext = hasNext,
                Total = total,
            },
        };
    }

    // Error Response
    public static TResponse Error<TResponse>(
    string message,
    int statusCode = 400,
    string? error = null,
    List<string>? errors = null)
    where TResponse : BaseResponse, new()
    {
        return new TResponse
        {
            StatusCode = statusCode,
            Message = message,
            Success = false,
            Error = error,
            Errors = errors
        };
    }

    public static TResponse TooManyRequests<TResponse>(
        string message = "Bạn thao tác quá nhanh. Vui lòng thử lại sau.")
    where TResponse : BaseResponse, new()
    {
        return Error<TResponse>(message, 429);
    }

    public static TResponse NotFound<TResponse>(
        string message = "Không tìm thấy dữ liệu")
    where TResponse : BaseResponse, new()
    {
        return Error<TResponse>(message, 404);
    }

    public static TResponse Unauthorized<TResponse>(
        string message = "Bạn không có quyền truy cập")
    where TResponse : BaseResponse, new()
    {
        return Error<TResponse>(message, 401);
    }

    public static TResponse Forbidden<TResponse>(
        string message = "Bạn không có quyền truy cập")
    where TResponse : BaseResponse, new()
    {
        return Error<TResponse>(message, 403);
    }
}