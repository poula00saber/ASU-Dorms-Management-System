using ASUDorms.Application.DTOs.Meals;
using ASUDorms.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ASU_Dorms_Management_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MealsController : ControllerBase
    {
        private readonly IMealService _mealService;
        private readonly ILogger<MealsController> _logger;

        public MealsController(IMealService mealService, ILogger<MealsController> logger)
        {
            _mealService = mealService;
            _logger = logger;
        }

        /// <summary>
        /// Scan a single meal (Breakfast/Dinner OR Lunch)
        /// </summary>
        [HttpPost("scan")]
        [Authorize(Roles = "Restaurant")]
        public async Task<IActionResult> ScanMeal([FromBody] MealScanRequestDto request)
        {
            var nationalIdHash = HashString(request.NationalId);

            _logger.LogInformation("Meal scan request: NationalIdHash={NationalIdHash}, MealType={MealType}",
                nationalIdHash, request.MealTypeId);

            var result = await _mealService.ScanMealAsync(request);

            if (result.Success)
            {
                _logger.LogInformation("Meal scan success: NationalIdHash={NationalIdHash}, MealType={MealType}",
                    nationalIdHash, request.MealTypeId);
                return Ok(result);
            }

            _logger.LogInformation("Meal scan failed: NationalIdHash={NationalIdHash}, MealType={MealType}, Reason={Reason}",
                nationalIdHash, request.MealTypeId, result.Message);
            return BadRequest(result);
        }

        /// <summary>
        /// Scan both meals together (Breakfast/Dinner + Lunch)
        /// Only available during lunch time (1:00 PM - 9:00 PM)
        /// Must be enabled by Registration user
        /// </summary>
        [HttpPost("scan-combined")]
        [Authorize(Roles = "Restaurant")]
        public async Task<IActionResult> ScanCombinedMeal([FromBody] MealScanRequestDto request)
        {
            var nationalIdHash = HashString(request.NationalId);

            _logger.LogInformation("Combined meal scan request: NationalIdHash={NationalIdHash}",
                nationalIdHash);

            var result = await _mealService.ScanCombinedMealAsync(request);

            if (result.Success)
            {
                _logger.LogInformation("Combined meal scan success: NationalIdHash={NationalIdHash}",
                    nationalIdHash);
                return Ok(result);
            }

            _logger.LogInformation("Combined meal scan failed: NationalIdHash={NationalIdHash}, Reason={Reason}",
                nationalIdHash, result.Message);
            return BadRequest(result);
        }

        /// <summary>
        /// Check if current time is valid for a specific meal type
        /// </summary>
        [HttpGet("time-valid/{mealTypeId}")]
        [Authorize(Roles = "Restaurant")]
        public async Task<IActionResult> IsTimeValid(int mealTypeId)
        {
            _logger.LogDebug("Checking time validity: MealType={MealType}", mealTypeId);

            var isValid = await _mealService.IsTimeValidForMealTypeAsync(mealTypeId);

            return Ok(new { isValid });
        }

        /// <summary>
        /// Get meal settings for current dorm location
        /// Used by Restaurant to know if combined scanning is allowed
        /// </summary>
        [HttpGet("settings")]
        [Authorize(Roles = "Restaurant,Registration")]
        public async Task<IActionResult> GetMealSettings()
        {
            _logger.LogDebug("Getting meal settings");

            var settings = await _mealService.GetMealSettingsAsync();

            return Ok(settings);
        }

        /// <summary>
        /// Update meal settings (Registration only)
        /// Controls whether combined meal scanning is allowed
        /// </summary>
        [HttpPut("settings")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> UpdateMealSettings([FromBody] UpdateMealSettingsDto dto)
        {
            _logger.LogInformation("Updating meal settings: AllowCombinedScan={AllowCombinedScan}",
                dto.AllowCombinedMealScan);

            var success = await _mealService.UpdateMealSettingsAsync(dto);

            if (success)
            {
                _logger.LogInformation("Meal settings updated successfully");
                return Ok(new { message = "تم تحديث الإعدادات بنجاح" });
            }

            _logger.LogError("Failed to update meal settings");
            return BadRequest(new { message = "فشل في تحديث الإعدادات" });
        }

        /// <summary>
        /// Get all dorm locations meal settings (Registration only)
        /// </summary>
        [HttpGet("all-locations-settings")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> GetAllDormLocationsSettings()
        {
            _logger.LogDebug("Getting all dorm locations settings");

            var settings = await _mealService.GetAllDormLocationsSettingsAsync();

            return Ok(settings);
        }

        /// <summary>
        /// Update specific dorm location meal setting (Registration only)
        /// </summary>
        [HttpPut("location-setting")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> UpdateDormLocationMealSetting([FromBody] UpdateDormLocationMealSettingDto dto)
        {
            _logger.LogInformation("Updating dorm location setting: DormLocationId={DormLocationId}, AllowCombinedScan={AllowCombinedScan}",
                dto.DormLocationId, dto.AllowCombinedMealScan);

            var success = await _mealService.UpdateDormLocationMealSettingAsync(dto);

            if (success)
            {
                _logger.LogInformation("Dorm location setting updated successfully: DormLocationId={DormLocationId}",
                    dto.DormLocationId);
                return Ok(new { message = "تم تحديث إعدادات الموقع بنجاح" });
            }

            _logger.LogError("Failed to update dorm location setting: DormLocationId={DormLocationId}",
                dto.DormLocationId);
            return BadRequest(new { message = "فشل في تحديث إعدادات الموقع" });
        }

        /// <summary>
        /// Bulk update all dorm locations (Registration only)
        /// </summary>
        [HttpPut("bulk-update-all")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> BulkUpdateAllDormLocations([FromBody] BulkUpdateMealSettingsDto dto)
        {
            _logger.LogInformation("Bulk updating all dorm locations: AllowCombinedScan={AllowCombinedScan}",
                dto.AllowCombinedMealScan);

            var success = await _mealService.BulkUpdateAllDormLocationsAsync(dto);

            if (success)
            {
                _logger.LogInformation("Bulk update completed successfully");
                return Ok(new { message = "تم تحديث جميع المواقع بنجاح" });
            }

            _logger.LogError("Failed to bulk update dorm locations");
            return BadRequest(new { message = "فشل في تحديث المواقع" });
        }

        /// <summary>
        /// Update monthly fee amounts per dorm type for a specific dorm location (Registration only)
        /// </summary>
        [HttpPut("monthly-fees")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> UpdateDormLocationMonthlyFees([FromBody] UpdateDormLocationMonthlyFeesDto dto)
        {
            _logger.LogInformation("Updating monthly fees for DormLocationId={DormLocationId} with {Count} fee types",
                dto.DormLocationId, dto.MonthlyFees?.Count ?? 0);

            var success = await _mealService.UpdateDormLocationMonthlyFeesAsync(dto);

            if (success)
            {
                _logger.LogInformation("Monthly fees updated successfully for DormLocationId={DormLocationId}", dto.DormLocationId);
                return Ok(new { message = "تم تحديث رسوم الإيجار الشهري بنجاح" });
            }

            _logger.LogError("Failed to update monthly fees for DormLocationId={DormLocationId}", dto.DormLocationId);
            return BadRequest(new { message = "فشل في تحديث رسوم الإيجار الشهري" });
        }

        /// <summary>
        /// Get all available dorm types for the current dorm location
        /// Returns list of dorm type names from DormTypeConfiguration
        /// </summary>
        [HttpGet("available-dorm-types")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> GetAvailableDormTypes()
        {
            _logger.LogDebug("Getting available dorm types");

            var dormTypes = await _mealService.GetAvailableDormTypesAsync();

            _logger.LogDebug("Retrieved {Count} available dorm types", dormTypes.Count);
            return Ok(dormTypes);
        }

        /// <summary>
        /// Add a new dorm type with monthly fee for the current dorm location
        /// </summary>
        [HttpPost("add-dorm-type")]
        [Authorize(Roles = "Registration")]
        public async Task<IActionResult> AddDormType([FromBody] AddDormTypeDto dto)
        {
            _logger.LogInformation("Adding new dorm type: DormTypeName={DormTypeName}, MonthlyFee={MonthlyFee}",
                dto.DormTypeName, dto.MonthlyFee);

            if (string.IsNullOrWhiteSpace(dto.DormTypeName))
            {
                return BadRequest(new { message = "اسم نوع السكن مطلوب" });
            }

            if (dto.MonthlyFee < 0)
            {
                return BadRequest(new { message = "الرسوم الشهرية لا يمكن أن تكون سالبة" });
            }

            var success = await _mealService.AddDormTypeAsync(dto);

            if (success)
            {
                _logger.LogInformation("Dorm type added successfully: DormTypeName={DormTypeName}", dto.DormTypeName);
                return Ok(new { message = $"تم إضافة نوع السكن '{dto.DormTypeName}' بنجاح" });
            }

            _logger.LogError("Failed to add dorm type: DormTypeName={DormTypeName}", dto.DormTypeName);
            return BadRequest(new { message = "فشل في إضافة نوع السكن" });
        }

        private string HashString(string input)
        {
            if (string.IsNullOrEmpty(input)) return "null";

            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
            return Convert.ToBase64String(bytes)[..8];
        }
    }
}