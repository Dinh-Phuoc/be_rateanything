## 1. Query Params - Dùng ClientQuery hoặc Query class riêng

### Cách 1: Dùng `GetXxxQuery` (Khuyến khích cho feature phức tạp)

```csharp
// Shared/Common/GetPostsQuery.cs
public class GetPostsQuery
{
    public string? Search { get; set; }
    public string? Cursor { get; set; }
    public int Limit { get; set; } = 20;
}
// Controller
[HttpGet]
public async Task<IActionResult> GetPosts([FromQuery] GetPostsQuery query)
{
    var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
    var result = await _postService.GetPostsAsync(userId, query);
    return StatusCode(result.StatusCode, result);
}
```

### Cách 2: Dùng `ClientQuery` (cho feature đơn giản)

```csharp
// Controller
[HttpGet]
public async Task<IActionResult> GetPosts([FromQuery] ClientQuery query)
{
    var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
    var result = await _postService.GetPostsAsync(userId, query);
    return StatusCode(result.StatusCode, result);
}
```

---

## 2. Cursor Pagination - Dùng CursorHelper

### Tạo Cursor Type

```csharp
// Shared/Helpers/CursorType/XxxCursor.cs
namespace Shared.Helpers.CursorType;
public sealed record XxxCursor(
    DateTime CreatedAt,
    Guid Id
);
```

### Service Implementation

```csharp
public async Task<BaseResponse> GetXxxAsync(string userId, GetXxxQuery query)
{
    try
    {
        var limit = Math.Clamp(query.Limit, 1, 50);
        // Parse cursor
        XxxCursor? cursor = null;
        if (!string.IsNullOrWhiteSpace(query.Cursor))
        {
            cursor = CursorHelper.Decode<XxxCursor>(query.Cursor);
            if (cursor is null)
            {
                return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");
            }
        }
        // Build query
        var baseQuery = _context.Xxx
            .AsNoTracking()
            .Where(x => x.UserId == userId);
        // Apply cursor filter
        IQueryable<Xxx> orderedQuery;
        if (cursor is not null)
        {
            orderedQuery = baseQuery
                .Where(x => x.CreatedAt < cursor.CreatedAt
                    || (x.CreatedAt == cursor.CreatedAt && x.Id < cursor.Id))
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id);
        }
        else
        {
            orderedQuery = baseQuery
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id);
        }
        // Project to DTOs
        var projected = orderedQuery
            .Select(x => new XxxDto
            {
                Id = x.Id,
                // ... other fields
            });
        // Use CursorHelper
        var page = await CursorHelper.BuildCursorPaginateAsync(
            projected, limit,
            last => new XxxCursor(last.CreatedAt, last.Id));
        return ApiResponse.CursorPaginated(page.Items, page.NextCursor, page.HasNextPage);
    }
    catch (DbException ex)
    {
        _logger.LogError(ex, "DbException while getting xxx for user {UserId}", userId);
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error getting xxx for user {UserId}", userId);
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
}
```

---

## 3. Page Pagination (Legacy)

```csharp
public async Task<BaseResponse> GetXxxAsync(string userId, ClientQuery query)
{
    try
    {
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var currentPage = Math.Max(1, query.CurrentPage);
        var baseQuery = _context.Xxx
            .AsNoTracking()
            .Where(x => x.UserId == userId);
        // Count
        var totalItems = await baseQuery.CountAsync();
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        // Paginate
        var items = await baseQuery
            .OrderByDescending(x => x.CreatedAt)
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new XxxDto { ... })
            .ToListAsync();
        return ApiResponse.PagePaginated(items, currentPage, pageSize, totalItems);
    }
    catch (DbException ex)
    {
        _logger.LogError(ex, "DbException while getting xxx");
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error getting xxx");
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
}
```

---

## 4. Single Item - GetById

```csharp
public async Task<BaseResponse> GetByIdAsync(string userId, Guid id)
{
    try
    {
        var item = await _context.Xxx
            .AsNoTracking()
            .Where(x => x.Id == id && x.UserId == userId)
            .Select(x => new XxxDto { ... })
            .FirstOrDefaultAsync();
        if (item is null)
        {
            return ApiResponse.NotFound<BaseResponse>("Không tìm thấy dữ liệu");
        }
        return ApiResponse.Success(item);
    }
    catch (DbException ex)
    {
        _logger.LogError(ex, "DbException while getting xxx {Id}", id);
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
}
```

---

## 5. Create / Update / Delete

```csharp
public async Task<BaseResponse> CreateAsync(string userId, CreateXxxDto dto)
{
    try
    {
        // Validate duplicate if needed
        var exists = await _context.Xxx
            .AnyAsync(x => x.UserId == userId && x.Name == dto.Name);
        if (exists)
        {
            return ApiResponse.Error<BaseResponse>("Dữ liệu đã tồn tại");
        }
        var item = new Xxx
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            // ... map from dto
            CreatedAt = DateTime.UtcNow,
        };
        _context.Xxx.Add(item);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Created xxx {Id} for user {UserId}", item.Id, userId);
        return ApiResponse.Success("Tạo thành công");
    }
    catch (DbException ex)
    {
        _logger.LogError(ex, "DbException while creating xxx");
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
}
public async Task<BaseResponse> UpdateAsync(string userId, Guid id, UpdateXxxDto dto)
{
    try
    {
        var item = await _context.Xxx
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (item is null)
        {
            return ApiResponse.NotFound<BaseResponse>("Không tìm thấy dữ liệu");
        }
        // Update fields
        item.Name = dto.Name;
        // ...
        await _context.SaveChangesAsync();
        _logger.LogInformation("Updated xxx {Id} for user {UserId}", id, userId);
        return ApiResponse.Success("Cập nhật thành công");
    }
    catch (DbException ex)
    {
        _logger.LogError(ex, "DbException while updating xxx {Id}", id);
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
}
public async Task<BaseResponse> DeleteAsync(string userId, Guid id)
{
    try
    {
        var item = await _context.Xxx
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (item is null)
        {
            return ApiResponse.NotFound<BaseResponse>("Không tìm thấy dữ liệu");
        }
        _context.Xxx.Remove(item);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Deleted xxx {Id} for user {UserId}", id, userId);
        return ApiResponse.Success("Xóa thành công");
    }
    catch (DbException ex)
    {
        _logger.LogError(ex, "DbException while deleting xxx {Id}", id);
        return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
    }
}
```

---

## 6. Controller Pattern

```csharp
[ApiController]
[Route("xxx")]
[Authorize]
public class XxxController : ControllerBase
{
    private readonly IXxxService _service;
    private readonly ICurrentUserProvider _currentUserProvider;
    public XxxController(IXxxService service, ICurrentUserProvider currentUserProvider)
    {
        _service = service;
        _currentUserProvider = currentUserProvider;
    }
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetXxxQuery query)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _service.GetAllAsync(userId, query);
        return StatusCode(result.StatusCode, result);
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _service.GetByIdAsync(userId, id);
        return StatusCode(result.StatusCode, result);
    }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateXxxDto dto)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _service.CreateAsync(userId, dto);
        return StatusCode(result.StatusCode, result);
    }
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateXxxDto dto)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _service.UpdateAsync(userId, id, dto);
        return StatusCode(result.StatusCode, result);
    }
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _service.DeleteAsync(userId, id);
        return StatusCode(result.StatusCode, result);
    }
}
```

---

## 7. Logging Rules

| Action                   | Log Level        | Message Pattern                             |
| ------------------------ | ---------------- | ------------------------------------------- |
| Create success           | `LogInformation` | `"Created {Entity} {Id} for user {UserId}"` |
| Update success           | `LogInformation` | `"Updated {Entity} {Id} for user {UserId}"` |
| Delete success           | `LogInformation` | `"Deleted {Entity} {Id} for user {UserId}"` |
| Business validation fail | `LogWarning`     | `"Validation failed: {reason}"`             |
| Not found                | Không log        | Return `ApiResponse.NotFound`               |
| DbException              | `LogError`       | `"DbException while {action}"`              |
| Exception                | `LogError`       | `"Error while {action}"`                    |

## **KHÔNG log** khi GET/read thành công (không cần thiết, tăng noise).

## 8. Error Response Helpers

```csharp
ApiResponse.Error<BaseResponse>("Thông báo lỗi")           // 400
ApiResponse.NotFound<BaseResponse>("Không tìm thấy")    // 404
ApiResponse.Unauthorized<BaseResponse>()                   // 401
ApiResponse.Forbidden<BaseResponse>()                      // 403
ApiResponse.TooManyRequests<BaseResponse>()               // 429
```

---

## 9. Service Constructor Pattern

```csharp
public class XxxService : IXxxService
{
    private readonly AppDbContext _context;
    private readonly ILogger<XxxService> _logger;
    public XxxService(AppDbContext context, ILogger<XxxService> logger)
    {
        _context = context;
        _logger = logger;
    }
}
```

---
