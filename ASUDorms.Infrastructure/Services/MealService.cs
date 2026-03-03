using ASUDorms.Application.DTOs.Meals;
using ASUDorms.Application.Interfaces;
using ASUDorms.Domain.Entities;
using ASUDorms.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ASUDorms.Infrastructure.Services
{
    public class MealService : IMealService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuthService _authService;
        private readonly ILogger<MealService> _logger;

        public MealService(IUnitOfWork unitOfWork, IAuthService authService, ILogger<MealService> logger)
        {
            _unitOfWork = unitOfWork;
            _authService = authService;
            _logger = logger;
        }

        public async Task<MealScanResultDto> ScanCombinedMealAsync(MealScanRequestDto request)
        {
            var nationalIdHash = HashString(request.NationalId);

            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();
            var currentUserId = _authService.GetCurrentUserId();
            var today = DateTime.Today;
            var now = DateTime.Now;

            // Check if combined meal scanning is allowed for this dorm location
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);
            if (dormLocation == null || !dormLocation.AllowCombinedMealScan)
            {
                _logger.LogWarning("Combined scan not allowed: DormLocationId={DormLocationId}, NationalIdHash={NationalIdHash}",
                    dormLocationId, nationalIdHash);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "المسح المجمع للوجبات غير مسموح به في هذا السكن"
                };
            }

            // Find student by national ID
            var student = await _unitOfWork.Students.Query()
                .Where(s => s.NationalId == request.NationalId)
                .FirstOrDefaultAsync();

            if (student == null)
            {
                _logger.LogWarning("Student not found: NationalIdHash={NationalIdHash}", nationalIdHash);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "لم يتم العثور على الطالب"
                };
            }

            if (student.IsDeleted)
            {
                _logger.LogWarning("Student account inactive: StudentId={StudentId}, NationalIdHash={NationalIdHash}",
                    student.StudentId, nationalIdHash);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "حساب الطالب غير نشط",
                    Student = MapToStudentDto(student)
                };
            }

            if (student.DormLocationId != dormLocationId)
            {
                _logger.LogWarning("Wrong dorm location: StudentId={StudentId}, StudentDormLocation={StudentDormLocation}, CurrentDormLocation={CurrentDormLocation}",
                    student.StudentId, student.DormLocationId, dormLocationId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "الطالب لا ينتمي لهذا السكن",
                    Student = MapToStudentDto(student)
                };
            }

            // Check if time is valid for combined meal (use dynamic lunch time from settings)
            var currentTime = now.TimeOfDay;
            var startTime = dormLocation.LunchStartTime;
            var endTime = dormLocation.LunchEndTime;

            if (currentTime < startTime || currentTime > endTime)
            {
                _logger.LogWarning("Combined scan outside allowed time: CurrentTime={CurrentTime}, StudentId={StudentId}",
                    currentTime, student.StudentId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = $"المسح المجمع متاح فقط من {FormatTime(startTime)} إلى {FormatTime(endTime)}",
                    Student = MapToStudentDto(student)
                };
            }

            // Check if student is on holiday today
            var isOnHoliday = await _unitOfWork.Holidays.Query()
                .AnyAsync(h => h.StudentNationalId == student.NationalId &&
                              h.StartDate.Date <= today &&
                              h.EndDate.Date >= today &&
                              !h.IsDeleted);

            if (isOnHoliday)
            {
                _logger.LogInformation("Student on holiday: StudentId={StudentId}", student.StudentId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "الطالب في إجازة",
                    Student = MapToStudentDto(student)
                };
            }

            // Payment and Exemption Logic
            if (student.HasOutstandingPayment)
            {
                if (!student.IsExemptFromFees)
                {
                    // Check global exemption first
                    var hasGlobalExemption = dormLocation.HasGlobalExemption &&
                        dormLocation.GlobalExemptionStartDate.HasValue &&
                        dormLocation.GlobalExemptionEndDate.HasValue &&
                        dormLocation.GlobalExemptionStartDate.Value.Date <= today &&
                        dormLocation.GlobalExemptionEndDate.Value.Date >= today;

                    if (!hasGlobalExemption)
                    {
                        var hasValidExemption = await _unitOfWork.PaymentExemptions.Query()
                            .AnyAsync(pe => pe.StudentNationalId == student.NationalId &&
                                           pe.IsActive &&
                                           pe.StartDate.Date <= today &&
                                           pe.EndDate.Date >= today);

                        if (!hasValidExemption)
                        {
                            _logger.LogWarning("Outstanding payment: StudentId={StudentId}", student.StudentId);
                            return new MealScanResultDto
                            {
                                Success = false,
                                Message = "يوجد مستحقات مالية معلقة - يرجى مراجعة الإدارة",
                                Student = MapToStudentDto(student)
                            };
                        }
                    }
                    else
                    {
                        _logger.LogDebug("Global exemption active for DormLocationId={DormLocationId}, allowing student {StudentId}",
                            dormLocationId, student.StudentId);
                    }
                }
            }

            // Check if student already received meals today
            // IgnoreQueryFilters to bypass the DormLocationId tenant filter
            var existingTransactions = await _unitOfWork.MealTransactions.Query()
                .IgnoreQueryFilters()
                .Where(mt => mt.StudentNationalId == student.NationalId &&
                           mt.DormLocationId == dormLocationId &&
                           !mt.IsDeleted &&
                           mt.Date.Date == today)
                .ToListAsync();

            var hasBreakfastDinner = existingTransactions.Any(mt => mt.MealTypeId == 1);
            var hasLunch = existingTransactions.Any(mt => mt.MealTypeId == 2);

            if (hasBreakfastDinner && hasLunch)
            {
                _logger.LogInformation("All meals already received: StudentId={StudentId}", student.StudentId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "تم تناول جميع الوجبات بالفعل اليوم",
                    Student = MapToStudentDto(student, existingTransactions.First().Date)
                };
            }

            // Create meal transactions for both meals
            var transactionsCreated = 0;

            if (!hasBreakfastDinner)
            {
                var breakfastDinnerTransaction = new MealTransaction
                {
                    StudentNationalId = student.NationalId,
                    StudentId = student.StudentId,
                    MealTypeId = 1,
                    Date = now,
                    DormLocationId = dormLocationId,
                    ScannedByUserId = currentUserId,
                    Time = now.TimeOfDay
                };
                await _unitOfWork.MealTransactions.AddAsync(breakfastDinnerTransaction);
                transactionsCreated++;
            }

            if (!hasLunch)
            {
                var lunchTransaction = new MealTransaction
                {
                    StudentNationalId = student.NationalId,
                    StudentId = student.StudentId,
                    MealTypeId = 2,
                    Date = now,
                    DormLocationId = dormLocationId,
                    ScannedByUserId = currentUserId,
                    Time = now.TimeOfDay
                };
                await _unitOfWork.MealTransactions.AddAsync(lunchTransaction);
                transactionsCreated++;
            }

            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Combined scan saved {Count} transactions for StudentId={StudentId}",
                transactionsCreated, student.StudentId);

            var message = transactionsCreated == 2
                ? "تم مسح الوجبتين بنجاح (الإفطار/العشاء + الغداء)"
                : transactionsCreated == 1 && !hasBreakfastDinner
                    ? "تم مسح الإفطار/العشاء بنجاح (الغداء تم مسحه مسبقاً)"
                    : "تم مسح الغداء بنجاح (الإفطار/العشاء تم مسحه مسبقاً)";

            return new MealScanResultDto
            {
                Success = true,
                Message = message,
                Student = MapToStudentDto(student, now)
            };
        }

        public async Task<MealScanResultDto> ScanMealAsync(MealScanRequestDto request)
        {
            var nationalIdHash = HashString(request.NationalId);

            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();
            var currentUserId = _authService.GetCurrentUserId();
            var today = DateTime.Today;
            var now = DateTime.Now;

            // Find student by national ID
            var student = await _unitOfWork.Students.Query()
                .Where(s => s.NationalId == request.NationalId)
                .FirstOrDefaultAsync();

            if (student == null)
            {
                _logger.LogWarning("Student not found: NationalIdHash={NationalIdHash}", nationalIdHash);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "لم يتم العثور على الطالب"
                };
            }

            if (student.IsDeleted)
            {
                _logger.LogWarning("Student account inactive: StudentId={StudentId}, NationalIdHash={NationalIdHash}",
                    student.StudentId, nationalIdHash);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "حساب الطالب غير نشط",
                    Student = MapToStudentDto(student)
                };
            }

            if (student.DormLocationId != dormLocationId)
            {
                _logger.LogWarning("Wrong dorm location: StudentId={StudentId}, StudentDormLocation={StudentDormLocation}, CurrentDormLocation={CurrentDormLocation}",
                    student.StudentId, student.DormLocationId, dormLocationId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "الطالب لا ينتمي لهذا السكن",
                    Student = MapToStudentDto(student)
                };
            }

            // Use dynamic time validation
            if (!await IsTimeValidForMealTypeAsync(request.MealTypeId))
            {
                _logger.LogWarning("Meal time invalid: MealType={MealType}, StudentId={StudentId}",
                    request.MealTypeId, student.StudentId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "خارج أوقات الوجبة",
                    Student = MapToStudentDto(student)
                };
            }

            // Check if student is on holiday today
            var isOnHoliday = await _unitOfWork.Holidays.Query()
                .AnyAsync(h => h.StudentNationalId == student.NationalId &&
                              h.StartDate.Date <= today &&
                              h.EndDate.Date >= today &&
                              !h.IsDeleted);

            if (isOnHoliday)
            {
                _logger.LogInformation("Student on holiday: StudentId={StudentId}", student.StudentId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "الطالب في إجازة",
                    Student = MapToStudentDto(student)
                };
            }

            // Payment and Exemption Logic
            if (student.HasOutstandingPayment)
            {
                if (!student.IsExemptFromFees)
                {
                    // Check global exemption first
                    var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);
                    var hasGlobalExemption = dormLocation != null &&
                        dormLocation.HasGlobalExemption &&
                        dormLocation.GlobalExemptionStartDate.HasValue &&
                        dormLocation.GlobalExemptionEndDate.HasValue &&
                        dormLocation.GlobalExemptionStartDate.Value.Date <= today &&
                        dormLocation.GlobalExemptionEndDate.Value.Date >= today;

                    if (!hasGlobalExemption)
                    {
                        var hasValidExemption = await _unitOfWork.PaymentExemptions.Query()
                            .AnyAsync(pe => pe.StudentNationalId == student.NationalId &&
                                           pe.IsActive &&
                                           pe.StartDate.Date <= today &&
                                           pe.EndDate.Date >= today);

                        if (!hasValidExemption)
                        {
                            _logger.LogWarning("Outstanding payment: StudentId={StudentId}", student.StudentId);
                            return new MealScanResultDto
                            {
                                Success = false,
                                Message = "يوجد مستحقات مالية معلقة - يرجى مراجعة الإدارة",
                                Student = MapToStudentDto(student)
                            };
                        }
                    }
                    else
                    {
                        _logger.LogDebug("Global exemption active for DormLocationId={DormLocationId}, allowing student {StudentId}",
                            dormLocationId, student.StudentId);
                    }
                }
            }

            // Check if student already received this meal today
            var previousTransaction = await _unitOfWork.MealTransactions.Query()
                .IgnoreQueryFilters()
                .Where(mt => mt.StudentNationalId == student.NationalId &&
                           mt.MealTypeId == request.MealTypeId &&
                           mt.DormLocationId == dormLocationId &&
                           !mt.IsDeleted &&
                           mt.Date.Date == today)
                .FirstOrDefaultAsync();

            if (previousTransaction != null)
            {
                _logger.LogInformation("Meal already received: StudentId={StudentId}, MealType={MealType}",
                    student.StudentId, request.MealTypeId);
                return new MealScanResultDto
                {
                    Success = false,
                    Message = "تم تناول هذه الوجبة بالفعل اليوم",
                    Student = MapToStudentDto(student, previousTransaction.Date)
                };
            }

            // Create meal transaction
            var mealTransaction = new MealTransaction
            {
                StudentNationalId = student.NationalId,
                StudentId = student.StudentId,
                MealTypeId = request.MealTypeId,
                Date = now,
                DormLocationId = dormLocationId,
                ScannedByUserId = currentUserId,
                Time = now.TimeOfDay
            };

            await _unitOfWork.MealTransactions.AddAsync(mealTransaction);
            await _unitOfWork.SaveChangesAsync();

            return new MealScanResultDto
            {
                Success = true,
                Message = "تم مسح الوجبة بنجاح",
                Student = MapToStudentDto(student, now)
            };
        }

        public async Task<bool> IsTimeValidForMealTypeAsync(int mealTypeId)
        {
            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);
            var currentTime = DateTime.Now.TimeOfDay;

            if (dormLocation == null) return false;

            if (mealTypeId == 1)
            {
                return currentTime >= dormLocation.BreakfastDinnerStartTime && currentTime <= dormLocation.BreakfastDinnerEndTime;
            }

            if (mealTypeId == 2)
            {
                return currentTime >= dormLocation.LunchStartTime && currentTime <= dormLocation.LunchEndTime;
            }

            return false;
        }

        public async Task<MealSettingsDto> GetMealSettingsAsync()
        {
            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);

            return new MealSettingsDto
            {
                AllowCombinedMealScan = dormLocation?.AllowCombinedMealScan ?? false,
                // If combined meal scanning is enabled, use LunchStartTime and LunchEndTime for the combined meal times
                // If combined meal scanning is disabled, use all 4 fields separately
                BreakfastDinnerStartTime = FormatTime(dormLocation?.BreakfastDinnerStartTime ?? new TimeSpan(17, 0, 0)),
                BreakfastDinnerEndTime = FormatTime(dormLocation?.BreakfastDinnerEndTime ?? new TimeSpan(21, 0, 0)),
                LunchStartTime = FormatTime(dormLocation?.LunchStartTime ?? new TimeSpan(13, 0, 0)),
                LunchEndTime = FormatTime(dormLocation?.LunchEndTime ?? new TimeSpan(21, 0, 0)),
                MissedMealFeeAmount = dormLocation?.MissedMealFeeAmount ?? 0
            };
        }

        public async Task<bool> UpdateMealSettingsAsync(UpdateMealSettingsDto dto)
        {
            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);

            if (dormLocation == null)
            {
                _logger.LogError("Dorm location not found: DormLocationId={DormLocationId}", dormLocationId);
                return false;
            }

            dormLocation.AllowCombinedMealScan = dto.AllowCombinedMealScan;

            if (dto.BreakfastDinnerStartTime != null)
                dormLocation.BreakfastDinnerStartTime = TimeSpan.Parse(dto.BreakfastDinnerStartTime);
            if (dto.BreakfastDinnerEndTime != null)
                dormLocation.BreakfastDinnerEndTime = TimeSpan.Parse(dto.BreakfastDinnerEndTime);
            if (dto.LunchStartTime != null)
                dormLocation.LunchStartTime = TimeSpan.Parse(dto.LunchStartTime);
            if (dto.LunchEndTime != null)
                dormLocation.LunchEndTime = TimeSpan.Parse(dto.LunchEndTime);
            if (dto.MissedMealFeeAmount.HasValue)
                dormLocation.MissedMealFeeAmount = dto.MissedMealFeeAmount.Value;

            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<AllDormLocationSettingsDto> GetAllDormLocationsSettingsAsync()
        {
            var dormLocations = await _unitOfWork.DormLocations
                .Query()
                .OrderBy(d => d.Id)
                .ToListAsync();

            var result = new AllDormLocationSettingsDto
            {
                DormLocations = new List<DormLocationMealSettingsDto>()
            };

            // For each dorm location, get its monthly fees from the normalized table
            foreach (var dormLocation in dormLocations)
            {
                var dormTypeConfigs = await _unitOfWork.DormTypeConfigurations
                    .Query()
                    .Where(dtc => dtc.DormLocationId == dormLocation.Id)
                    .ToListAsync();

                var feesDict = dormTypeConfigs.ToDictionary(dtc => dtc.DormTypeName, dtc => dtc.MonthlyFeeAmount);

                result.DormLocations.Add(new DormLocationMealSettingsDto
                {
                    Id = dormLocation.Id,
                    Name = dormLocation.Name,
                    AllowCombinedMealScan = dormLocation.AllowCombinedMealScan,
                    IsActive = dormLocation.IsActive,
                    BreakfastDinnerStartTime = FormatTime(dormLocation.BreakfastDinnerStartTime),
                    BreakfastDinnerEndTime = FormatTime(dormLocation.BreakfastDinnerEndTime),
                    LunchStartTime = FormatTime(dormLocation.LunchStartTime),
                    LunchEndTime = FormatTime(dormLocation.LunchEndTime),
                    MissedMealFeeAmount = dormLocation.MissedMealFeeAmount,
                    MonthlyFees = feesDict
                });
            }

            return result;
        }

        public async Task<bool> UpdateDormLocationMealSettingAsync(UpdateDormLocationMealSettingDto dto)
        {
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dto.DormLocationId);

            if (dormLocation == null)
            {
                _logger.LogError("Dorm location not found: DormLocationId={DormLocationId}", dto.DormLocationId);
                return false;
            }

            dormLocation.AllowCombinedMealScan = dto.AllowCombinedMealScan;
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> BulkUpdateAllDormLocationsAsync(BulkUpdateMealSettingsDto dto)
        {
            var dormLocations = await _unitOfWork.DormLocations
                .Query()
                .Where(d => d.IsActive)
                .ToListAsync();

            foreach (var location in dormLocations)
            {
                location.AllowCombinedMealScan = dto.AllowCombinedMealScan;
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateDormLocationMonthlyFeesAsync(UpdateDormLocationMonthlyFeesDto dto)
        {
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dto.DormLocationId);

            if (dormLocation == null)
            {
                _logger.LogError("Dorm location not found: DormLocationId={DormLocationId}", dto.DormLocationId);
                return false;
            }

            if (dto.MonthlyFees == null || dto.MonthlyFees.Count == 0)
            {
                _logger.LogWarning("No monthly fees provided: DormLocationId={DormLocationId}", dto.DormLocationId);
                return false;
            }

            try
            {
                // Get existing configs for this dorm location
                var existingConfigs = await _unitOfWork.DormTypeConfigurations
                    .Query()
                    .Where(dtc => dtc.DormLocationId == dto.DormLocationId)
                    .ToListAsync();

                var existingDict = existingConfigs.ToDictionary(dtc => dtc.DormTypeName);

                // Update or create configs
                foreach (var (dormTypeName, feeAmount) in dto.MonthlyFees)
                {
                    if (existingDict.TryGetValue(dormTypeName, out var existingConfig))
                    {
                        // Update existing
                        existingConfig.MonthlyFeeAmount = feeAmount;
                        _unitOfWork.DormTypeConfigurations.Update(existingConfig);
                    }
                    else
                    {
                        // Create new
                        var newConfig = new DormTypeConfiguration
                        {
                            DormLocationId = dto.DormLocationId,
                            DormTypeName = dormTypeName,
                            MonthlyFeeAmount = feeAmount
                        };
                        await _unitOfWork.DormTypeConfigurations.AddAsync(newConfig);
                    }
                }

                // Delete configs not in the new list
                var configsToDelete = existingConfigs
                    .Where(ec => !dto.MonthlyFees.ContainsKey(ec.DormTypeName))
                    .ToList();

                foreach (var config in configsToDelete)
                {
                    _unitOfWork.DormTypeConfigurations.Delete(config);
                }

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Monthly fees updated for DormLocationId={DormLocationId}: {Count} fees updated",
                    dto.DormLocationId, dto.MonthlyFees.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating monthly fees for DormLocationId={DormLocationId}", dto.DormLocationId);
                return false;
            }
        }

        /// <summary>
        /// Get all available dorm types for the current dorm location
        /// </summary>
        public async Task<List<string>> GetAvailableDormTypesAsync()
        {
            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();

            var dormTypes = await _unitOfWork.DormTypeConfigurations
                .Query()
                .Where(dtc => dtc.DormLocationId == dormLocationId)
                .Select(dtc => dtc.DormTypeName)
                .Distinct()
                .OrderBy(name => name)
                .ToListAsync();

            _logger.LogDebug("Retrieved {Count} available dorm types for DormLocationId={DormLocationId}",
                dormTypes.Count, dormLocationId);

            return dormTypes;
        }

        /// <summary>
        /// Add a new dorm type with monthly fee for the current dorm location
        /// </summary>
        public async Task<bool> AddDormTypeAsync(AddDormTypeDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.DormTypeName))
            {
                _logger.LogWarning("Dorm type name is empty");
                return false;
            }

            var dormLocationId = await _authService.GetCurrentDormLocationIdAsync();

            try
            {
                // Check if dorm type already exists for this location
                var existingType = await _unitOfWork.DormTypeConfigurations
                    .Query()
                    .FirstOrDefaultAsync(dtc => dtc.DormLocationId == dormLocationId && dtc.DormTypeName == dto.DormTypeName);

                if (existingType != null)
                {
                    _logger.LogWarning("Dorm type already exists: DormTypeName={DormTypeName}, DormLocationId={DormLocationId}",
                        dto.DormTypeName, dormLocationId);
                    return false;
                }

                // Create new dorm type configuration
                var newConfig = new DormTypeConfiguration
                {
                    DormLocationId = dormLocationId,
                    DormTypeName = dto.DormTypeName,
                    MonthlyFeeAmount = dto.MonthlyFee
                };

                await _unitOfWork.DormTypeConfigurations.AddAsync(newConfig);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("New dorm type added: DormTypeName={DormTypeName}, DormLocationId={DormLocationId}, MonthlyFee={MonthlyFee}",
                    dto.DormTypeName, dormLocationId, dto.MonthlyFee);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding new dorm type: DormTypeName={DormTypeName}", dto.DormTypeName);
                return false;
            }
        }

        private string FormatTime(TimeSpan time)
        {
            var hours = time.Hours;
            var minutes = time.Minutes;
            var period = hours >= 12 ? "م" : "ص";
            var displayHour = hours > 12 ? hours - 12 : (hours == 0 ? 12 : hours);
            return $"{displayHour}:{minutes:D2} {period}";
        }

        private StudentScanDto MapToStudentDto(Student student, DateTime? scanTime = null)
        {
            return new StudentScanDto
            {
                StudentId = student.StudentId,
                NationalId = student.NationalId,
                FirstName = student.FirstName,
                LastName = student.LastName,
                BuildingNumber = student.BuildingNumber,
                PhotoUrl = student.PhotoUrl,
                timeScanned = scanTime
            };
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