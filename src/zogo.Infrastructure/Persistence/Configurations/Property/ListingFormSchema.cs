namespace zogo.Infrastructure.Persistence.Configurations.Property;

/// <summary>
/// Listing form v2 (house / apartment / land, sell and rent). Idempotent: safe to run on every start.
/// - ApartmentDetails becomes the details row for every property type (land size, floors, road width, car porch, "add more" extras).
/// - Rental terms on PropertyFinancials, "Other" ownership text on PropertyLegalDetails.
/// - Nearby facilities with a distance band (1 / 2 / 5 km).
/// - Feature / amenity lists reorganised to match the listing form, furnishing items tagged by level.
/// - Simple reference numbers: one running counter, letter by property type (H-1001, A-1002 …).
/// </summary>
public static class ListingFormSchema
{
    public const string Sql = """
        -- ---------- details for every property type ----------
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "LandSize" numeric(12,2) NULL;
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "LandSizeUnit" smallint NULL;        -- 1 perches, 2 acres
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "NumberOfFloors" smallint NULL;
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "RoadWidth" numeric(8,2) NULL;
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "RoadWidthUnit" smallint NULL;       -- 1 feet, 2 metres
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "CarPorchSlots" smallint NOT NULL DEFAULT 0;
        ALTER TABLE "ApartmentDetails" ADD COLUMN IF NOT EXISTS "ExtraItems" text NULL;              -- JSON object: list name to item names

        -- ---------- rental terms ----------
        ALTER TABLE "PropertyFinancials" ADD COLUMN IF NOT EXISTS "SecurityDeposit" numeric(14,2) NULL;
        ALTER TABLE "PropertyFinancials" ADD COLUMN IF NOT EXISTS "MinRentalPeriod" smallint NULL;
        ALTER TABLE "PropertyFinancials" ADD COLUMN IF NOT EXISTS "MinRentalPeriodUnit" smallint NULL; -- 1 weeks, 2 months, 3 years
        ALTER TABLE "PropertyFinancials" ADD COLUMN IF NOT EXISTS "AvailableFrom" date NULL;

        -- ---------- photo groups (bedroom, kitchen, outdoor...) and video tour ----------
        ALTER TABLE "PropertyMedia" ADD COLUMN IF NOT EXISTS "Category" varchar(30);

        -- ---------- "Other" ownership ----------
        ALTER TABLE "PropertyLegalDetails" ADD COLUMN IF NOT EXISTS "OwnershipOtherText" varchar(200) NULL;

        -- ---------- nearby facilities with distance ----------
        CREATE TABLE IF NOT EXISTS "PropertyNearbyFacilities" (
            "PropertyId" uuid NOT NULL REFERENCES "Properties" ("Id") ON DELETE CASCADE,
            "FeatureId" integer NOT NULL REFERENCES "Features" ("Id") ON DELETE CASCADE,
            "DistanceKm" smallint NOT NULL CHECK ("DistanceKm" IN (1, 2, 5)),
            PRIMARY KEY ("PropertyId", "FeatureId")
        );

        -- ---------- furnishing level tag (bit mask: 1 semi, 2 fully, 4 luxury) ----------
        ALTER TABLE "Features" ADD COLUMN IF NOT EXISTS "FurnishingLevels" smallint NULL;

        -- keep identity sequences ahead of rows that were inserted with explicit ids
        SELECT setval(pg_get_serial_sequence('"Features"', 'Id'), GREATEST((SELECT COALESCE(MAX("Id"), 1) FROM "Features"), 1));
        SELECT setval(pg_get_serial_sequence('"Amenities"', 'Id'), GREATEST((SELECT COALESCE(MAX("Id"), 1) FROM "Amenities"), 1));

        -- ---------- feature lists ----------
        DROP TABLE IF EXISTS pg_temp._seed_features;
        CREATE TEMP TABLE _seed_features (code text, name text, category text, ord int, levels smallint);
        INSERT INTO _seed_features VALUES
        -- outdoor (house, villa, bungalow, commercial)
        ('GARDEN','Landscaped garden','Outdoor',1,NULL),
        ('OUT_LAWN','Lawn','Outdoor',2,NULL),
        ('OUT_VERANDA','Veranda','Outdoor',3,NULL),
        ('OUT_ROOF_TOP','Roof top','Outdoor',4,NULL),
        ('OUT_POOL','Swimming pool','Outdoor',5,NULL),
        ('OUT_WATER_SUPPLY','Water supply','Outdoor',6,NULL),
        ('OUT_WELL_WATER','Well water','Outdoor',7,NULL),
        ('OUT_BOUNDARY_WALL','Boundary wall','Outdoor',8,NULL),
        ('OUT_ROLLER_DOOR','Roller door','Outdoor',9,NULL),
        ('OUT_SOLAR','Solar power','Outdoor',10,NULL),
        -- land
        ('LAND_BOUNDARY_WALL','Boundary wall','LandFeature',1,NULL),
        ('LAND_WATER','Water supply','LandFeature',2,NULL),
        ('LAND_WELL','Well water','LandFeature',3,NULL),
        ('LAND_ELECTRICITY','Electricity connection','LandFeature',4,NULL),
        ('LAND_CORNER','Corner plot','LandFeature',5,NULL),
        ('LAND_FLAT','Flat land','LandFeature',6,NULL),
        ('LAND_MAIN_ROAD','Facing the main road','LandFeature',7,NULL),
        -- rent: suitable for
        ('SUIT_FAMILY','Family','SuitableFor',1,NULL),
        ('SUIT_PROFESSIONALS','Working professionals','SuitableFor',2,NULL),
        ('SUIT_COUPLES','Couples','SuitableFor',3,NULL),
        ('SUIT_STUDENTS','Students','SuitableFor',4,NULL),
        ('SUIT_COMPANY_STAFF','Company staff','SuitableFor',5,NULL),
        ('SUIT_FOREIGNERS','Foreigners','SuitableFor',6,NULL),
        ('SUIT_HOLIDAY','Holiday rental','SuitableFor',7,NULL),
        -- nearby facilities (distance saved per listing)
        ('NEAR_SCHOOL','School','NearbyFacility',1,NULL),
        ('NEAR_INTL_SCHOOL','International school','NearbyFacility',2,NULL),
        ('NEAR_HOSPITAL','Hospital','NearbyFacility',3,NULL),
        ('NEAR_SUPERMARKET','Supermarket','NearbyFacility',4,NULL),
        ('NEAR_BANK','Bank','NearbyFacility',5,NULL),
        ('NEAR_BUS_ROUTE','Bus route','NearbyFacility',6,NULL),
        ('NEAR_RAILWAY','Railway station','NearbyFacility',7,NULL),
        ('NEAR_HIGHWAY','Highway access','NearbyFacility',8,NULL),
        ('NEAR_MALL','Shopping mall','NearbyFacility',9,NULL),
        -- layouts (each code has a small floor-plan picture in the app)
        ('OPEN_PLAN','Open-plan living & dining, separate kitchen','LivingDiningLayout',1,NULL),
        ('SEPARATE_LIVING','Open-plan dining & kitchen, separate living room','LivingDiningLayout',2,NULL),
        ('SEPARATE_DINING_LIVING','Separate living, dining & kitchen','LivingDiningLayout',3,NULL),
        ('OPEN_CONCEPT_ALL','Open-plan living, dining & kitchen','LivingDiningLayout',4,NULL),
        -- kitchen types
        ('OPEN_KITCHEN','Open kitchen','KitchenType',1,NULL),
        ('CLOSED_KITCHEN','Closed kitchen','KitchenType',2,NULL),
        ('ISLAND_KITCHEN','Island kitchen','KitchenType',3,NULL),
        ('DRY_KITCHEN','Dry kitchen','KitchenType',4,NULL),
        ('WET_KITCHEN','Wet kitchen','KitchenType',5,NULL),
        -- furnishing: living & bedrooms
        ('BEDS','Beds','Furniture',1,1),
        ('DINING_TABLE','Dining table','Furniture',2,1),
        ('WARDROBES','Wardrobe','Furniture',3,1),
        ('CURTAIN_RODS','Curtain rods','Furniture',4,1),
        ('BEDS_MATTRESSES','Beds & mattresses','Furniture',10,2),
        ('SOFA_SET','Sofa set & coffee table','Furniture',11,2),
        ('DINING_SET','Dining table & chairs','Furniture',12,2),
        ('CURTAINS_BLINDS','Curtains & blinds','Furniture',13,2),
        ('TV_UNIT','TV stand & cabinets','Furniture',14,2),
        ('DRESSING_TABLE','Dressing table','Furniture',15,2),
        ('PREMIUM_BEDS','Premium beds & mattresses','Furniture',20,4),
        ('LUXURY_SOFA','Luxury sofa set & coffee table','Furniture',21,4),
        ('PREMIUM_DINING','Premium dining furniture','Furniture',22,4),
        ('DESIGNER_CURTAINS','Designer curtains & automated blinds','Furniture',23,4),
        ('DESIGNER_BEDSIDE','Designer bedside tables','Furniture',24,4),
        ('PREMIUM_TV_LOUNGE','Premium TV lounge','Furniture',25,4),
        ('PREMIUM_DRESSING','Premium dressing table','Furniture',26,4),
        -- furnishing: kitchen
        ('PANTRY_CUPBOARD','Pantry cupboard','KitchenAppliance',1,3),
        ('KITCHEN_SINK','Kitchen sink & fittings','KitchenAppliance',2,1),
        ('FITTED_KITCHEN','Complete fitted kitchen','KitchenAppliance',10,2),
        ('REFRIGERATOR','Refrigerator','KitchenAppliance',11,2),
        ('MICROWAVE','Microwave oven','KitchenAppliance',12,2),
        ('COOKER','Cooker','KitchenAppliance',13,2),
        ('OVEN','Oven','KitchenAppliance',14,2),
        ('DISHWASHER','Dishwasher','KitchenAppliance',15,2),
        ('EXTRACTOR_HOOD','Extractor hood','KitchenAppliance',16,2),
        ('DESIGNER_KITCHEN','Designer modular kitchen','KitchenAppliance',20,4),
        ('PREMIUM_FRIDGE','Premium refrigerator','KitchenAppliance',21,4),
        ('BUILTIN_MICROWAVE','Built-in microwave oven','KitchenAppliance',22,4),
        ('PREMIUM_EXTRACTOR','Premium extractor system','KitchenAppliance',23,4),
        ('BUILTIN_DISHWASHER','Built-in dishwasher','KitchenAppliance',24,4),
        ('PREMIUM_COUNTERTOPS','Premium countertops & finishes','KitchenAppliance',25,4),
        ('PREMIUM_COOKER','Premium 4-burner cooker','KitchenAppliance',26,4),
        -- furnishing: laundry
        ('LAUNDRY_SPACE','Laundry area','LaundryAppliance',1,1),
        ('WATER_CONNECTION','Water connection','LaundryAppliance',2,1),
        ('WASHING_MACHINE','Washing machine','LaundryAppliance',10,2),
        ('DRYING_RACKS','Clothes drying racks','LaundryAppliance',11,2),
        ('IRON_BOARD','Iron & ironing board','LaundryAppliance',12,2),
        ('DRYER','Dryer','LaundryAppliance',13,2),
        ('PREMIUM_WASHER_DRYER','Premium washing machine & dryer','LaundryAppliance',20,4),
        ('BUILTIN_LAUNDRY_CABINETS','Built-in laundry cabinetry','LaundryAppliance',21,4),
        ('STEAM_IRONING','Steam ironing system','LaundryAppliance',22,4),
        ('LAUNDRY_ROOM','Dedicated laundry room','LaundryAppliance',23,4),
        ('AUTO_DRYING','Automated drying system','LaundryAppliance',24,4),
        -- furnishing: comfort, electronics & smart
        ('CEILING_FANS','Ceiling fans','ComfortElectronics',1,1),
        ('LIGHT_FITTINGS','Light fittings','ComfortElectronics',2,1),
        ('ELECTRICAL_FITTINGS','Electrical fittings','ComfortElectronics',3,1),
        ('AIR_CONDITIONING','Air conditioning','ComfortElectronics',4,3),
        ('TELEVISION','Television','ComfortElectronics',10,2),
        ('HOT_WATER','Water heaters','ComfortElectronics',11,2),
        ('SECURITY_CAMERAS','Security cameras','ComfortElectronics',12,2),
        ('WIFI_INFRA','Wi-Fi infrastructure','ComfortElectronics',13,2),
        ('CENTRAL_AC','Central air conditioning','ComfortElectronics',20,4),
        ('SMART_TV','Smart TV','ComfortElectronics',21,4),
        ('SMART_WATER_HEATER','Smart water heater','ComfortElectronics',22,4),
        ('ADVANCED_CCTV','Advanced CCTV system','ComfortElectronics',23,4),
        ('AUTO_CURTAINS','Automated curtains','ComfortElectronics',24,4),
        ('AUTO_LIGHTING','Automated lighting','ComfortElectronics',25,4),
        ('HOME_THEATRE','Home theatre system','ComfortElectronics',26,4),
        ('PREMIUM_SOUND','Premium sound system','ComfortElectronics',27,4),
        ('PREMIUM_FANS','Premium ceiling fans','ComfortElectronics',28,4);

        UPDATE "Features" f
           SET "Name" = s.name, "Category" = s.category, "DisplayOrder" = s.ord, "FurnishingLevels" = s.levels, "IsActive" = true
          FROM _seed_features s
         WHERE f."Code" = s.code;

        INSERT INTO "Features" ("Code", "Name", "Category", "IsActive", "DisplayOrder", "FurnishingLevels")
        SELECT s.code, s.name, s.category, true, s.ord, s.levels
          FROM _seed_features s
         WHERE NOT EXISTS (SELECT 1 FROM "Features" f WHERE f."Code" = s.code);

        -- pantry was crossed out of the kitchen types
        UPDATE "Features" SET "IsActive" = false WHERE "Code" = 'PANTRY';

        -- ---------- apartment building facilities ----------
        DROP TABLE IF EXISTS pg_temp._seed_amenities;
        CREATE TEMP TABLE _seed_amenities (code text, name text, category text, ord int);
        INSERT INTO _seed_amenities VALUES
        ('LIFT_ELEVATOR','Lift','Basic',1),
        ('PARKING','Parking','Basic',2),
        ('VISITOR_PARKING','Visitor parking','Basic',3),
        ('WHEELCHAIR_ACCESS','Wheelchair access','Basic',4),
        ('RECEPTION','Reception','Basic',5),
        ('EV_CHARGING','EV charging','Basic',6),
        ('WATER_SUPPLY','24-hour water supply','Utilities',1),
        ('ELECTRICITY','Electricity','Utilities',2),
        ('BACKUP_GENERATOR','Backup generator','Utilities',3),
        ('GAS','Gas','Utilities',4),
        ('WIFI','Wi-Fi','Utilities',5),
        ('SECURITY_24_7','24/7 security','Security',1),
        ('CCTV','CCTV','Security',2),
        ('ACCESS_CONTROL','Access control','Security',3),
        ('FIRE_SAFETY','Fire safety','Security',4),
        ('EMERGENCY_EXIT','Emergency exit','Security',5),
        ('SWIMMING_POOL','Swimming pool','Lifestyle',1),
        ('GYM','Gym','Lifestyle',2),
        ('GARDEN','Garden','Lifestyle',3),
        ('KIDS_PLAY_AREA','Children''s play area','Lifestyle',4),
        ('PET_AREA','Pets area','Lifestyle',5),
        ('LAUNDRY_FACILITY','Laundry','Convenience',1),
        ('HOUSEKEEPING','Housekeeping','Convenience',2),
        ('ATM_FACILITY','ATM','Convenience',3),
        ('SUPERMARKET','Supermarket','Convenience',4),
        ('CAFETERIA','Cafeteria','Convenience',5),
        ('PHARMACY','Pharmacy','Convenience',6),
        ('RESTAURANT','Restaurant','Convenience',7),
        ('ROOFTOP_AREA','Rooftop lounge','Premium',1),
        ('SPA_SAUNA','Sauna / spa','Premium',2),
        ('STEAM_ROOM','Steam room','Premium',3),
        ('FUNCTION_HALL','Function hall','Premium',4),
        ('CLUB_HOUSE','Club house','Premium',5),
        ('CINEMA_THEATRE','Cinema / theatre','Premium',6),
        ('CO_WORKING_SPACE','Co-working space','Premium',7);

        UPDATE "Amenities" a
           SET "Name" = s.name, "Category" = s.category, "DisplayOrder" = s.ord, "IsActive" = true
          FROM _seed_amenities s
         WHERE a."Code" = s.code;

        INSERT INTO "Amenities" ("Code", "Name", "Category", "IsActive", "DisplayOrder")
        SELECT s.code, s.name, s.category, true, s.ord
          FROM _seed_amenities s
         WHERE NOT EXISTS (SELECT 1 FROM "Amenities" a WHERE a."Code" = s.code);

        -- duplicates of items above
        UPDATE "Amenities" SET "IsActive" = false
         WHERE "Code" IN ('BACKUP_POWER','SECURITY','ELEVATOR','PLAYGROUND','LOUNGE_AREA','SKY_LOUNGE');

        DROP TABLE IF EXISTS pg_temp._seed_features;
        DROP TABLE IF EXISTS pg_temp._seed_amenities;

        -- ---------- simple reference numbers ----------
        INSERT INTO "SystemConfigurations" ("ConfigKey", "ConfigValue", "Description", "UpdatedAt")
        SELECT 'PROPERTY_REF_COUNTER', '1000', 'Last used listing number. New listings get a type letter and the next number, e.g. H-1001.', now()
         WHERE NOT EXISTS (SELECT 1 FROM "SystemConfigurations" WHERE "ConfigKey" = 'PROPERTY_REF_COUNTER');
        """;
}
