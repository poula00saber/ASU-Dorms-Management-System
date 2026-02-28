using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASUDorms.Domain.Entities
{
    /// <summary>
    /// Stores monthly fee amounts for each dorm type per dorm location.
    /// This separates the multivalued attribute into its own table (1NF).
    /// </summary>
    public class DormLocationMonthlyFee : BaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(DormLocation))]
        public int DormLocationId { get; set; }

        /// <summary>
        /// The dorm type ID (1=Regular, 2=Premium, 3=Hotel, etc.)
        /// This is stored as an int to match the DormType enum value
        /// </summary>
        [Required]
        public int DormTypeId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyFeeAmount { get; set; }

        // Navigation Properties
        public virtual DormLocation DormLocation { get; set; }
    }
}
