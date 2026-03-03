using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASUDorms.Domain.Entities
{
    /// <summary>
    /// Stores dorm type configurations with their names and monthly fee amounts per location.
    /// Replaces the enum-based approach with a more flexible, database-driven configuration.
    /// </summary>
    public class DormTypeConfiguration : BaseEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(DormLocation))]
        public int DormLocationId { get; set; }

        /// <summary>
        /// Dorm type name (e.g., "Regular", "Premium", "Hotel")
        /// </summary>
        [Required]
        [MaxLength(50)]
        public string DormTypeName { get; set; }

        /// <summary>
        /// Monthly fee amount for this dorm type at this location
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyFeeAmount { get; set; }

        // Navigation Properties
        public virtual DormLocation DormLocation { get; set; }
    }
}
