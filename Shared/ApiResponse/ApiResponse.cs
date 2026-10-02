namespace Shared.Responses;

public static class ApiResponse
{
    public static ReadResponse<T> Success<T>(T data, string message = "Thành công", int statusCode = 200) =>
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

    public static BaseResponse Error(
        string message, int statusCode = 400, string? error = null, List<string>? errors = null) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Success = false,
            Error = error,
            Errors = errors
        };

    public static BaseResponse TooManyRequests(
        string message = "Bạn thao tác quá nhanh. Vui lòng thử lại sau.") =>
        Error(message, 429);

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
        List<T> data, string? nextCursor, bool hasNext, string message = "Thành công")
    {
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
            },
        };
    }

    public static BaseResponse NotFound(string message = "Không tìm thấy dữ liệu") =>
        new()
        {
            StatusCode = 404,
            Message = message,
            Success = false
        };

    public static BaseResponse Unauthorized(string message = "Bạn không có quyền truy cập") =>
        new()
        {
            StatusCode = 401,
            Message = message,
            Success = false
        };

    public static BaseResponse Forbidden(string message = "Bạn không có quyền truy cập") =>
        new()
        {
            StatusCode = 403,
            Message = message,
            Success = false
        };
}