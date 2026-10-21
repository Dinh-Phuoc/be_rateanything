# Rate-Anything — Backend API

Backend API xây dựng bằng ASP.NET Core Web API (Controller-based), tích hợp Identity, JWT Cookie Authentication, CSRF Protection, Audit Trail và Structured Logging.

**Author:** Sariii - Phan Dinh Phuoc

---

## Tech Stack

| Thành phần      | Công nghệ                                                              |
| --------------- | ---------------------------------------------------------------------- |
| Framework       | ASP.NET Core (.NET 10) — Controller-based Web API                      |
| Database        | MySQL 8.0 (chạy qua Docker)                                            |
| ORM             | Entity Framework Core (Pomelo provider)                                |
| Authentication  | ASP.NET Core Identity + JWT (Access/Refresh Token qua HttpOnly Cookie) |
| CSRF Protection | ASP.NET Core `IAntiforgery` (built-in)                                 |
| Validation      | FluentValidation                                                       |
| Logging         | Serilog (Console + File + custom MySQL batching sink)                  |
| Audit Trail     | EF Core `SaveChangesInterceptor`                                       |
| API Docs        | Swagger / OpenAPI                                                      |

---

## Yêu cầu môi trường

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (chạy MySQL)
- `dotnet-ef` CLI tool:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

---

## Hướng dẫn khởi chạy

### 1. Clone dự án & cài dependencies

```bash
git clone https://github.com/Dinh-Phuoc/base_api_csharp
cd rate-anything-api
dotnet restore
```

### 2. Khởi chạy MySQL bằng Docker Compose

```bash
docker compose up -d
```

Kiểm tra container đã chạy:

```bash
docker compose ps
```

### 3. Cấu hình biến môi trường

Copy file mẫu và điền giá trị thật:

```bash
cp .env.example .env
```

Nội dung cần khai báo trong `.env`:

```env
ConnectionStrings__DefaultConnection=Server=localhost;Port=3306;Database=rateanything_db;User=root;Password=your_root_password;

Jwt__Secret=your-secret-key-min-32-characters
Jwt__Issuer=RateAnything.Api
Jwt__Audience=RateAnything.Client
Jwt__ExpiryMinutes=60
Jwt__RefreshTokenExpiryDays=7

Cors__AllowedOrigins__0=http://localhost:3000
```

> ⚠️ `Jwt__Secret` phải dài tối thiểu 32 ký tự. Không commit file `.env` lên git.

### 4. Tạo bảng `Logs` (raw SQL, không qua EF Migration)

```bash
docker exec -i rateanything-mysql mysql -u root -p rateanything_db < Shared/Logging/logs-table.sql
```

### 5. Chạy Migration (tạo toàn bộ bảng còn lại)

```bash
dotnet ef database update
```

### 6. Chạy ứng dụng

```bash
dotnet run
```

Mặc định chạy tại `http://localhost:5163` (xem chính xác cổng tại `Properties/launchSettings.json`).

Swagger UI (chỉ bật ở môi trường Development): `http://localhost:5163/swagger`

---

## Kiểm tra hệ thống hoạt động đúng

```sql
SHOW TABLES;
```

Cần thấy đủ: `Users`, `Roles`, `UserRoles`, `UserClaims`, `UserLogins`, `RoleClaims`, `UserTokens`, `RefreshTokens`, `AuditLogs`, `Logs`, `__EFMigrationsHistory`

```sql
SELECT Id, Timestamp, Level, Message FROM Logs ORDER BY Timestamp DESC LIMIT 5;
```

Nên thấy dòng log `"Starting up RateAnything.Api"` ngay sau khi chạy `dotnet run`.

---

## Chức năng đã hoàn thiện

### 🔐 Authentication & Authorization

- Đăng ký tài khoản (`UserName` + `Email` + `Password`)
- Đăng nhập bằng **UserName hoặc Email**
- **Access Token (JWT)** và **Refresh Token** đều lưu qua **HttpOnly Cookie** — không lộ ra JavaScript
- **Refresh Token Rotation** — mỗi lần refresh, token cũ bị thu hồi ngay, cấp token mới
- Refresh Token được **hash SHA-256** trước khi lưu DB (không lưu plaintext)
- **Account Lockout** — khóa tài khoản 15 phút sau 5 lần đăng nhập sai liên tiếp
- Đăng xuất — thu hồi Refresh Token hiện tại

### 🛡️ Bảo mật

- **CSRF Protection** qua `IAntiforgery` (Double-Submit Cookie Pattern) — áp dụng toàn cục cho mọi request POST/PUT/DELETE
- CORS cấu hình đúng chuẩn cho Cookie-based Auth (`AllowCredentials` + Origin cụ thể)
- Cookie `Path` được giới hạn đúng phạm vi (Refresh Token chỉ gửi tới `/api/auth`)

### ✅ Validation

- FluentValidation tích hợp qua Action Filter toàn cục — tự động validate mọi DTO có Validator tương ứng, không cần khai báo thủ công ở từng Controller

### 📦 Chuẩn hóa Response

- Mọi response API theo format thống nhất: `BaseResponse` → `DataResponse<T>` / `ErrorResponse` / `PaginatedResponse<T>`
- Mỗi response kèm `TraceId` để đối chiếu trực tiếp với dòng log tương ứng trong DB khi cần hỗ trợ/debug

### 📝 Logging & Audit

- **Structured Logging** qua Serilog, ghi đồng thời ra Console, File, và **MySQL** (theo batch, không chặn luồng chính)
- Tự động log mọi HTTP request (method, path, status code, thời gian xử lý)
- **Audit Trail** tự động — mọi thao tác Create/Update/Delete qua EF Core đều được ghi lại (giá trị cũ, giá trị mới, field nào thay đổi, ai thay đổi) mà không cần viết code thủ công ở từng Service

### ⚠️ Xử lý lỗi

- Global Exception Middleware — bắt mọi lỗi không mong đợi, trả về response chuẩn hóa, không lộ chi tiết kỹ thuật ở môi trường Production

---

## Cấu trúc thư mục

```
├── Modules/
│   └── Auth/
│       ├── Controllers/      # AuthController
│       ├── Services/         # AccessTokenService, RefreshTokenService
│       ├── Models/            # RefreshToken
│       ├── DTOs/               # RegisterDto, LoginDto, AuthResponseDto...
│       ├── Validators/         # FluentValidation rules
│       └── Data/                # DbContext partial, EF Configuration
│
├── Models/
│   └── Account.cs              # Entity kế thừa IdentityUser
│
├── Shared/
│   ├── Data/                   # AppDbContext (partial)
│   ├── Middleware/             # ExceptionHandlingMiddleware
│   ├── Filters/                 # ValidationFilter, AntiforgeryFilter
│   ├── Responses/               # ApiResponse, BaseResponse...
│   ├── Logging/                  # Serilog MySQL batching sink
│   └── Audit/                    # AuditLog entity, SaveChangesInterceptor
│
├── docker-compose.yml
├── .env.example
└── Program.cs
```

---

## Việc còn dang dở / Kế hoạch tiếp theo

- [ ] Email Confirmation
- [ ] Chức năng Đổi mật khẩu (sẽ dùng `RevokeAllForAccountAsync` đã có sẵn)
- [ ] Rate Limiting cho endpoint Auth (chống brute-force theo IP)
- [ ] Health Check endpoint (`/health`)
- [ ] Job dọn dẹp Refresh Token đã hết hạn/bị thu hồi
- [ ] Unit Test / Integration Test
- [ ] Dockerfile cho chính API (hiện chỉ Dockerize MySQL)
- [ ] Chia sẻ Data Protection Key khi deploy nhiều instance

---
