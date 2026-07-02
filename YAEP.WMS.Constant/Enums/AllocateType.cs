using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YAEP.Utilities.Attributes;

namespace YAEP.WMS.Constant.Enums
{
    public enum AllocateType
    {
        [EnumFieldInfo(Sort = 1)]
        GeneralAllocate = 100,
        [EnumFieldInfo(Sort = 2)]
        FutureAllocate = 200,
        /// <summary>Transload 出貨配貨：指定 onhand PayloadUID 直接扣；未指定則依 WMS_Vessel.ArrivalDate FIFO。走 TransloadAllocatePlanner。</summary>
        [EnumFieldInfo(Sort = 3)]
        TransloadAllocate = 300,
    }
}
