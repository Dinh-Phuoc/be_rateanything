using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Shared.Data;
using Modules.Auth.Models;
using Modules.Auth.Interfaces;
using Modules.AppUsers.Models;
using System.Text.Json;

namespace Modules.Auth.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(
        AppDbContext context,
        IConfiguration config,
        ILogger<RefreshTokenService> logger)
    {
        _context = context;
        _config = config;
        _logger = logger;
    }

    public async Task<RefreshToken> GenerateAsync(AppUser user)
    {
        var plainToken = GenerateSecureToken();
        var hashedToken = HashToken(plainToken);

        var refreshToken = new RefreshToken
        {
            Token = hashedToken,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(double.Parse(_config["Jwt:RefreshTokenExpiryDays"] ?? "7")),
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Refresh token generated for user {user.Id}, expires at {refreshToken.ExpiresAt}");

        refreshToken.Token = plainToken; // trả bản gốc cho client, DB không giữ bản này
        return refreshToken;
    }

    public async Task<RefreshToken?> GetActiveTokenAsync(string token)
    {
        var hashedToken = HashToken(token);

        var refreshToken = await _context.RefreshTokens
            .Include(rfToken => rfToken.AppUser)
            .FirstOrDefaultAsync(rfToken => rfToken.Token == hashedToken);

        if (refreshToken is null)
        {
            _logger.LogWarning("Refresh token not found in database");
            return null;
        }

        if (!refreshToken.IsActive)
        {
            _logger.LogWarning(
                "Attempted use of inactive refresh token for user {UserId}. Revoked={RevokedAt}, Expired={IsExpired}",
                refreshToken.UserId, refreshToken.RevokedAt, refreshToken.ExpiresAt <= DateTime.UtcNow);
            return null;
        }

        return refreshToken;
    }

    public async Task RevokeAsync(string token)
    {
        var hashedToken = HashToken(token);
        var refreshToken = await _context.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == hashedToken);
        if (refreshToken is null)
        {
            _logger.LogWarning("Attempted to revoke non-existent refresh token");
            return;
        }

        refreshToken.RevokedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        _logger.LogInformation("Refresh token revoked for user {UserId}", refreshToken.UserId);
    }

    public async Task RevokeAllForUserAsync(string userId)
    {
        var tokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("All refresh tokens revoked for user {UserId}. Count: {Count}", userId, tokens.Count);
    }

    private static string GenerateSecureToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes);
    }

    private static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);
        return Convert.ToBase64String(hash);
    }
}