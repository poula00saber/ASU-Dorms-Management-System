using ASUDorms.Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASUDorms.Domain.Entities
{
    /// <summary>
    /// Represents an individual outstanding payment tile for a student.
    /// Each tile belongs to exactly one OutstandingReason.
    /// </summary>
    public class OutstandingPaymentItem : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int DormLocationId { get; set; }

        [Required]
        [MaxLength(25)]
        [ForeignKey(nameof(Student))]
        public string StudentNationalId { get; set; }

        [Required]
        [MaxLength(20)]
        public string StudentId { get; set; }

        [Required]
        public OutstandingReason Reason { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; } = 0;

        /// <summary>
        /// Remaining = Amount - PaidAmount
        /// </summary>
        [NotMapped]
        public decimal RemainingAmount => Amount - PaidAmount;

        public bool IsPaid { get; set; } = false;

        [MaxLength(500)]
        public string? Description { get; set; }

        /// <summary>
        /// For missed meals: the count of missed meals this tile represents
        /// </summary>
        public int? MissedMealsCount { get; set; }

        /// <summary>
        /// Optional: Month/Year reference for monthly fees, or date range for missed meals
        /// </summary>
        [MaxLength(50)]
        public string? PeriodReference { get; set; }

        // Navigation Properties
        public virtual Student Student { get; set; }
        public virtual DormLocation DormLocation { get; set; }
    }
}
