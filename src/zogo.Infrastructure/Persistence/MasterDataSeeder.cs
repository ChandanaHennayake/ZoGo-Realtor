using Microsoft.EntityFrameworkCore;
using zogo.Domain.Entities.Identity;
using zogo.Domain.Entities.Master;

namespace zogo.Infrastructure.Persistence;

public static class MasterDataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        try
        {
            if (!await context.Roles.AnyAsync(r => r.Code == "AGT"))
            {
                var agentRole = Role.Create("AGT", "Agent", true);
                await context.Roles.AddAsync(agentRole);
                await context.SaveChangesAsync();
            }

            if (!await context.Roles.AnyAsync(r => r.Code == "ADM"))
            {
                var adminRole = Role.Create("ADM", "Admin", true);
                await context.Roles.AddAsync(adminRole);
                await context.SaveChangesAsync();
            }

            if (!await context.Roles.AnyAsync(r => r.Code == "SEL"))
            {
                var sellerRole = Role.Create("SEL", "Seller", true);
                await context.Roles.AddAsync(sellerRole);
                await context.SaveChangesAsync();
            }

            if (!await context.Roles.AnyAsync(r => r.Code == "BYR"))
            {
                var buyerRole = Role.Create("BYR", "Buyer", true);
                await context.Roles.AddAsync(buyerRole);
                await context.SaveChangesAsync();
            }

            if (!await context.Features.AnyAsync())
            {
                var features = new[]
                {
                    Feature.Create("POOL", "Swimming Pool", "Outdoors", true, 1),
                    Feature.Create("GARDEN", "Garden", "Outdoors", true, 2),
                    Feature.Create("BALCONY", "Balcony", "General", true, 3),
                    Feature.Create("PARKING", "Parking", "General", true, 4),
                    Feature.Create("SECURITY", "Security", "Safety", true, 5),
                    Feature.Create("CCTV", "CCTV", "Safety", true, 6),
                    Feature.Create("AC", "Air Conditioning", "Comfort", true, 7),
                    Feature.Create("ELEVATOR", "Elevator", "Building", true, 8),
                    Feature.Create("GENERATOR", "Generator", "Utilities", true, 9),
                    Feature.Create("GYM", "Gym", "Fitness", true, 10),
                    Feature.Create("CLUBHOUSE", "Clubhouse", "Community", true, 11),
                    Feature.Create("PLAYGROUND", "Playground", "Community", true, 12),
                    Feature.Create("ROOFTOP", "Rooftop Terrace", "Outdoors", true, 13),
                    Feature.Create("WATERTANK", "Water Tank", "Utilities", true, 14),
                    Feature.Create("SOLAR", "Solar Power", "Utilities", true, 15),
                    Feature.Create("ROAD", "Road Access", "General", true, 16),
                    Feature.Create("FENCED", "Fenced", "Safety", true, 17)
                };
                await context.Features.AddRangeAsync(features);
                await context.SaveChangesAsync();
            }

            if (!await context.Amenities.AnyAsync())
            {
                var amenities = new[]
                {
                    Amenity.Create("POOL", "Swimming Pool", "Leisure", true, 1),
                    Amenity.Create("GYM", "Gym", "Fitness", true, 2),
                    Amenity.Create("SECURITY", "24/7 Security", "Safety", true, 3),
                    Amenity.Create("CLUBHOUSE", "Clubhouse", "Community", true, 4),
                    Amenity.Create("PARKING", "Covered Parking", "Parking", true, 5),
                    Amenity.Create("VISITOR_PARKING", "Visitor Parking", "Parking", true, 6),
                    Amenity.Create("PLAYGROUND", "Play Area", "Community", true, 7),
                    Amenity.Create("POWER_BACKUP", "Power Backup", "Utilities", true, 8),
                    Amenity.Create("ELEVATOR", "Elevator", "Building", true, 9),
                    Amenity.Create("CCTV", "CCTV Surveillance", "Safety", true, 10),
                    Amenity.Create("ROOFTOP", "Rooftop Terrace", "Leisure", true, 11),
                    Amenity.Create("GARDEN", "Garden", "Leisure", true, 12)
                };
                await context.Amenities.AddRangeAsync(amenities);
                await context.SaveChangesAsync();
            }

            if (!await context.ApartmentTypes.AnyAsync())
            {
                var apartmentTypes = new[]
                {
                    ApartmentType.Create("STUDIO", "Studio"),
                    ApartmentType.Create("1BHK", "1 Bedroom"),
                    ApartmentType.Create("2BHK", "2 Bedrooms"),
                    ApartmentType.Create("3BHK", "3 Bedrooms"),
                    ApartmentType.Create("4BHK", "4+ Bedrooms"),
                    ApartmentType.Create("PENTHOUSE", "Penthouse"),
                    ApartmentType.Create("DUPLEX", "Duplex")
                };
                await context.ApartmentTypes.AddRangeAsync(apartmentTypes);
                await context.SaveChangesAsync();
            }

            if (!await context.FurnishingTypes.AnyAsync())
            {
                var furnishingTypes = new[]
                {
                    FurnishingType.Create("UNFURNISHED", "Unfurnished"),
                    FurnishingType.Create("SEMI_FURNISHED", "Semi-Furnished"),
                    FurnishingType.Create("FULLY_FURNISHED", "Fully Furnished")
                };
                await context.FurnishingTypes.AddRangeAsync(furnishingTypes);
                await context.SaveChangesAsync();
            }

            // Seed default Admin user
            await SeedLocalUserAsync(context, "ZoGo", "Admin", "admin@zogo.com", "0770000001", "Admin@12345", "ADM");

            // Seed default Agent user (with AgentProfile & Districts)
            var agentUser = await SeedLocalUserAsync(context, "ZoGo", "Agent", "agent@zogo.com", "0770000002", "Agent@12345", "AGT");
            if (agentUser is not null && !await context.AgentProfiles.AnyAsync(a => a.UserId == agentUser.Id))
            {
                var agentProfile = zogo.Domain.Entities.Agent.AgentProfile.Create(agentUser.Id, 1, true);
                await context.AgentProfiles.AddAsync(agentProfile);
                await context.AgentDistricts.AddRangeAsync(new[]
                {
                    zogo.Domain.Entities.Agent.AgentDistrict.Create(agentProfile.Id, 1),
                    zogo.Domain.Entities.Agent.AgentDistrict.Create(agentProfile.Id, 2)
                });
                await context.SaveChangesAsync();
            }

            // Seed 2 Seller test accounts
            await SeedLocalUserAsync(context, "Kamal", "Seller", "seller1@zogo.com", "0770000003", "Seller@12345", "SEL");
            await SeedLocalUserAsync(context, "Nimal", "Seller", "seller2@zogo.com", "0770000004", "Seller@12345", "SEL");

            // Seed 2 Buyer test accounts
            await SeedLocalUserAsync(context, "Amal", "Buyer", "buyer1@zogo.com", "0770000005", "Buyer@12345", "BYR");
            await SeedLocalUserAsync(context, "Sunil", "Buyer", "buyer2@zogo.com", "0770000006", "Buyer@12345", "BYR");

            // Ensure SystemConfigurations table exists and has initial reference sequence
            await context.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""SystemConfigurations"" (
                    ""Id"" SERIAL PRIMARY KEY,
                    ""ConfigKey"" VARCHAR(100) NOT NULL UNIQUE,
                    ""ConfigValue"" VARCHAR(500) NOT NULL,
                    ""Description"" VARCHAR(250),
                    ""UpdatedAt"" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
                );
            ");

            var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
            var refSeqConfig = await context.SystemConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == "PROPERTY_REFERENCE_SEQUENCE");
            if (refSeqConfig == null)
            {
                var initialConfig = new SystemConfiguration
                {
                    ConfigKey = "PROPERTY_REFERENCE_SEQUENCE",
                    ConfigValue = $"{todayStr}:0",
                    Description = "Daily auto-incrementing reference number sequence for ZOGO listings",
                    UpdatedAt = DateTime.UtcNow
                };
                await context.SystemConfigurations.AddAsync(initialConfig);
                await context.SaveChangesAsync();
            }

            // Ensure Agreements and UserAgreementAcceptances tables exist and seed Buyer & Seller agreements
            await context.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""Agreements"" (
                    ""Id"" UUID PRIMARY KEY,
                    ""Type"" VARCHAR(40) NOT NULL,
                    ""Title"" VARCHAR(200) NOT NULL,
                    ""Version"" VARCHAR(40) NOT NULL,
                    ""Content"" TEXT NOT NULL,
                    ""IsActive"" BOOLEAN NOT NULL DEFAULT TRUE,
                    ""CreatedAt"" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW(),
                    ""UpdatedAt"" TIMESTAMP WITH TIME ZONE NULL
                );
                CREATE TABLE IF NOT EXISTS ""UserAgreementAcceptances"" (
                    ""Id"" UUID PRIMARY KEY,
                    ""UserId"" UUID NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                    ""AgreementId"" UUID NOT NULL REFERENCES ""Agreements""(""Id"") ON DELETE RESTRICT,
                    ""AgreementType"" VARCHAR(40) NOT NULL,
                    ""AgreementVersion"" VARCHAR(40) NOT NULL,
                    ""AcceptedAt"" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW()
                );
            ");

            if (!await context.Agreements.AnyAsync(a => a.Type == "BUYER" && a.IsActive))
            {
                var buyerAgreement = Agreement.Create(
                    "BUYER",
                    "ZoGo Realtor Buyer Platform Agreement",
                    "1.0",
                    "By registering on ZoGo Realtor as a Buyer, you agree to the following terms:\n\n" +
                    "1. Genuine Inquiries: Property interests, visit requests, and document verification requests submitted through the platform represent genuine purchase/rental intent.\n" +
                    "2. Advisor Coordination: All site visits, seller introductions, document checks, and final offer submissions are coordinated through your assigned licensed district Realtor Advisor.\n" +
                    "3. Confidential Records: Seller contact numbers, ownership documents, and survey plans shared during verification may only be used for evaluating the specific property transaction.\n" +
                    "4. Final Offer Binding Terms: When an Advisor records your agreed final offer after completing document checks, it will be presented to the registered Seller for final selection.\n" +
                    "5. Compliance: You agree to provide accurate personal and contact details and follow all applicable Sri Lankan property and anti-fraud laws.");
                await context.Agreements.AddAsync(buyerAgreement);
                await context.SaveChangesAsync();
            }

            if (!await context.Agreements.AnyAsync(a => a.Type == "SELLER" && a.IsActive))
            {
                var sellerAgreement = Agreement.Create(
                    "SELLER",
                    "ZoGo Realtor Seller Listing & Brokerage Agreement",
                    "1.0",
                    "By activating a Seller account on ZoGo Realtor, you agree to the following terms:\n\n" +
                    "1. Ownership & Authority: You confirm that you are the legal owner or authorized representative of every property you list on ZoGo Realtor.\n" +
                    "2. Accurate Listing Details & Approval: All property descriptions, pricing, photos, and legal details must be truthful and pass Admin review before publication.\n" +
                    "3. Advisor Facilitation & Visits: District Realtor Advisors are authorized to coordinate qualified buyer inquiries, arrange property visits, and verify legal documents prior to final offer submission.\n" +
                    "4. Document Verification Stage: When an Advisor requests documents after a completed buyer-seller visit, you agree to upload valid title deeds, survey plans, and supporting certificates promptly.\n" +
                    "5. Final Buyer Selection & Commission: Once you select and accept a final offer in the Offers portal, the property transitions to Sold and agreed platform brokerage terms apply.");
                await context.Agreements.AddAsync(sellerAgreement);
                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MasterDataSeeder] Error during seeding: {ex.Message}");
        }
    }

    private static async Task<User?> SeedLocalUserAsync(
        ApplicationDbContext context,
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        string password,
        string roleCode)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null)
        {
            user = User.Create(firstName, lastName, email, phoneNumber);
            user.MarkEmailAsVerified();
            user.MarkPhoneAsVerified();

            var pwdHash = BCrypt.Net.BCrypt.HashPassword(password, 12);
            var authProvider = UserAuthenticationProvider.CreateLocal(user.Id, email, pwdHash);
            user.AddAuthenticationProvider(authProvider);

            var role = await context.Roles.FirstOrDefaultAsync(r => r.Code == roleCode);
            if (role != null)
            {
                user.AddRole(UserRole.Create(user.Id, role.Id, null));
            }

            await context.Users.AddAsync(user);
            await context.SaveChangesAsync();
            Console.WriteLine($"[MasterDataSeeder] Seeded {roleCode} user ({email}).");
        }

        return user;
    }
}
