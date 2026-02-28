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
        /// Monthly fee amounts per dorm type (from DormLocationMonthlyFees table)
        /// Key = DormType enum value (1=Regular, 2=Premium, 3=Hotel, etc.)
        /// Value = Monthly fee amount
        /// </summary>
        public Dictionary<int, decimal> MonthlyFees { get; set; } = new();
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
    /// Accepts a dictionary of DormType IDs to fee amounts
    /// The backend will handle creating/updating DormLocationMonthlyFee records
    /// </summary>
    public class UpdateDormLocationMonthlyFeesDto
    {
        public int DormLocationId { get; set; }

        /// <summary>
        /// Dictionary of DormType ID to monthly fee amount
        /// Example: { "1": 500.00, "2": 800.00, "3": 1200.00 }
        /// </summary>
        public Dictionary<int, decimal> MonthlyFees { get; set; } = new();
    }
}