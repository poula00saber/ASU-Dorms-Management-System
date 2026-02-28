using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASUDorms.Domain.Entities
{
    public class DormLocation : BaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(200)]
        public string Address { get; set; }

        public bool IsActive { get; set; } = true;

        public bool AllowCombinedMealScan { get; set; } = false;

        // Dynamic meal scan time settings
        public TimeSpan BreakfastDinnerStartTime { get; set; } = new TimeSpan(17, 0, 0);  // 5:00 PM
        public TimeSpan BreakfastDinnerEndTime { get; set; } = new TimeSpan(21, 0, 0);    // 9:00 PM
        public TimeSpan LunchStartTime { get; set; } = new TimeSpan(13, 0, 0);            // 1:00 PM
        public TimeSpan LunchEndTime { get; set; } = new TimeSpan(21, 0, 0);              // 9:00 PM

        // Dynamic missed meal fee
        [Column(TypeName = "decimal(18,2)")]
        public decimal MissedMealFeeAmount { get; set; } = 0;

        // Stored monthly fee amounts per dorm type (used when bulk-adding monthly fees)
        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyFeeRegular { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyFeePremium { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyFeeHotel { get; set; } = 0;

        // Global Exemption - allows all students to eat even with outstanding payments
        public bool HasGlobalExemption { get; set; } = false;
        public DateTime? GlobalExemptionStartDate { get; set; }
        public DateTime? GlobalExemptionEndDate { get; set; }

        // Navigation Properties
        public virtual ICollection<AppUser> Users { get; set; }
        public virtual ICollection<Student> Students { get; set; }
        public virtual ICollection<MealTransaction> MealTransactions { get; set; }
        public virtual ICollection<OutstandingPaymentItem> OutstandingPaymentItems { get; set; }
    }
}