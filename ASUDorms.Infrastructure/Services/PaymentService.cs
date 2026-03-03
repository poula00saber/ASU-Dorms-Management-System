using ASUDorms.Application.DTOs.Common;
using ASUDorms.Application.DTOs.Payments;
using ASUDorms.Application.DTOs.Reports;
using ASUDorms.Application.Interfaces;
using ASUDorms.Domain.Entities;
using ASUDorms.Domain.Enums;
using ASUDorms.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ASUDorms.Infrastructure.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuthService _authService;
        private readonly IReportService _reportService;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(IUnitOfWork unitOfWork, IAuthService authService, IReportService reportService, ILogger<PaymentService> logger)
        {
            _unitOfWork = unitOfWork;
            _authService = authService;
            _reportService = reportService;
            _logger = logger;
        }

        // Payment Transactions
        // Get Egypt time (UTC+2)
        private DateTime GetEgyptTime()
        {
            try
            {
                // Try Egypt Standard Time first
                var egyptTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, egyptTimeZone);
            }
            catch
            {
                // Egypt is UTC+2 (standard time) but may be UTC+3 during DST
                // You might need to adjust based on current date
                var now = DateTime.UtcNow;

                // Check if we're in DST period (approximate: last Friday in April to last Thursday in October)
                var year = now.Year;
                var dstStart = new DateTime(year, 4, 1).AddDays((7 - (int)new DateTime(year, 4, 1).DayOfWeek + 5) % 7);
                var dstEnd = new DateTime(year, 10, 31).AddDays(-(int)new DateTime(year, 10, 31).DayOfWeek);

                if (now >= dstStart && now <= dstEnd)
                {
                    // DST: UTC+3
                    return DateTime.UtcNow.AddHours(3);
                }
                else
                {
                    // Standard time: UTC+2
                    return DateTime.UtcNow.AddHours(2);
                }
            }
        }

        // Payment Transactions
        public async Task<PaymentTransactionDto> CreatePaymentTransactionAsync(CreatePaymentTransactionDto dto)
        {
            var nationalIdHash = HashString(dto.StudentNationalId);

            _logger.LogInformation("Creating payment transaction: NationalIdHash={NationalIdHash}, Amount={Amount}, Type={PaymentType}",
                nationalIdHash, dto.Amount, dto.PaymentType);

            var dormLocationId = _authService.GetSelectedDormLocationId();
            var currentUser =await _authService.GetCurrentUserAsync();

            // Find student
            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == dto.StudentNationalId && !s.IsDeleted);

            if (student == null)
            {
                _logger.LogWarning("Student not found for payment: NationalIdHash={NationalIdHash}", nationalIdHash);
                throw new KeyNotFoundException($"الطالب بالرقم القومي '{dto.StudentNationalId}' غير موجود");
            }

            // Validate payment type specific fields
            ValidatePaymentTypeFields(dto);

            var egyptTime = GetEgyptTime();

            var paymentTransaction = new PaymentTransaction
            {
                DormLocationId = dormLocationId,
                StudentNationalId = dto.StudentNationalId,
                StudentId = student.StudentId,
                Amount = dto.Amount,
                PaymentType = dto.PaymentType,
                PaymentDate = dto.PaymentDate.Date,
                ReceiptNumber = dto.ReceiptNumber,
                Month = dto.Month,
                Year = dto.Year,
                MissedMealsCount = dto.MissedMealsCount,
                LastModifiedBy = currentUser.Username,
                CreatedAt = egyptTime,
                UpdatedAt = egyptTime
            };

            // Update student's outstanding payment status
            await UpdateStudentPaymentStatus(student, dto.Amount);

            await _unitOfWork.PaymentTransactions.AddAsync(paymentTransaction);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Payment transaction created: Id={PaymentId}, StudentId={StudentId}, Amount={Amount}",
                paymentTransaction.Id, student.StudentId, dto.Amount);

            return MapToPaymentTransactionDto(paymentTransaction, student);
        }

        public async Task<PaymentTransactionDto> GetPaymentTransactionByIdAsync(int id)
        {
            var payment = await _unitOfWork.PaymentTransactions
                .Query()
                .Include(p => p.Student)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (payment == null)
            {
                _logger.LogWarning("Payment transaction not found: PaymentId={PaymentId}", id);
                throw new KeyNotFoundException($"عملية الدفع بالرقم {id} غير موجودة");
            }

            return MapToPaymentTransactionDto(payment, payment.Student);
        }

        public async Task<List<PaymentTransactionDto>> GetPaymentTransactionsByStudentAsync(string studentNationalId)
        {
            var nationalIdHash = HashString(studentNationalId);

            _logger.LogDebug("Getting payment transactions for student: NationalIdHash={NationalIdHash}", nationalIdHash);

            var payments = await _unitOfWork.PaymentTransactions
                .Query()
                .Include(p => p.Student)
                .Where(p => p.StudentNationalId == studentNationalId && !p.IsDeleted)
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.CreatedAt)
                .ToListAsync();

            _logger.LogDebug("Retrieved {Count} payment transactions for student: NationalIdHash={NationalIdHash}",
                payments.Count, nationalIdHash);

            return payments.Select(p => MapToPaymentTransactionDto(p, p.Student)).ToList();
        }

        public async Task<List<PaymentTransactionDto>> GetPaymentTransactionsAsync(PaymentFilterDto filter)
        {
            _logger.LogDebug("Getting payment transactions with filter");

            var dormLocationId = _authService.GetSelectedDormLocationId();
            var query = _unitOfWork.PaymentTransactions
                .Query()
                .Include(p => p.Student)
                .Where(p => p.DormLocationId == dormLocationId && !p.IsDeleted);

            if (!string.IsNullOrEmpty(filter.StudentNationalId))
            {
                var studentHash = HashString(filter.StudentNationalId);
                query = query.Where(p => p.StudentNationalId.Contains(filter.StudentNationalId));
                _logger.LogDebug("Filtering by student national ID: NationalIdHash={NationalIdHash}", studentHash);
            }

            if (!string.IsNullOrEmpty(filter.StudentId))
            {
                query = query.Where(p => p.StudentId.Contains(filter.StudentId));
                _logger.LogDebug("Filtering by student ID: StudentId={StudentId}", filter.StudentId);
            }

            if (!string.IsNullOrEmpty(filter.StudentName))
            {
                query = query.Where(p =>
                    p.Student.FirstName.Contains(filter.StudentName) ||
                    p.Student.LastName.Contains(filter.StudentName));
                _logger.LogDebug("Filtering by student name: StudentName={StudentName}", filter.StudentName);
            }

            if (filter.PaymentType.HasValue)
            {
                query = query.Where(p => p.PaymentType == filter.PaymentType.Value);
                _logger.LogDebug("Filtering by payment type: PaymentType={PaymentType}", filter.PaymentType.Value);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(p => p.PaymentDate >= filter.FromDate.Value.Date);
                _logger.LogDebug("Filtering from date: FromDate={FromDate}", filter.FromDate.Value.ToString("yyyy-MM-dd"));
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(p => p.PaymentDate <= filter.ToDate.Value.Date);
                _logger.LogDebug("Filtering to date: ToDate={ToDate}", filter.ToDate.Value.ToString("yyyy-MM-dd"));
            }

            if (filter.Month.HasValue)
            {
                query = query.Where(p => p.Month == filter.Month.Value);
                _logger.LogDebug("Filtering by month: Month={Month}", filter.Month.Value);
            }

            if (filter.Year.HasValue)
            {
                query = query.Where(p => p.Year == filter.Year.Value);
                _logger.LogDebug("Filtering by year: Year={Year}", filter.Year.Value);
            }

            if (!string.IsNullOrEmpty(filter.ReceiptNumber))
            {
                query = query.Where(p => p.ReceiptNumber.Contains(filter.ReceiptNumber));
                _logger.LogDebug("Filtering by receipt number: ReceiptNumber={ReceiptNumber}", filter.ReceiptNumber);
            }

            var payments = await query
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.CreatedAt)
                .ToListAsync();

            _logger.LogDebug("Retrieved {Count} payment transactions with filter", payments.Count);

            return payments.Select(p => MapToPaymentTransactionDto(p, p.Student)).ToList();
        }

        public async Task DeletePaymentTransactionAsync(int id)
        {
            _logger.LogInformation("Deleting payment transaction: PaymentId={PaymentId}", id);

            var payment = await _unitOfWork.PaymentTransactions.GetByIdAsync(id);
            if (payment == null)
            {
                _logger.LogWarning("Payment transaction not found for deletion: PaymentId={PaymentId}", id);
                throw new KeyNotFoundException($"عملية الدفع بالرقم {id} غير موجودة");
            }

            // Revert student's outstanding payment status
            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == payment.StudentNationalId);

            if (student != null)
            {
                student.OutstandingAmount += payment.Amount;
                if (student.OutstandingAmount > 0)
                {
                    student.HasOutstandingPayment = true;
                }
                _unitOfWork.Students.Update(student);
                _logger.LogDebug("Reverted student payment status: StudentId={StudentId}, Amount={Amount}",
                    student.StudentId, payment.Amount);
            }

            // Find and revert any tile that was paid by this payment transaction
            // Match by student + receipt number + amount + payment type
            var matchingTile = await _unitOfWork.OutstandingPaymentItems
                .Query()
                .Where(o => o.StudentNationalId == payment.StudentNationalId
                    && o.IsPaid
                    && !o.IsDeleted
                    && o.Amount == payment.Amount)
                .OrderByDescending(o => o.UpdatedAt)
                .FirstOrDefaultAsync();

            if (matchingTile != null)
            {
                matchingTile.IsPaid = false;
                matchingTile.PaidAmount = 0;
                _unitOfWork.OutstandingPaymentItems.Update(matchingTile);
                _logger.LogDebug("Reverted tile to unpaid: TileId={TileId}, StudentId={StudentId}",
                    matchingTile.Id, payment.StudentNationalId);
            }

            // Soft delete
            payment.IsDeleted = true;
            _unitOfWork.PaymentTransactions.Update(payment);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Payment transaction deleted: PaymentId={PaymentId}", id);
        }

        // Payment Summary

        public async Task<PaymentSummaryDto> GetPaymentSummaryByStudentAsync(string studentNationalId)
        {
            var nationalIdHash = HashString(studentNationalId);

            _logger.LogDebug("Getting payment summary for student: NationalIdHash={NationalIdHash}", nationalIdHash);

            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == studentNationalId && !s.IsDeleted);

            if (student == null)
            {
                _logger.LogWarning("Student not found for payment summary: NationalIdHash={NationalIdHash}", nationalIdHash);
                throw new KeyNotFoundException($"الطالب بالرقم القومي '{studentNationalId}' غير موجود");
            }

            var payments = await _unitOfWork.PaymentTransactions
                .Query()
                .Where(p => p.StudentNationalId == studentNationalId && !p.IsDeleted)
                .ToListAsync();

            var totalPaid = payments.Sum(p => p.Amount);
            var lastPayment = payments.OrderByDescending(p => p.PaymentDate).FirstOrDefault();

            var recentTransactions = payments
                .OrderByDescending(p => p.PaymentDate)
                .Take(10)
                .Select(p => MapToPaymentTransactionDto(p, student))
                .ToList();

            _logger.LogDebug("Payment summary retrieved: StudentId={StudentId}, TotalPaid={TotalPaid}, Outstanding={OutstandingAmount}",
                student.StudentId, totalPaid, student.OutstandingAmount);

            // Get outstanding tiles
            var outstandingTiles = await _unitOfWork.OutstandingPaymentItems
                .Query()
                .Where(o => o.StudentNationalId == studentNationalId && !o.IsPaid && !o.IsDeleted)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return new PaymentSummaryDto
            {
                StudentNationalId = student.NationalId,
                StudentId = student.StudentId,
                StudentName = $"{student.FirstName} {student.LastName}",
                TotalPaid = totalPaid,
                OutstandingAmount = student.OutstandingAmount,
                LastPaymentDate = lastPayment?.PaymentDate,
                RecentTransactions = recentTransactions,
                OutstandingTiles = outstandingTiles.Select(MapToOutstandingTileDto).ToList()
            };
        }

        public async Task<decimal> GetTotalPaymentsByStudentAsync(string studentNationalId)
        {
            var payments = await _unitOfWork.PaymentTransactions
                .Query()
                .Where(p => p.StudentNationalId == studentNationalId && !p.IsDeleted)
                .ToListAsync();

            return payments.Sum(p => p.Amount);
        }

        // Payment Exemptions

        public async Task<PaymentExemptionDto> CreatePaymentExemptionAsync(CreatePaymentExemptionDto dto)
        {
            var nationalIdHash = HashString(dto.StudentNationalId);

            _logger.LogInformation("Creating payment exemption: NationalIdHash={NationalIdHash}, StartDate={StartDate}, EndDate={EndDate}",
                nationalIdHash, dto.StartDate.ToString("yyyy-MM-dd"), dto.EndDate.ToString("yyyy-MM-dd"));

            var dormLocationId = _authService.GetSelectedDormLocationId();
            var currentUser =await _authService.GetCurrentUserAsync();

            // Find student
            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == dto.StudentNationalId && !s.IsDeleted);

            if (student == null)
            {
                _logger.LogWarning("Student not found for exemption: NationalIdHash={NationalIdHash}", nationalIdHash);
                throw new KeyNotFoundException($"الطالب بالرقم القومي '{dto.StudentNationalId}' غير موجود");
            }

            // Validate dates
            if (dto.StartDate > dto.EndDate)
            {
                _logger.LogWarning("Invalid exemption dates: StartDate={StartDate} > EndDate={EndDate}",
                    dto.StartDate.ToString("yyyy-MM-dd"), dto.EndDate.ToString("yyyy-MM-dd"));
                throw new ArgumentException("تاريخ البداية لا يمكن أن يكون بعد تاريخ النهاية");
            }

            // Check for overlapping exemptions
            var existingExemptions = await _unitOfWork.PaymentExemptions
                .Query()
                .Where(e => e.StudentNationalId == dto.StudentNationalId && e.IsActive)
                .ToListAsync();

            var isOverlapping = existingExemptions.Any(e =>
                (dto.StartDate <= e.EndDate && dto.EndDate >= e.StartDate));

            if (isOverlapping)
            {
                _logger.LogWarning("Exemption date overlap: StudentId={StudentId}, ExistingExemptions={Count}",
                    student.StudentId, existingExemptions.Count);
                throw new InvalidOperationException("تواريخ الإعفاء تتداخل مع إعفاء موجود للطالب");
            }

            var egyptTime = GetEgyptTime();

            var paymentExemption = new PaymentExemption
            {
                DormLocationId = dormLocationId,
                StudentNationalId = dto.StudentNationalId,
                StudentId = student.StudentId,
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate.Date,
                Notes = dto.Notes,
                IsActive = true,
                LastModifiedBy = currentUser.Username,
                ApprovedDate = egyptTime,
                CreatedAt = egyptTime,
                UpdatedAt = egyptTime
            };

            await _unitOfWork.PaymentExemptions.AddAsync(paymentExemption);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Payment exemption created: Id={ExemptionId}, StudentId={StudentId}",
                paymentExemption.Id, student.StudentId);

            return MapToPaymentExemptionDto(paymentExemption, student);
        }

        public async Task<PaymentExemptionDto> UpdatePaymentExemptionAsync(int id, UpdatePaymentExemptionDto dto)
        {
            _logger.LogInformation("Updating payment exemption: ExemptionId={ExemptionId}", id);

            var exemption = await _unitOfWork.PaymentExemptions.GetByIdAsync(id);
            if (exemption == null)
            {
                _logger.LogWarning("Exemption not found for update: ExemptionId={ExemptionId}", id);
                throw new KeyNotFoundException($"الإعفاء بالرقم {id} غير موجود");
            }

            // Validate dates
            if (dto.StartDate > dto.EndDate)
            {
                _logger.LogWarning("Invalid exemption dates on update: StartDate={StartDate} > EndDate={EndDate}",
                    dto.StartDate.ToString("yyyy-MM-dd"), dto.EndDate.ToString("yyyy-MM-dd"));
                throw new ArgumentException("تاريخ البداية لا يمكن أن يكون بعد تاريخ النهاية");
            }

            // Check for overlapping exemptions (excluding current one)
            var existingExemptions = await _unitOfWork.PaymentExemptions
                .Query()
                .Where(e => e.StudentNationalId == exemption.StudentNationalId &&
                           e.Id != id &&
                           e.IsActive)
                .ToListAsync();

            var isOverlapping = existingExemptions.Any(e =>
                (dto.StartDate <= e.EndDate && dto.EndDate >= e.StartDate));

            if (isOverlapping)
            {
                _logger.LogWarning("Exemption date overlap on update: ExemptionId={ExemptionId}, ExistingExemptions={Count}",
                    id, existingExemptions.Count);
                throw new InvalidOperationException("تواريخ الإعفاء تتداخل مع إعفاء آخر للطالب");
            }

            var egyptTime = GetEgyptTime(); // Use Egypt time here too!
            var currentUser = await _authService.GetCurrentUserAsync();
            exemption.StartDate = dto.StartDate.Date;
            exemption.EndDate = dto.EndDate.Date;
            exemption.Notes = dto.Notes;
            exemption.LastModifiedBy = currentUser.Username; // Also update who modified it
            exemption.UpdatedAt = egyptTime; // Use Egypt time

            _unitOfWork.PaymentExemptions.Update(exemption);
            await _unitOfWork.SaveChangesAsync();

            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == exemption.StudentNationalId);

            _logger.LogInformation("Payment exemption updated: ExemptionId={ExemptionId}", id);

            return MapToPaymentExemptionDto(exemption, student);
        }

        public async Task<PaymentExemptionDto> GetPaymentExemptionByIdAsync(int id)
        {
            var exemption = await _unitOfWork.PaymentExemptions
                .Query()
                .Include(e => e.Student)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exemption == null)
            {
                _logger.LogWarning("Exemption not found: ExemptionId={ExemptionId}", id);
                throw new KeyNotFoundException($"الإعفاء بالرقم {id} غير موجود");
            }

            return MapToPaymentExemptionDto(exemption, exemption.Student);
        }

        public async Task<List<PaymentExemptionDto>> GetPaymentExemptionsByStudentAsync(string studentNationalId)
        {
            var nationalIdHash = HashString(studentNationalId);

            _logger.LogDebug("Getting payment exemptions for student: NationalIdHash={NationalIdHash}", nationalIdHash);

            var exemptions = await _unitOfWork.PaymentExemptions
                .Query()
                .Include(e => e.Student)
                .Where(e => e.StudentNationalId == studentNationalId)
                .OrderByDescending(e => e.StartDate)
                .ToListAsync();

            _logger.LogDebug("Retrieved {Count} exemptions for student: NationalIdHash={NationalIdHash}",
                exemptions.Count, nationalIdHash);

            return exemptions.Select(e => MapToPaymentExemptionDto(e, e.Student)).ToList();
        }

        public async Task<List<PaymentExemptionDto>> GetPaymentExemptionsAsync(PaymentExemptionFilterDto filter)
        {
            _logger.LogDebug("Getting payment exemptions with filter");

            var dormLocationId = _authService.GetSelectedDormLocationId();
            var query = _unitOfWork.PaymentExemptions
                .Query()
                .Include(e => e.Student)
                .Where(e => e.DormLocationId == dormLocationId);

            if (!string.IsNullOrEmpty(filter.StudentNationalId))
            {
                var studentHash = HashString(filter.StudentNationalId);
                query = query.Where(e => e.StudentNationalId.Contains(filter.StudentNationalId));
                _logger.LogDebug("Filtering exemptions by student national ID: NationalIdHash={NationalIdHash}", studentHash);
            }

            if (!string.IsNullOrEmpty(filter.StudentId))
            {
                query = query.Where(e => e.StudentId.Contains(filter.StudentId));
                _logger.LogDebug("Filtering exemptions by student ID: StudentId={StudentId}", filter.StudentId);
            }

            if (!string.IsNullOrEmpty(filter.StudentName))
            {
                query = query.Where(e =>
                    e.Student.FirstName.Contains(filter.StudentName) ||
                    e.Student.LastName.Contains(filter.StudentName));
                _logger.LogDebug("Filtering exemptions by student name: StudentName={StudentName}", filter.StudentName);
            }

            if (filter.IsActive.HasValue)
            {
                query = query.Where(e => e.IsActive == filter.IsActive.Value);
                _logger.LogDebug("Filtering exemptions by active status: IsActive={IsActive}", filter.IsActive.Value);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(e => e.StartDate >= filter.FromDate.Value.Date);
                _logger.LogDebug("Filtering exemptions from date: FromDate={FromDate}", filter.FromDate.Value.ToString("yyyy-MM-dd"));
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(e => e.EndDate <= filter.ToDate.Value.Date);
                _logger.LogDebug("Filtering exemptions to date: ToDate={ToDate}", filter.ToDate.Value.ToString("yyyy-MM-dd"));
            }

            var exemptions = await query
                .OrderByDescending(e => e.StartDate)
                .ToListAsync();

            _logger.LogDebug("Retrieved {Count} exemptions with filter", exemptions.Count);

            return exemptions.Select(e => MapToPaymentExemptionDto(e, e.Student)).ToList();
        }

        public async Task TogglePaymentExemptionStatusAsync(int id, bool isActive)
        {
            _logger.LogInformation("Toggling exemption status: ExemptionId={ExemptionId}, IsActive={IsActive}", id, isActive);

            var exemption = await _unitOfWork.PaymentExemptions.GetByIdAsync(id);
            if (exemption == null)
            {
                _logger.LogWarning("Exemption not found for status toggle: ExemptionId={ExemptionId}", id);
                throw new KeyNotFoundException($"الإعفاء بالرقم {id} غير موجود");
            }

            var currentUser = await _authService.GetCurrentUserAsync();
            var egyptTime = GetEgyptTime();

            exemption.IsActive = isActive;
            exemption.LastModifiedBy = currentUser.Username;
            exemption.UpdatedAt = egyptTime; // Use Egypt time

            _unitOfWork.PaymentExemptions.Update(exemption);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Exemption status updated: ExemptionId={ExemptionId}, IsActive={IsActive}", id, isActive);
        }

        public async Task DeletePaymentExemptionAsync(int id)
        {
            _logger.LogInformation("Deleting payment exemption: ExemptionId={ExemptionId}", id);

            var exemption = await _unitOfWork.PaymentExemptions.GetByIdAsync(id);
            if (exemption == null)
            {
                _logger.LogWarning("Exemption not found for deletion: ExemptionId={ExemptionId}", id);
                throw new KeyNotFoundException($"الإعفاء بالرقم {id} غير موجود");
            }

            // Hard delete
            _unitOfWork.PaymentExemptions.Delete(exemption);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Payment exemption deleted: ExemptionId={ExemptionId}", id);
        }

        // Validation

        public async Task<bool> IsPaymentExemptionValidAsync(string studentNationalId, DateTime date)
        {
            var nationalIdHash = HashString(studentNationalId);

            var isValid = await _unitOfWork.PaymentExemptions
                .Query()
                .AnyAsync(e => e.StudentNationalId == studentNationalId &&
                             e.IsActive &&
                             e.StartDate.Date <= date.Date &&
                             e.EndDate.Date >= date.Date);

            _logger.LogDebug("Exemption validation: NationalIdHash={NationalIdHash}, Date={Date}, IsValid={IsValid}",
                nationalIdHash, date.ToString("yyyy-MM-dd"), isValid);

            return isValid;
        }

        // ADDED: Paginated get all payment transactions
        public async Task<PagedResult<PaymentTransactionDto>> GetPaymentTransactionsPagedAsync(int pageNumber, int pageSize, string? search = null, string? filterStudentId = null)
        {
            var dormLocationId = _authService.GetSelectedDormLocationId();

            // Validate page size
            if (pageSize > 100) pageSize = 100;
            if (pageSize < 1) pageSize = 10;

            _logger.LogDebug("Getting paginated payment transactions: DormLocationId={DormLocationId}, Page={Page}, PageSize={PageSize}",
                dormLocationId, pageNumber, pageSize);

            var query = _unitOfWork.PaymentTransactions
                .Query()
                .Include(p => p.Student)
                .Where(p => p.DormLocationId == dormLocationId);

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.StudentId.Contains(search)
                    || p.StudentNationalId.Contains(search)
                    || (p.Student.FirstName + " " + p.Student.LastName).Contains(search));
            }

            // Apply student ID filter
            if (!string.IsNullOrWhiteSpace(filterStudentId))
            {
                query = query.Where(p => p.StudentId == filterStudentId);
            }

            // Get total count
            var totalCount = await query.CountAsync();

            // Apply pagination
            var transactions = await query
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var transactionDtos = transactions.Select(p => MapToPaymentTransactionDto(p, p.Student)).ToList();

            return new PagedResult<PaymentTransactionDto>(transactionDtos, totalCount, pageNumber, pageSize);
        }

        // ADDED: Paginated get payment transactions for specific student
        public async Task<PagedResult<PaymentTransactionDto>> GetStudentPaymentTransactionsPagedAsync(string studentId, int pageNumber, int pageSize)
        {
            var dormLocationId = _authService.GetSelectedDormLocationId();

            // Validate page size
            if (pageSize > 100) pageSize = 100;
            if (pageSize < 1) pageSize = 10;

            _logger.LogDebug("Getting paginated student payment transactions: StudentId={StudentId}, DormLocationId={DormLocationId}, Page={Page}, PageSize={PageSize}",
                studentId, dormLocationId, pageNumber, pageSize);

            var query = _unitOfWork.PaymentTransactions
                .Query()
                .Include(p => p.Student)
                .Where(p => p.DormLocationId == dormLocationId && p.StudentId == studentId);

            // Get total count
            var totalCount = await query.CountAsync();

            // Apply pagination
            var transactions = await query
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var transactionDtos = transactions.Select(p => MapToPaymentTransactionDto(p, p.Student)).ToList();

            return new PagedResult<PaymentTransactionDto>(transactionDtos, totalCount, pageNumber, pageSize);
        }

        // Helper Methods

        private void ValidatePaymentTypeFields(CreatePaymentTransactionDto dto)
        {
            switch (dto.PaymentType)
            {
                case PaymentType.MonthlyFee:
                    if (!dto.Month.HasValue || !dto.Year.HasValue)
                    {
                        _logger.LogWarning("Missing month/year for monthly fee payment");
                        throw new ArgumentException("الشهر والسنة مطلوبان لدفع الإيجار الشهري");
                    }
                    break;

                case PaymentType.MissedMealPenalty:
                    if (!dto.MissedMealsCount.HasValue || dto.MissedMealsCount.Value <= 0)
                    {
                        _logger.LogWarning("Invalid missed meals count for penalty payment");
                        throw new ArgumentException("عدد الوجبات الفائتة مطلوب لدفع غرامة الوجبات");
                    }
                    break;

                case PaymentType.LostReplacement:
                    // Add any specific validation for Lostreplacement if needed
                    // For now, no specific validation
                    break;

                case PaymentType.Other:
                    // No specific validation for other payments
                    break;
            }
        }

        private async Task UpdateStudentPaymentStatus(Student student, decimal paymentAmount)
        {
            if (student.OutstandingAmount >= paymentAmount)
            {
                student.OutstandingAmount -= paymentAmount;
            }
            else
            {
                student.OutstandingAmount = 0;
            }

            student.HasOutstandingPayment = student.OutstandingAmount > 0;
            student.UpdatedAt = GetEgyptTime(); // Use Egypt time here too

            _unitOfWork.Students.Update(student);
        }

        private PaymentTransactionDto MapToPaymentTransactionDto(PaymentTransaction payment, Student student)
        {
            return new PaymentTransactionDto
            {
                Id = payment.Id,
                DormLocationId = payment.DormLocationId,
                StudentNationalId = payment.StudentNationalId,
                StudentId = payment.StudentId,
                StudentName = student != null ? $"{student.FirstName} {student.LastName}" : null,
                Amount = payment.Amount,
                PaymentType = payment.PaymentType,
                PaymentTypeDisplay = GetPaymentTypeDisplay(payment.PaymentType),
                PaymentDate = payment.PaymentDate,
                ReceiptNumber = payment.ReceiptNumber,
                Month = payment.Month,
                Year = payment.Year,
                MissedMealsCount = payment.MissedMealsCount,
                ModifiedBy = payment.LastModifiedBy,
                CreatedAt = payment.CreatedAt
            };
        }

        private PaymentExemptionDto MapToPaymentExemptionDto(PaymentExemption exemption, Student student)
        {
            return new PaymentExemptionDto
            {
                Id = exemption.Id,
                DormLocationId = exemption.DormLocationId,
                StudentNationalId = exemption.StudentNationalId,
                StudentId = exemption.StudentId,
                StudentName = student != null ? $"{student.FirstName} {student.LastName}" : null,
                StartDate = exemption.StartDate,
                EndDate = exemption.EndDate,
                Notes = exemption.Notes,
                IsActive = exemption.IsActive,
                ModifiedBy = exemption.LastModifiedBy,
                ApprovedDate = exemption.ApprovedDate,
                CreatedAt = exemption.CreatedAt,
                UpdatedAt = exemption.UpdatedAt,
            };
        }

        private string GetPaymentTypeDisplay(PaymentType paymentType)
        {
            return paymentType switch
            {
                PaymentType.MonthlyFee => "الإيجار الشهري",
                PaymentType.MissedMealPenalty => "غرامة الوجبات الفائتة",
                PaymentType.LostReplacement => "بدل فائد",
                PaymentType.Other => "أخرى",
                _ => paymentType.ToString()
            };
        }

        private string HashString(string input)
        {
            if (string.IsNullOrEmpty(input)) return "null";

            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
            return Convert.ToBase64String(bytes)[..8];
        }

        // BULK MONTHLY FEES METHODS

        public async Task<List<DormTypeAvailableDto>> GetAvailableDormTypesForBulkFeesAsync()
        {
            var dormLocationId = _authService.GetDormIdFromHeaderOrToken();

            if (dormLocationId == 0)
            {
                _logger.LogWarning("No valid dorm location for bulk fees query");
                return new List<DormTypeAvailableDto>();
            }

            _logger.LogInformation("Getting available dorm types for bulk fees: DormLocationId={DormLocationId}", dormLocationId);

            // Get all dorm type configurations for this location
            var dormTypeConfigs = await _unitOfWork.DormTypeConfigurations
                .Query()
                .Where(d => d.DormLocationId == dormLocationId)
                .ToListAsync();

            // Get all dorm types used in the current dorm location from students
            var dormTypeCounts = await _unitOfWork.Students
                .Query()
                .Where(s => s.DormLocationId == dormLocationId && !s.IsDeleted)
                .GroupBy(s => s.DormTypeName)
                .Select(g => new
                {
                    DormTypeName = g.Key,
                    TotalCount = g.Count(),
                    NonExemptCount = g.Count(s => !s.IsExemptFromFees)
                })
                .ToListAsync();

            var result = dormTypeCounts.Select(x => 
            {
                var config = dormTypeConfigs.FirstOrDefault(c => c.DormTypeName == x.DormTypeName);
                return new DormTypeAvailableDto
                {
                    DormTypeName = x.DormTypeName,
                    StudentCount = x.TotalCount,
                    NonExemptCount = x.NonExemptCount,
                    StoredMonthlyFee = config?.MonthlyFeeAmount ?? 0
                };
            }).OrderBy(d => d.DormTypeName).ToList();

            _logger.LogInformation("Found {Count} dorm types for bulk fees in dorm location {DormLocationId}",
                result.Count, dormLocationId);

            return result;
        }

        public async Task<BulkFeesResultDto> BulkAddMonthlyFeesAsync(BulkMonthlyFeesDto dto)
        {
            var dormLocationId = _authService.GetDormIdFromHeaderOrToken();

            if (dormLocationId == 0)
            {
                throw new UnauthorizedAccessException("المستخدم غير مرتبط برقم دار");
            }

            if (string.IsNullOrWhiteSpace(dto.Month))
            {
                throw new ArgumentException("الشهر مطلوب");
            }

            // Get dorm type configurations for this location
            var dormTypeConfigs = await _unitOfWork.DormTypeConfigurations
                .Query()
                .Where(d => d.DormLocationId == dormLocationId)
                .ToListAsync();

            if (dormTypeConfigs.Count == 0)
            {
                throw new InvalidOperationException("لم يتم تعريف أي أنواع سكن لهذا المقر");
            }

            // If DormTypeAmounts not provided, use stored values from DormTypeConfiguration
            var dormTypeAmounts = dto.DormTypeAmounts ?? new Dictionary<string, decimal>();
            if (dormTypeAmounts.Count == 0)
            {
                foreach (var config in dormTypeConfigs)
                {
                    if (config.MonthlyFeeAmount > 0)
                        dormTypeAmounts[config.DormTypeName] = config.MonthlyFeeAmount;
                }
            }

            if (dormTypeAmounts.Count == 0)
            {
                throw new ArgumentException("يجب تحديد المبالغ لنوع سكن واحد على الأقل");
            }

            _logger.LogInformation("Starting bulk monthly fees: DormLocationId={DormLocationId}, Month={Month}, DormTypes={DormTypeCount}",
                dormLocationId, dto.Month, dormTypeAmounts.Count);

            var result = new BulkFeesResultDto { Success = false };
            int totalProcessed = 0;
            decimal totalAmountAdded = 0;

            try
            {
                // Get all non-exempt students for each dorm type in this dorm location
                var students = await _unitOfWork.Students
                    .Query()
                    .Where(s => s.DormLocationId == dormLocationId 
                        && !s.IsDeleted 
                        && !s.IsExemptFromFees)
                    .ToListAsync();

                // Group students by dorm type name
                var studentsByDormType = students.GroupBy(s => s.DormTypeName).ToList();

                foreach (var groupedStudents in studentsByDormType)
                {
                    string dormTypeName = groupedStudents.Key;
                    
                    // Check if this dorm type has a fee amount specified
                    if (!dormTypeAmounts.ContainsKey(dormTypeName))
                    {
                        _logger.LogDebug("No fee amount specified for dorm type {DormType}, skipping", dormTypeName);
                        continue;
                    }

                    decimal feeAmount = dormTypeAmounts[dormTypeName];

                    if (feeAmount <= 0)
                    {
                        _logger.LogWarning("Invalid fee amount for dorm type {DormType}: {Amount}", dormTypeName, feeAmount);
                        continue;
                    }

                    // Add fees to each student
                    foreach (var student in groupedStudents)
                    {
                        // Update outstanding amount
                        student.OutstandingAmount += feeAmount;
                        student.HasOutstandingPayment = true;

                        _unitOfWork.Students.Update(student);

                        // Create outstanding payment tile
                        var tile = new OutstandingPaymentItem
                        {
                            DormLocationId = dormLocationId,
                            StudentNationalId = student.NationalId,
                            StudentId = student.StudentId,
                            Reason = OutstandingReason.MonthlyFees,
                            Amount = feeAmount,
                            PaidAmount = 0,
                            IsPaid = false,
                            Description = dto.Description ?? $"رسوم شهرية - {dto.Month}",
                            PeriodReference = dto.Month
                        };
                        await _unitOfWork.OutstandingPaymentItems.AddAsync(tile);

                        totalProcessed++;
                        totalAmountAdded += feeAmount;
                    }

                    if (!result.ProcessedByDormType.ContainsKey(dormTypeName))
                    {
                        result.ProcessedByDormType[dormTypeName] = 0;
                    }
                    result.ProcessedByDormType[dormTypeName] += groupedStudents.Count();

                    _logger.LogInformation("Added fee {Amount} to {Count} students in dorm type {DormType}",
                        feeAmount, groupedStudents.Count(), dormTypeName);
                }

                // Save all changes
                await _unitOfWork.SaveChangesAsync();

                result.Success = true;
                result.TotalStudentsProcessed = totalProcessed;
                result.TotalAmountAdded = totalAmountAdded;
                result.Message = $"تم إضافة الرسوم بنجاح لـ {totalProcessed} طالب بإجمالي {totalAmountAdded:F2}";

                _logger.LogInformation("Bulk monthly fees completed: Total={Total}, Amount={Amount}",
                    totalProcessed, totalAmountAdded);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during bulk monthly fees: DormLocationId={DormLocationId}", dormLocationId);
                result.Success = false;
                result.Message = $"خطأ: {ex.Message}";
                return result;
            }
        }

        // =====================================================
        // OUTSTANDING PAYMENT TILES
        // =====================================================

        public async Task<List<StudentOutstandingTilesDto>> GetStudentsWithOutstandingTilesAsync(string? search = null)
        {
            var dormLocationId = _authService.GetDormIdFromHeaderOrToken();

            _logger.LogDebug("Getting students with outstanding tiles: DormLocationId={DormLocationId}, Search={Search}",
                dormLocationId, search ?? "none");

            // Get ALL students (not filtered by HasOutstandingPayment)
            // This allows viewing all students and their tiles in the reports
            var studentsQuery = _unitOfWork.Students
                .Query()
                .Where(s => s.DormLocationId == dormLocationId && !s.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                studentsQuery = studentsQuery.Where(s =>
                    s.StudentId.Contains(search) ||
                    s.NationalId.Contains(search) ||
                    s.FirstName.Contains(search) ||
                    s.LastName.Contains(search));
            }

            var students = await studentsQuery
                .OrderBy(s => s.BuildingNumber)
                .ThenBy(s => s.FirstName)
                .ToListAsync();

            var studentNationalIds = students.Select(s => s.NationalId).ToList();

            // Get outstanding tiles for ALL students (including those with no tiles)
            var allTiles = await _unitOfWork.OutstandingPaymentItems
                .Query()
                .Where(o => studentNationalIds.Contains(o.StudentNationalId) && !o.IsPaid && !o.IsDeleted)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var tilesByStudent = allTiles.GroupBy(t => t.StudentNationalId).ToDictionary(g => g.Key, g => g.ToList());

            _logger.LogDebug("Retrieved {StudentCount} students with {TileCount} outstanding tiles",
                students.Count, allTiles.Count);

            return students.Select(s => new StudentOutstandingTilesDto
            {
                StudentNationalId = s.NationalId,
                StudentId = s.StudentId,
                StudentName = $"{s.FirstName} {s.LastName}",
                BuildingNumber = s.BuildingNumber,
                RoomNumber = s.RoomNumber,
                Faculty = s.Faculty,
                TotalOutstandingAmount = s.OutstandingAmount,
                IsExemptFromFees = s.IsExemptFromFees,
                Tiles = tilesByStudent.TryGetValue(s.NationalId, out var tiles)
                    ? tiles.Select(MapToOutstandingTileDto).ToList()
                    : new List<OutstandingPaymentItemDto>()
            }).ToList();
        }

        public async Task<StudentOutstandingTilesDto> GetStudentOutstandingTilesAsync(string studentNationalId)
        {
            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == studentNationalId && !s.IsDeleted);

            if (student == null)
                throw new KeyNotFoundException($"الطالب بالرقم القومي '{studentNationalId}' غير موجود");

            var tiles = await _unitOfWork.OutstandingPaymentItems
                .Query()
                .Where(o => o.StudentNationalId == studentNationalId && !o.IsPaid && !o.IsDeleted)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return new StudentOutstandingTilesDto
            {
                StudentNationalId = student.NationalId,
                StudentId = student.StudentId,
                StudentName = $"{student.FirstName} {student.LastName}",
                BuildingNumber = student.BuildingNumber,
                RoomNumber = student.RoomNumber,
                Faculty = student.Faculty,
                TotalOutstandingAmount = student.OutstandingAmount,
                IsExemptFromFees = student.IsExemptFromFees,
                Tiles = tiles.Select(MapToOutstandingTileDto).ToList()
            };
        }

        public async Task<PaymentTransactionDto> PayOutstandingTileAsync(int tileId, PayOutstandingTileDto dto)
        {
            _logger.LogInformation("Paying outstanding tile: TileId={TileId}, ReceiptNumber={ReceiptNumber}", tileId, dto.ReceiptNumber);

            var tile = await _unitOfWork.OutstandingPaymentItems
                .Query()
                .FirstOrDefaultAsync(o => o.Id == tileId && !o.IsDeleted);

            if (tile == null)
                throw new KeyNotFoundException($"بند المستحقات بالرقم {tileId} غير موجود");

            if (tile.IsPaid)
                throw new InvalidOperationException("هذا البند مدفوع بالفعل");

            var student = await _unitOfWork.Students
                .Query()
                .FirstOrDefaultAsync(s => s.NationalId == tile.StudentNationalId && !s.IsDeleted);

            if (student == null)
                throw new KeyNotFoundException($"الطالب غير موجود");

            var currentUser = await _authService.GetCurrentUserAsync();
            var dormLocationId = _authService.GetSelectedDormLocationId();
            var egyptTime = GetEgyptTime();
            var payAmount = tile.RemainingAmount;

            // Map OutstandingReason to PaymentType
            var paymentType = tile.Reason switch
            {
                OutstandingReason.MonthlyFees => PaymentType.MonthlyFee,
                OutstandingReason.MissedMeals => PaymentType.MissedMealPenalty,
                OutstandingReason.LostReplacement => PaymentType.LostReplacement,
                OutstandingReason.Other => PaymentType.Other,
                _ => PaymentType.Other
            };

            // Create payment transaction
            var paymentTransaction = new PaymentTransaction
            {
                DormLocationId = dormLocationId,
                StudentNationalId = tile.StudentNationalId,
                StudentId = tile.StudentId,
                Amount = payAmount,
                PaymentType = paymentType,
                PaymentDate = egyptTime.Date,
                ReceiptNumber = dto.ReceiptNumber,
                Month = tile.PeriodReference != null && tile.PeriodReference.Contains('-')
                    ? int.TryParse(tile.PeriodReference.Split('-').Last(), out var m) ? m : null
                    : null,
                Year = tile.PeriodReference != null && tile.PeriodReference.Contains('-')
                    ? int.TryParse(tile.PeriodReference.Split('-').First(), out var y) ? y : null
                    : null,
                MissedMealsCount = tile.MissedMealsCount,
                LastModifiedBy = currentUser.Username,
                CreatedAt = egyptTime,
                UpdatedAt = egyptTime
            };

            await _unitOfWork.PaymentTransactions.AddAsync(paymentTransaction);

            // Mark tile as paid
            tile.PaidAmount = tile.Amount;
            tile.IsPaid = true;
            tile.UpdatedAt = egyptTime;
            _unitOfWork.OutstandingPaymentItems.Update(tile);

            // Deduct from student outstanding amount
            student.OutstandingAmount -= payAmount;
            if (student.OutstandingAmount < 0)
                student.OutstandingAmount = 0;
            student.HasOutstandingPayment = student.OutstandingAmount > 0;
            student.UpdatedAt = egyptTime;
            _unitOfWork.Students.Update(student);

            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Tile {TileId} paid successfully: Amount={Amount}, StudentId={StudentId}",
                tileId, payAmount, student.StudentId);

            return MapToPaymentTransactionDto(paymentTransaction, student);
        }

        // =====================================================
        // BULK MISSED MEALS
        // =====================================================

        public async Task<BulkMissedMealsResultDto> BulkAddMissedMealFeesAsync(BulkMissedMealsDto dto)
        {
            var dormLocationId = _authService.GetDormIdFromHeaderOrToken();

            if (dormLocationId == 0)
                throw new UnauthorizedAccessException("المستخدم غير مرتبط برقم دار");

            if (dto.FromDate > dto.ToDate)
                throw new ArgumentException("تاريخ البداية لا يمكن أن يكون بعد تاريخ النهاية");

            _logger.LogInformation("Starting bulk missed meals: DormLocationId={DormLocationId}, FromDate={FromDate}, ToDate={ToDate}, GlobalExemption={GlobalExemption}",
                dormLocationId, dto.FromDate.ToString("yyyy-MM-dd"), dto.ToDate.ToString("yyyy-MM-dd"), dto.ApplyGlobalExemption);

            var result = new BulkMissedMealsResultDto { Success = false };

            try
            {
                // Get dorm location for missed meal fee
                var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);
                if (dormLocation == null)
                    throw new InvalidOperationException("السكن غير موجود");

                if (dormLocation.MissedMealFeeAmount <= 0)
                    throw new InvalidOperationException("لم يتم تحديد رسوم الوجبات الفائتة لهذا السكن");

                var missedMealFee = dormLocation.MissedMealFeeAmount;
                result.MissedMealFeePerMeal = missedMealFee;

                // Get the missed meals report for the date range
                var absenceReport = await _reportService.GetMealAbsenceReportAsync(dto.FromDate, dto.ToDate);

                // Get ALL students (missed meals applies to everyone, even exempted from fees)
                var allStudents = await _unitOfWork.Students
                    .Query()
                    .Where(s => s.DormLocationId == dormLocationId && !s.IsDeleted)
                    .ToListAsync();

                var studentsByNationalId = allStudents.ToDictionary(s => s.NationalId, s => s);

                // Check which students already have outstanding tiles for this exact period (prevent double-charging)
                var periodRef = $"{dto.FromDate:yyyy-MM-dd}_{dto.ToDate:yyyy-MM-dd}";
                var existingTilesForPeriod = await _unitOfWork.OutstandingPaymentItems
                    .Query()
                    .Where(o => o.DormLocationId == dormLocationId &&
                               o.Reason == OutstandingReason.MissedMeals &&
                               !o.IsDeleted &&
                               o.PeriodReference == periodRef)
                    .ToListAsync();
                var studentsAlreadyCharged = existingTilesForPeriod
                    .Select(t => t.StudentNationalId)
                    .ToHashSet();

                int totalProcessed = 0;
                int totalMissedMeals = 0;
                int totalSkipped = 0;
                decimal totalAmountAdded = 0;

                // Process each building's students from the report
                foreach (var building in absenceReport.Buildings)
                {
                    foreach (var studentAbsence in building.Students)
                    {
                        if (!studentsByNationalId.TryGetValue(studentAbsence.StudentNationalId, out var student))
                            continue;

                        var missedCount = studentAbsence.TotalMissedMeals;
                        if (missedCount <= 0)
                            continue;

                        // Skip students who already have a tile for this period (paid or unpaid)
                        if (studentsAlreadyCharged.Contains(student.NationalId))
                        {
                            totalSkipped++;
                            _logger.LogDebug("Skipping student {StudentId} - already charged for period {Period}",
                                student.StudentId, periodRef);
                            continue;
                        }

                        var feeAmount = missedCount * missedMealFee;

                        // Create outstanding payment tile
                        var tile = new OutstandingPaymentItem
                        {
                            DormLocationId = dormLocationId,
                            StudentNationalId = student.NationalId,
                            StudentId = student.StudentId,
                            Reason = OutstandingReason.MissedMeals,
                            Amount = feeAmount,
                            PaidAmount = 0,
                            IsPaid = false,
                            MissedMealsCount = missedCount,
                            Description = $"وجبات فائتة ({missedCount} وجبة) من {dto.FromDate:yyyy-MM-dd} إلى {dto.ToDate:yyyy-MM-dd}",
                            PeriodReference = $"{dto.FromDate:yyyy-MM-dd}_{dto.ToDate:yyyy-MM-dd}"
                        };
                        await _unitOfWork.OutstandingPaymentItems.AddAsync(tile);

                        // Update student totals
                        student.OutstandingAmount += feeAmount;
                        student.HasOutstandingPayment = true;
                        _unitOfWork.Students.Update(student);

                        totalProcessed++;
                        totalMissedMeals += missedCount;
                        totalAmountAdded += feeAmount;
                    }
                }

                // Handle global exemption if requested
                if (dto.ApplyGlobalExemption)
                {
                    var today = DateTime.Today;
                    var lastDayOfMonth = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month), 23, 59, 59);

                    dormLocation.HasGlobalExemption = true;
                    dormLocation.GlobalExemptionStartDate = today;
                    dormLocation.GlobalExemptionEndDate = lastDayOfMonth;

                    result.GlobalExemptionApplied = true;
                    result.GlobalExemptionEndDate = lastDayOfMonth;

                    _logger.LogInformation("Global exemption applied: DormLocationId={DormLocationId}, StartDate={StartDate}, EndDate={EndDate}",
                        dormLocationId, today.ToString("yyyy-MM-dd"), lastDayOfMonth.ToString("yyyy-MM-dd"));
                }

                await _unitOfWork.SaveChangesAsync();

                result.Success = true;
                result.TotalStudentsProcessed = totalProcessed;
                result.TotalMissedMealsFound = totalMissedMeals;
                result.TotalAmountAdded = totalAmountAdded;
                result.TotalSkipped = totalSkipped;
                result.Message = totalSkipped > 0
                    ? $"تم إضافة رسوم الوجبات الفائتة بنجاح لـ {totalProcessed} طالب ({totalMissedMeals} وجبة) بإجمالي {totalAmountAdded:F2} - تم تخطي {totalSkipped} طالب (مُحاسبين مسبقاً)"
                    : $"تم إضافة رسوم الوجبات الفائتة بنجاح لـ {totalProcessed} طالب ({totalMissedMeals} وجبة) بإجمالي {totalAmountAdded:F2}";

                _logger.LogInformation("Bulk missed meals completed: Students={Students}, Meals={Meals}, Amount={Amount}, Skipped={Skipped}",
                    totalProcessed, totalMissedMeals, totalAmountAdded, totalSkipped);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during bulk missed meals: DormLocationId={DormLocationId}", dormLocationId);
                result.Success = false;
                result.Message = $"خطأ: {ex.Message}";
                return result;
            }
        }

        // =====================================================
        // GLOBAL EXEMPTION
        // =====================================================

        public async Task<GlobalExemptionStatusDto> GetGlobalExemptionStatusAsync()
        {
            var dormLocationId = _authService.GetDormIdFromHeaderOrToken();
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);

            if (dormLocation == null)
                throw new KeyNotFoundException("السكن غير موجود");

            // Auto-expire if end date has passed
            if (dormLocation.HasGlobalExemption &&
                dormLocation.GlobalExemptionEndDate.HasValue &&
                dormLocation.GlobalExemptionEndDate.Value.Date < DateTime.Today)
            {
                dormLocation.HasGlobalExemption = false;
                dormLocation.GlobalExemptionStartDate = null;
                dormLocation.GlobalExemptionEndDate = null;
                await _unitOfWork.SaveChangesAsync();
            }

            return new GlobalExemptionStatusDto
            {
                DormLocationId = dormLocationId,
                HasGlobalExemption = dormLocation.HasGlobalExemption,
                StartDate = dormLocation.GlobalExemptionStartDate,
                EndDate = dormLocation.GlobalExemptionEndDate
            };
        }

        public async Task<GlobalExemptionStatusDto> SetGlobalExemptionAsync(bool enable)
        {
            var dormLocationId = _authService.GetDormIdFromHeaderOrToken();
            var dormLocation = await _unitOfWork.DormLocations.GetByIdAsync(dormLocationId);

            if (dormLocation == null)
                throw new KeyNotFoundException("السكن غير موجود");

            if (enable)
            {
                var today = DateTime.Today;
                var lastDayOfMonth = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month), 23, 59, 59);

                dormLocation.HasGlobalExemption = true;
                dormLocation.GlobalExemptionStartDate = today;
                dormLocation.GlobalExemptionEndDate = lastDayOfMonth;

                _logger.LogInformation("Global exemption enabled: DormLocationId={DormLocationId}, End={EndDate}",
                    dormLocationId, lastDayOfMonth.ToString("yyyy-MM-dd"));
            }
            else
            {
                dormLocation.HasGlobalExemption = false;
                dormLocation.GlobalExemptionStartDate = null;
                dormLocation.GlobalExemptionEndDate = null;

                _logger.LogInformation("Global exemption disabled: DormLocationId={DormLocationId}", dormLocationId);
            }

            await _unitOfWork.SaveChangesAsync();

            return new GlobalExemptionStatusDto
            {
                DormLocationId = dormLocationId,
                HasGlobalExemption = dormLocation.HasGlobalExemption,
                StartDate = dormLocation.GlobalExemptionStartDate,
                EndDate = dormLocation.GlobalExemptionEndDate
            };
        }

        // =====================================================
        // MAPPING HELPERS
        // =====================================================

        private OutstandingPaymentItemDto MapToOutstandingTileDto(OutstandingPaymentItem tile)
        {
            return new OutstandingPaymentItemDto
            {
                Id = tile.Id,
                StudentNationalId = tile.StudentNationalId,
                StudentId = tile.StudentId,
                Reason = tile.Reason,
                ReasonDisplay = GetOutstandingReasonDisplay(tile.Reason),
                Amount = tile.Amount,
                PaidAmount = tile.PaidAmount,
                RemainingAmount = tile.RemainingAmount,
                IsPaid = tile.IsPaid,
                Description = tile.Description,
                MissedMealsCount = tile.MissedMealsCount,
                PeriodReference = tile.PeriodReference,
                CreatedAt = tile.CreatedAt
            };
        }

        private string GetOutstandingReasonDisplay(OutstandingReason reason)
        {
            return reason switch
            {
                OutstandingReason.MonthlyFees => "رسوم شهرية",
                OutstandingReason.MissedMeals => "وجبات فائتة",
                OutstandingReason.LostReplacement => "بدل فاقد",
                OutstandingReason.Other => "أخرى",
                _ => reason.ToString()
            };
        }
    }
}