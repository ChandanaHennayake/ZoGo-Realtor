-- =====================================================================
-- Property status handling: agent "Mark as Sold" + seller soft removal
-- Additive and idempotent (safe to run more than once).
-- The API runs this same script at startup (PropertyLifecycleSchema.Sql).
--
-- Mapping to the spec:
--   SoldDate      -> existing "SoldAt" column
--   DeletedDate   -> existing "DeletedAt" column
--   IsDeleted     -> new column computed by Postgres from "DeletedAt"
--                    (can never disagree with DeletedAt)
-- =====================================================================

ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "SoldByUserId" uuid NULL;
ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "DeletedByUserId" uuid NULL;
ALTER TABLE "Properties" ADD COLUMN IF NOT EXISTS "IsDeleted" boolean
    GENERATED ALWAYS AS ("DeletedAt" IS NOT NULL) STORED;

-- Public listing/search/map: only live, published properties.
CREATE INDEX IF NOT EXISTS "IX_Properties_Live_Status_District"
    ON "Properties" ("Status", "DistrictId")
    WHERE "DeletedAt" IS NULL;

-- Seller's own listings (includes Sold, excludes removed).
CREATE INDEX IF NOT EXISTS "IX_Properties_Live_Owner"
    ON "Properties" ("OwnerUserId")
    WHERE "DeletedAt" IS NULL;

-- Audit trail for Mark as Sold / Remove property.
CREATE TABLE IF NOT EXISTS "PropertyAuditLogs" (
    "Id"         uuid         NOT NULL DEFAULT gen_random_uuid() PRIMARY KEY,
    "PropertyId" uuid         NOT NULL,
    "Action"     varchar(40)  NOT NULL,
    "UserId"     uuid         NOT NULL,
    "UserRole"   varchar(20)  NULL,
    "Details"    varchar(500) NULL,
    "CreatedAt"  timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS "IX_PropertyAuditLogs_Property_CreatedAt"
    ON "PropertyAuditLogs" ("PropertyId", "CreatedAt");
