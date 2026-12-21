namespace zogo.Infrastructure.Persistence.Configurations.Notification;

/// <summary>
/// "DeviceTokens" comes from the first migration (Identity.DeviceToken). This makes sure it
/// exists and adds a lookup index by token. Safe to run more than once.
/// </summary>
public static class PushSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS "DeviceTokens" (
            "Id" uuid NOT NULL PRIMARY KEY,
            "UserId" uuid NOT NULL REFERENCES "Users" ("Id") ON DELETE CASCADE,
            "Token" text NOT NULL,
            "Platform" smallint NOT NULL,
            "IsActive" boolean NOT NULL,
            "CreatedAt" timestamp with time zone NOT NULL,
            "LastUsedAt" timestamp with time zone NULL
        );
        CREATE INDEX IF NOT EXISTS "IX_DeviceTokens_UserId" ON "DeviceTokens" ("UserId");
        CREATE INDEX IF NOT EXISTS "IX_DeviceTokens_Token" ON "DeviceTokens" ("Token");
        """;
}
