using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Enums
{
    public enum OrderStatus
    {
        Pending = 0,
        Preparing = 1,
        ReadyForPickup = 2,
        Completed = 3,
        Cancelled = 4
    }
}
