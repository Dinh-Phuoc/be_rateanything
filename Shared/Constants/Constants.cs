namespace Shared.Constants;

public static class Constants
{
    // CSRF
    public static readonly string CSRF_COOKIE_NAME = "XSRF-TOKEN";
    public static readonly string CSRF_HEADER_NAME = "XSRF-REQUEST-TOKEN";

    // File upload
    public static readonly int MAX_FILE_UPLOAD = 10;
    public static readonly int MAX_FILE_SIZE = 5 * 1024 * 1024; // 5MB
    public static readonly int MAX_FILE_SIZE_MB = MAX_FILE_SIZE / 1024 / 1024;
    public static readonly string[] ALLOWED_MIME_TYPES =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];
    public static readonly string[] ALLOWED_EXTENSIONS =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    ];
}