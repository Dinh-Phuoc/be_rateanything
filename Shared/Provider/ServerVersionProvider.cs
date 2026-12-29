// Shared/Data/ServerVersionProvider.cs (file mới)
using Microsoft.EntityFrameworkCore;

public static class ServerVersionProvider
{
    public static ServerVersion Resolve()
        => new MySqlServerVersion(
            Version.Parse(
                Environment.GetEnvironmentVariable("MySql__ServerVersion") ?? "8.4.0"));
}