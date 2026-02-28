using System.ComponentModel.DataAnnotations;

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
        public decimal MissedMealFeeAmount { get; set; } = 0;

        // Navigation Properties
        public virtual ICollection<AppUser> Users { get; set; }
        public virtual ICollection<Student> Students { get; set; }
        public virtual ICollection<MealTransaction> MealTransactions { get; set; }
    }
}