using ASUDorms.Application.DTOs.Meals;
using System.Threading.Tasks;

namespace ASUDorms.Application.Interfaces
{
    public interface IMealService
    {
        Task<MealScanResultDto> ScanMealAsync(MealScanRequestDto request);
        Task<MealScanResultDto> ScanCombinedMealAsync(MealScanRequestDto request);
        Task<bool> IsTimeValidForMealTypeAsync(int mealTypeId);
        Task<MealSettingsDto> GetMealSettingsAsync();
        Task<bool> UpdateMealSettingsAsync(UpdateMealSettingsDto dto);

        // NEW METHODS for managing all dorm locations
        Task<AllDormLocationSettingsDto> GetAllDormLocationsSettingsAsync();
        Task<bool> UpdateDormLocationMealSettingAsync(UpdateDormLocationMealSettingDto dto);
        Task<bool> BulkUpdateAllDormLocationsAsync(BulkUpdateMealSettingsDto dto);

        // Monthly fee amounts per dorm type (stored in DormLocation)
        Task<bool> UpdateDormLocationMonthlyFeesAsync(UpdateDormLocationMonthlyFeesDto dto);

        /// <summary>
        /// Get all available dorm types for the current dorm location
        /// </summary>
        Task<List<string>> GetAvailableDormTypesAsync();

        /// <summary>
        /// Add a new dorm type with monthly fee for the current dorm location
        /// </summary>
        Task<bool> AddDormTypeAsync(AddDormTypeDto dto);
    }
}