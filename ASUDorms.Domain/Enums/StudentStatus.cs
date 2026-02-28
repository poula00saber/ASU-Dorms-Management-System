using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ASUDorms.Domain.Enums
{
    public enum StudentStatus
    {
        NewStudent = 1,
        OldStudent = 2
    }

    public enum Religion
    {
        Muslim = 1,
        Christian = 2,
        Other = 3
    }

    public enum DormType
    {
        Regular = 1,
        Premium = 2,
        Hotel=3,
    }

    public enum UserRole
    {
        Registration = 1,
        Restaurant = 2,
        User = 3 

    }
    public enum PaymentType
    {
        MonthlyFee = 1,      // رسوم شهرية
        MissedMealPenalty = 2, // غرامة وجبات فائتة
        LostReplacement=3,
        Other = 4
    }

    public enum OutstandingReason
    {
        MonthlyFees = 1,       // رسوم شهرية
        MissedMeals = 2,       // وجبات فائتة
        LostReplacement = 3,   // بدل فاقد
        Other = 4              // أخرى
    }
}


