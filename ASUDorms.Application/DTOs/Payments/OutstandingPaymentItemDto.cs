using ASUDorms.Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;

namespace ASUDorms.Application.DTOs.Payments
{
    /// <summary>
    /// Represents a single outstanding payment tile for a student
    /// </summary>
    public class OutstandingPaymentItemDto
    {
        public int Id { get; set; }
        public string StudentNationalId { get; set; }
        public string StudentId { get; set; }
        public OutstandingReason Reason { get; set; }
        public string ReasonDisplay { get; set; }
        public decimal Amount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public bool IsPaid { get; set; }
        public string? Description { get; set; }
        public int? MissedMealsCount { get; set; }
        public string? PeriodReference { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Student with all their outstanding payment tiles
    /// </summary>
    public class StudentOutstandingTilesDto
    {
        public string StudentNationalId { get; set; }
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public string BuildingNumber { get; set; }
        public string RoomNumber { get; set; }
        public string Faculty { get; set; }
        public decimal TotalOutstandingAmount { get; set; }
        public bool IsExemptFromFees { get; set; }
        public List<OutstandingPaymentItemDto> Tiles { get; set; } = new();
    }

    /// <summary>
    /// Pay a specific outstanding tile
    /// </summary>
    public class PayOutstandingTileDto
    {
        [Required(ErrorMessage = "??? ??????? ?????")]
        [StringLength(100, ErrorMessage = "??? ??????? ?? ???? ?? ?????? 100 ???")]
        public string ReceiptNumber { get; set; }
    }

    /// <summary>
    /// Bulk add missed meals request
    /// </summary>
    public class BulkMissedMealsDto
    {
        [Required(ErrorMessage = "????? ??????? ?????")]
        public DateTime FromDate { get; set; }

        [Required(ErrorMessage = "????? ??????? ?????")]
        public DateTime ToDate { get; set; }

        /// <summary>
        /// If true, sets global exemption on the dorm location from today to end of current month
        /// </summary>
        public bool ApplyGlobalExemption { get; set; } = false;
    }

    /// <summary>
    /// Result of bulk missed meals operation
    /// </summary>
    public class BulkMissedMealsResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int TotalStudentsProcessed { get; set; }
        public int TotalMissedMealsFound { get; set; }
        public decimal TotalAmountAdded { get; set; }
        public decimal MissedMealFeePerMeal { get; set; }
        public bool GlobalExemptionApplied { get; set; }
        public DateTime? GlobalExemptionEndDate { get; set; }

        /// <summary>
        /// Number of students skipped because they already have a tile for this period (paid or unpaid)
        /// </summary>
        public int TotalSkipped { get; set; }
    }

    /// <summary>
    /// Global exemption status for a dorm location
    /// </summary>
    public class GlobalExemptionStatusDto
    {
        public int DormLocationId { get; set; }
        public bool HasGlobalExemption { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
