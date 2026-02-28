using ASUDorms.Domain.Entities;
using ASUDorms.Domain.Enums;
using ASUDorms.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ASUDorms.Infrastructure.Services
{
    public class DatabaseSeeder
    {
        private readonly ApplicationDbContext _context;

        public DatabaseSeeder(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SeedAsync()
        {
            // Seed Dorm Locations if none exist
            if (!await _context.DormLocations.AnyAsync())
            {
                var locations = new[]
                {
                    new DormLocation { Name = "مدينة طلبة العباسية", Address = "مدينة طلبة العباسية", IsActive = true, AllowCombinedMealScan = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 },
                    new DormLocation { Name = "مدينة طالبات مصر الجديدة", Address = "مدينة طالبات مصر الجديدة", IsActive = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 },
                    new DormLocation { Name = "مدينة نصر 1", Address = "مدينة نصر 1", IsActive = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 },
                    new DormLocation { Name = "مدينة نصر 2", Address = "مدينة نصر 2", IsActive = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 },
                    new DormLocation { Name = "زراعة أ", Address = "زراعة أ", IsActive = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 },
                    new DormLocation { Name = "زراعة ب", Address = "زراعة ب", IsActive = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 },
                    new DormLocation { Name = "الزيتون", Address = "الزيتون", IsActive = true, BreakfastDinnerStartTime = new TimeSpan(17, 0, 0), BreakfastDinnerEndTime = new TimeSpan(21, 0, 0), LunchStartTime = new TimeSpan(13, 0, 0), LunchEndTime = new TimeSpan(21, 0, 0), MissedMealFeeAmount = 0 }
                };

                await _context.DormLocations.AddRangeAsync(locations);
                await _context.SaveChangesAsync();
            }
            else
            {
                // Fix existing rows: if meal times are midnight (00:00), set proper defaults
                var locationsToFix = await _context.DormLocations
                    .Where(d => d.BreakfastDinnerStartTime == TimeSpan.Zero && d.LunchStartTime == TimeSpan.Zero)
                    .ToListAsync();

                if (locationsToFix.Any())
                {
                    foreach (var loc in locationsToFix)
                    {
                        loc.BreakfastDinnerStartTime = new TimeSpan(17, 0, 0);
                        loc.BreakfastDinnerEndTime = new TimeSpan(21, 0, 0);
                        loc.LunchStartTime = new TimeSpan(13, 0, 0);
                        loc.LunchEndTime = new TimeSpan(21, 0, 0);
                    }
                    await _context.SaveChangesAsync();
                    Console.WriteLine($"  ✅ Fixed meal time defaults for {locationsToFix.Count} dorm locations");
                }
            }

            // Seed Users if none exist (Password: Password123)
            if (!await _context.Users.AnyAsync())
            {
                var locations = await _context.DormLocations.ToListAsync();
                var passwordHash = BCrypt.Net.BCrypt.HashPassword("Password123");

                var users = locations.SelectMany(loc => new[]
                {
                    new AppUser
                    {
                        Username = $"reg_location{loc.Id}",
                        PasswordHash = passwordHash,
                        Role = UserRole.Registration,
                        DormLocationId = loc.Id,
                        IsActive = true
                    },
                    new AppUser
                    {
                        Username = $"rest_location{loc.Id}",
                        PasswordHash = passwordHash,
                        Role = UserRole.Restaurant,
                        DormLocationId = loc.Id,
                        IsActive = true
                    }
                }).ToList();

                await _context.Users.AddRangeAsync(users);
                await _context.SaveChangesAsync();
            }
        }
    }
}
