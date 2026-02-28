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

        // Monthly fee amounts per dorm type
        public decimal MonthlyFeeRegular { get; set; }
        public decimal MonthlyFeePremium { get; set; }
        public decimal MonthlyFeeHotel { get; set; }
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
    /// </summary>
    public class UpdateDormLocationMonthlyFeesDto
    {
        public int DormLocationId { get; set; }
        public decimal MonthlyFeeRegular { get; set; }
        public decimal MonthlyFeePremium { get; set; }
        public decimal MonthlyFeeHotel { get; set; }
    }
}