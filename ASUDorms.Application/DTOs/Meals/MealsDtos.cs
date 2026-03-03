using System;
using System.Collections.Generic;

namespace ASUDorms.Application.DTOs.Meals
{
    public class MealSettingsDto
    {
        public bool AllowCombinedMealScan { get; set; }
        public string BreakfastDinnerStartTime { get; set; }
        public string BreakfastDinnerEndTime { get; set; }
        public string LunchStartTime { get; set; }
        public string LunchEndTime { get; set; }
        public decimal MissedMealFeeAmount { get; set; }
    }

    public class UpdateMealSettingsDto
    {
        public bool AllowCombinedMealScan { get; set; }
        public string? BreakfastDinnerStartTime { get; set; }
        public string? BreakfastDinnerEndTime { get; set; }
        public string? LunchStartTime { get; set; }
        public string? LunchEndTime { get; set; }
        public decimal? MissedMealFeeAmount { get; set; }
    }

    // DTOs for managing all dorm locations
    public class DormLocationMealSettingsDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public bool AllowCombinedMealScan { get; set; }
        public bool IsActive { get; set; }
        public string BreakfastDinnerStartTime { get; set; }
        public string BreakfastDinnerEndTime { get; set; }
        public string LunchStartTime { get; set; }
        public string LunchEndTime { get; set; }
        public decimal MissedMealFeeAmount { get; set; }

        /// <summary>
        /// Monthly fee amounts per dorm type (from DormTypeConfiguration table)
        /// Key = DormTypeName (e.g., "Regular", "Premium", "Hotel")
        /// Value = Monthly fee amount
        /// </summary>
        public Dictionary<string, decimal> MonthlyFees { get; set; } = new();
    }

    public class AllDormLocationSettingsDto
    {
        public List<DormLocationMealSettingsDto> DormLocations { get; set; }
    }

    public class UpdateDormLocationMealSettingDto
    {
        public int DormLocationId { get; set; }
        public bool AllowCombinedMealScan { get; set; }
    }

    public class BulkUpdateMealSettingsDto
    {
        public bool AllowCombinedMealScan { get; set; }
    }

    /// <summary>
    /// Update monthly fee amounts for a specific dorm location
    /// Accepts a dictionary of DormTypeName to fee amounts
    /// The backend will handle creating/updating DormTypeConfiguration records
    /// </summary>
    public class UpdateDormLocationMonthlyFeesDto
    {
        public int DormLocationId { get; set; }

        /// <summary>
        /// Dictionary of DormTypeName to monthly fee amount
        /// Example: { "Regular": 500.00, "Premium": 800.00, "Hotel": 1200.00 }
        /// </summary>
        public Dictionary<string, decimal> MonthlyFees { get; set; } = new();
    }

    /// <summary>
    /// DTO for adding a new dorm type with monthly fee
    /// </summary>
    public class AddDormTypeDto
    {
        /// <summary>
        /// Name of the new dorm type (e.g., "الفندقي الممتاز")
        /// </summary>
        public string DormTypeName { get; set; }

        /// <summary>
        /// Monthly fee amount for this dorm type
        /// </summary>
        public decimal MonthlyFee { get; set; }
    }
}