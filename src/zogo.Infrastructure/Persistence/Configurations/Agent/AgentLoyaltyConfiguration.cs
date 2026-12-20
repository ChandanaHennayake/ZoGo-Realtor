using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using zogo.Domain.Entities.Agent;

namespace zogo.Infrastructure.Persistence.Configurations.Agent;

/// <summary>EF mapping + idempotent startup DDL for agent tiers, points and reviews.</summary>
public static class AgentLoyaltySchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS "AgentTiers" (
            "Id" serial PRIMARY KEY,
            "Code" varchar(30) NOT NULL UNIQUE,
            "Name" varchar(60) NOT NULL,
            "BonusPercent" numeric(6,3) NOT NULL DEFAULT 0,
            "SuggestedPoints" integer NOT NULL DEFAULT 0,
            "Color" varchar(20) NOT NULL DEFAULT '#94A3B8',
            "Benefits" varchar(500) NULL,
            "SortOrder" smallint NOT NULL DEFAULT 0,
            "IsActive" boolean NOT NULL DEFAULT true,
            "UpdatedAt" timestamptz NOT NULL DEFAULT now()
        );
        INSERT INTO "AgentTiers" ("Code","Name","BonusPercent","SuggestedPoints","Color","Benefits","SortOrder")
        VALUES
            ('BRONZE','Bronze',0,0,'#B7791F','Standard listing exposure',1),
            ('SILVER','Silver',0.25,500,'#94A3B8','+0.25% bonus on every sale',2),
            ('GOLD','Gold',0.5,1500,'#D4A017','+0.5% bonus, featured agent badge',3),
            ('PLATINUM','Platinum',1,4000,'#00C6D4','+1% bonus, top placement and priority leads',4)
        ON CONFLICT ("Code") DO NOTHING;

        ALTER TABLE "AgentProfiles" ADD COLUMN IF NOT EXISTS "TierId" integer NULL REFERENCES "AgentTiers"("Id") ON DELETE SET NULL;
        ALTER TABLE "AgentProfiles" ADD COLUMN IF NOT EXISTS "TotalPoints" integer NOT NULL DEFAULT 0;
        ALTER TABLE "AgentProfiles" ADD COLUMN IF NOT EXISTS "RatingAverage" numeric(3,2) NOT NULL DEFAULT 0;
        ALTER TABLE "AgentProfiles" ADD COLUMN IF NOT EXISTS "RatingCount" integer NOT NULL DEFAULT 0;

        ALTER TABLE "PropertyTransactions" ADD COLUMN IF NOT EXISTS "BonusRate" numeric(9,6) NOT NULL DEFAULT 0;
        ALTER TABLE "PropertyTransactions" ADD COLUMN IF NOT EXISTS "BonusAmount" numeric(18,2) NOT NULL DEFAULT 0;
        ALTER TABLE "PropertyTransactions" ADD COLUMN IF NOT EXISTS "AgentTierCode" varchar(30) NULL;

        CREATE TABLE IF NOT EXISTS "AgentPointEntries" (
            "Id" uuid NOT NULL DEFAULT gen_random_uuid() PRIMARY KEY,
            "AgentUserId" uuid NOT NULL,
            "Points" integer NOT NULL,
            "Reason" varchar(40) NOT NULL,
            "ReferenceId" varchar(80) NOT NULL,
            "Note" varchar(300) NULL,
            "CreatedAt" timestamptz NOT NULL DEFAULT now()
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "UX_AgentPointEntries_Agent_Reason_Ref" ON "AgentPointEntries" ("AgentUserId","Reason","ReferenceId");
        CREATE INDEX IF NOT EXISTS "IX_AgentPointEntries_Agent_CreatedAt" ON "AgentPointEntries" ("AgentUserId","CreatedAt");

        CREATE TABLE IF NOT EXISTS "AgentReviews" (
            "Id" uuid NOT NULL DEFAULT gen_random_uuid() PRIMARY KEY,
            "AgentUserId" uuid NOT NULL,
            "BuyerId" uuid NOT NULL,
            "PropertyId" uuid NOT NULL,
            "VisitId" uuid NULL,
            "TransactionId" uuid NULL,
            "Rating" smallint NOT NULL CHECK ("Rating" BETWEEN 1 AND 5),
            "Comment" varchar(500) NULL,
            "IsHidden" boolean NOT NULL DEFAULT false,
            "CreatedAt" timestamptz NOT NULL DEFAULT now()
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "UX_AgentReviews_Buyer_Visit" ON "AgentReviews" ("BuyerId","VisitId") WHERE "VisitId" IS NOT NULL;
        CREATE UNIQUE INDEX IF NOT EXISTS "UX_AgentReviews_Buyer_Tx" ON "AgentReviews" ("BuyerId","TransactionId") WHERE "TransactionId" IS NOT NULL;
        CREATE INDEX IF NOT EXISTS "IX_AgentReviews_Agent" ON "AgentReviews" ("AgentUserId","CreatedAt");
        """;
}

public sealed class AgentTierConfiguration : IEntityTypeConfiguration<AgentTier>
{
    public void Configure(EntityTypeBuilder<AgentTier> builder)
    {
        builder.ToTable("AgentTiers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityByDefaultColumn();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(60).IsRequired();
        builder.Property(x => x.BonusPercent).HasColumnType("numeric(6,3)");
        builder.Property(x => x.Color).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Benefits).HasMaxLength(500);
        builder.Property(x => x.UpdatedAt).HasColumnType("timestamptz");
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class AgentPointEntryConfiguration : IEntityTypeConfiguration<AgentPointEntry>
{
    public void Configure(EntityTypeBuilder<AgentPointEntry> builder)
    {
        builder.ToTable("AgentPointEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ReferenceId).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(300);
        builder.Property(x => x.CreatedAt).HasColumnType("timestamptz");
        builder.HasIndex(x => new { x.AgentUserId, x.Reason, x.ReferenceId }).IsUnique();
    }
}

public sealed class AgentReviewConfiguration : IEntityTypeConfiguration<AgentReview>
{
    public void Configure(EntityTypeBuilder<AgentReview> builder)
    {
        builder.ToTable("AgentReviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Comment).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).HasColumnType("timestamptz");
        builder.HasIndex(x => new { x.AgentUserId, x.CreatedAt });
    }
}
