using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Modules.UserSettings.DTOs;
using Shared.Data;
using Shared.Responses;

namespace Modules.UserSettings.Services;

public class UserSettingsService : Modules.UserSettings.Interfaces.IUserSettingsService
{
    private readonly AppDbContext _context;
    private readonly ILogger<UserSettingsService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public UserSettingsService(AppDbContext context, ILogger<UserSettingsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<BaseResponse<TourSettingsResponseDto>> GetOrInitializeTourSettingsAsync(string userId)
    {
        try
        {
            // Query existing settings
            var settings = await _context.UserSettings
                .FirstOrDefaultAsync(us => us.UserId == userId && us.Type == Models.UserSettingsType.Tour);

            if (settings != null)
            {
                // Record exists, deserialize and return
                var tourSettings = JsonSerializer.Deserialize<Models.TourSettings>(settings.Settings, JsonOptions)
                    ?? Models.TourSettings.CreateDefault();

                return ApiResponse.Success(new TourSettingsResponseDto
                {
                    HasCompletedCreatePostTour = tourSettings.HasCompletedCreatePostTour,
                    HasCompletedAiChatTour = tourSettings.HasCompletedAiChatTour
                });
            }

            // Record doesn't exist, create default settings
            var defaultSettings = Models.TourSettings.CreateDefault();
            var newSettings = new Models.UserSettings
            {
                UserId = userId,
                Type = Models.UserSettingsType.Tour,
                Settings = JsonSerializer.Serialize(defaultSettings, JsonOptions),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            try
            {
                _context.UserSettings.Add(newSettings);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateKeyException(ex))
            {
                // Handle concurrent first requests - another request already created the record
                // Detach the failed entity to avoid change tracker issues
                _context.Entry(newSettings).State = EntityState.Detached;

                // Fetch the existing record
                var existingSettings = await _context.UserSettings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(us => us.UserId == userId && us.Type == Models.UserSettingsType.Tour);

                if (existingSettings != null)
                {
                    var tourSettings = JsonSerializer.Deserialize<Models.TourSettings>(existingSettings.Settings, JsonOptions)
                        ?? Models.TourSettings.CreateDefault();

                    return ApiResponse.Success(new TourSettingsResponseDto
                    {
                        HasCompletedCreatePostTour = tourSettings.HasCompletedCreatePostTour,
                        HasCompletedAiChatTour = tourSettings.HasCompletedAiChatTour
                    });
                }

                // If still not found after retry, something is wrong
                _logger.LogError("Failed to get or create tour settings for user {UserId} after duplicate key handling", userId);
                return ApiResponse.Error<BaseResponse<TourSettingsResponseDto>>(
                    "Đã xảy ra lỗi khi lấy cài đặt tour. Vui lòng thử lại sau.",
                    400
                );
            }

            return ApiResponse.Success(new TourSettingsResponseDto
            {
                HasCompletedCreatePostTour = defaultSettings.HasCompletedCreatePostTour,
                HasCompletedAiChatTour = defaultSettings.HasCompletedAiChatTour
            });
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error while getting/initializing tour settings for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse<TourSettingsResponseDto>>(
                "Đã xảy ra lỗi khi lấy cài đặt tour. Vui lòng thử lại sau.",
                400
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting/initializing tour settings for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse<TourSettingsResponseDto>>(
                "Đã xảy ra lỗi khi lấy cài đặt tour. Vui lòng thử lại sau.",
                400
            );
        }
    }

    public async Task<BaseResponse<TourSettingsResponseDto>> UpdateTourSettingsAsync(string userId, UpdateTourSettingsDto dto)
    {
        try
        {
            // Find existing settings or create new ones with defaults
            var settings = await _context.UserSettings
                .FirstOrDefaultAsync(us => us.UserId == userId && us.Type == Models.UserSettingsType.Tour);

            if (settings == null)
            {
                // Initialize with defaults, then apply updates
                var newSettings = new Models.UserSettings
                {
                    UserId = userId,
                    Type = Models.UserSettingsType.Tour,
                    Settings = "{}",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.UserSettings.Add(newSettings);
                await _context.SaveChangesAsync();

                // Now update the record
                settings = newSettings;
            }

            // Create tour settings object with updated values
            var tourSettings = new Models.TourSettings
            {
                HasCompletedCreatePostTour = dto.HasCompletedCreatePostTour,
                HasCompletedAiChatTour = dto.HasCompletedAiChatTour
            };

            settings.Settings = JsonSerializer.Serialize(tourSettings, JsonOptions);
            settings.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return ApiResponse.Success(new TourSettingsResponseDto
            {
                HasCompletedCreatePostTour = tourSettings.HasCompletedCreatePostTour,
                HasCompletedAiChatTour = tourSettings.HasCompletedAiChatTour
            });
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Database error while updating tour settings for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse<TourSettingsResponseDto>>(
                "Đã xảy ra lỗi khi cập nhật cài đặt tour. Vui lòng thử lại sau.",
                400
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating tour settings for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse<TourSettingsResponseDto>>(
                "Đã xảy ra lỗi khi cập nhật cài đặt tour. Vui lòng thử lại sau.",
                400
            );
        }
    }

    private static bool IsDuplicateKeyException(DbUpdateException ex)
    {
        // MySQL duplicate key error code
        return ex.InnerException?.Message.Contains("Duplicate entry") == true
            || ex.InnerException?.Message.Contains("duplicate key") == true;
    }
}
