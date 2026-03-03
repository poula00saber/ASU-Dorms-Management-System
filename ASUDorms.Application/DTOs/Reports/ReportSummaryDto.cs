using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ASUDorms.Application.DTOs.Reports
{
    public class ReportSummaryDto
    {
        public int TotalStudents { get; set; }
        public int TotalAbsences { get; set; }
        public int TotalMissedBreakfasts { get; set; }
        public int TotalMissedLunches { get; set; }
        public int TotalMissedDinners { get; set; }
        public int TotalMissedMeals { get; set; }
        public decimal TotalPenalty { get; set; }

        /// <summary>
        /// Number of students whose missed meal fees have been paid
        /// </summary>
        public int PaidStudents { get; set; }

        /// <summary>
        /// Number of students whose missed meal fees are still unpaid
        /// </summary>
        public int UnpaidStudents { get; set; }

        /// <summary>
        /// Total penalty amount that has been paid
        /// </summary>
        public decimal PaidPenalty { get; set; }

        /// <summary>
        /// Total penalty amount still unpaid
        /// </summary>
        public decimal UnpaidPenalty { get; set; }
    }
}
