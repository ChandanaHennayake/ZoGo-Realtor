using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using zogo.Domain.Entities.Master;

namespace zogo.Infrastructure.Persistence.Configurations.Master;

/// <summary>Startup DDL for sold/removal tracking. Same as database/migrations/20261221_property_sold_and_seller_removal.sql.</summary>
public static class PropertyLifecycleSchema
{
    public const string Sql = """
        ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "SoldByUserId" uuid NULL;
        ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "DeletedByUserId" uuid NULL;
        ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "IsDeleted" boolean GENERATED ALWAYS AS ("DeletedAt" IS NOT NULL) STORED;
        CREATE INDEX IF NOT EXISTS "IX_Properties_Live_Status_District" ON "Properties" ("Status", "DistrictId") WHERE "DeletedAt" IS NULL;
        CREATE INDEX IF NOT EXISTS "IX_Properties_Live_Owner" ON "Properties" ("OwnerUserId") WHERE "DeletedAt" IS NULL;
        CREATE TABLE IF NOT EXISTS "PropertyAuditLogs" (
            "Id" uuid NOT NULL DEFAULT gen_random_uuid() PRIMARY KEY,
            "PropertyId" uuid NOT NULL,
            "Action" varchar(40) NOT NULL,
            "UserId" uuid NOT NULL,
            "UserRole" varchar(20) NULL,
            "Details" varchar(500) NULL,
            "CreatedAt" timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX IF NOT EXISTS "IX_PropertyAuditLogs_Property_CreatedAt" ON "PropertyAuditLogs" ("PropertyId", "CreatedAt");
        """;
}

public sealed class PropertyAuditLogConfiguration : IEntityTypeConfiguration<PropertyAuditLog>
{
    public void Configure(EntityTypeBuilder<PropertyAuditLog> builder)
    {
        builder.ToTable("PropertyAuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(40).IsRequired();
        builder.Property(x => x.UserRole).HasMaxLength(20);
        builder.Property(x => x.Details).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).HasColumnType("timestamptz");
        builder.HasIndex(x => new { x.PropertyId, x.CreatedAt });
    }
}
