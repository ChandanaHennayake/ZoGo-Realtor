using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using zogo.Domain.Entities.Agent;

namespace zogo.Infrastructure.Persistence.Configurations.Agent;

public sealed class AgentApplicationConfiguration : IEntityTypeConfiguration<AgentApplication>
{
    /// <summary>
    /// Idempotent DDL run at startup (the project applies schema changes this way
    /// on the hosted database). Keep in sync with <see cref="Configure"/>.
    /// </summary>
    public const string CreateTableSql = """
        CREATE TABLE IF NOT EXISTS "AgentApplications" (
            "Id" uuid NOT NULL DEFAULT gen_random_uuid() PRIMARY KEY,
            "FirstName" varchar(100) NOT NULL,
            "LastName" varchar(100) NOT NULL,
            "Email" varchar(255) NOT NULL,
            "PhoneNumber" varchar(20) NOT NULL,
            "NicNumber" varchar(20) NULL,
            "CityId" integer NULL,
            "PreferredDistrictIds" varchar(200) NOT NULL DEFAULT '',
            "ExperienceYears" integer NULL,
            "Message" varchar(1000) NULL,
            "PasswordHash" text NULL,
            "Status" varchar(20) NOT NULL DEFAULT 'PENDING',
            "ReviewNotes" varchar(500) NULL,
            "ReviewedBy" uuid NULL,
            "ReviewedAt" timestamptz NULL,
            "CreatedAgentId" uuid NULL,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            "UpdatedAt" timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX IF NOT EXISTS "IX_AgentApplications_Email" ON "AgentApplications" ("Email");
        CREATE INDEX IF NOT EXISTS "IX_AgentApplications_Status_CreatedAt" ON "AgentApplications" ("Status", "CreatedAt");
        """;

    public void Configure(EntityTypeBuilder<AgentApplication> builder)
    {
        builder.ToTable("AgentApplications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(255).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.NicNumber).HasMaxLength(20);
        builder.Property(x => x.PreferredDistrictIds).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(1000);
        builder.Property(x => x.PasswordHash).HasColumnType("text");
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReviewNotes).HasMaxLength(500);
        builder.Property(x => x.ReviewedAt).HasColumnType("timestamptz");
        builder.Property(x => x.CreatedAt).HasColumnType("timestamptz");
        builder.Property(x => x.UpdatedAt).HasColumnType("timestamptz");
        builder.Ignore(x => x.DistrictIds);
        builder.Ignore(x => x.IsPending);
        builder.HasIndex(x => x.Email);
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
    }
}
