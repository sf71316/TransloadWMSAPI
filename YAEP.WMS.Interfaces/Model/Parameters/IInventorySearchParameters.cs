using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YAEP.WMS.Interfaces
{
    public interface IInventorySearchParameters
    {
        /// <summary>
        /// Item UID array
        /// </summary>
        IEnumerable<Guid> PHierarchy { get; set; }
        IEnumerable<string> CHierarchy { get; set; }
        Guid? CustomerUID { get; set; }
        Guid? WarehouseUID { get; set; }
        // Transload 專用：多選必填的客戶 / 倉庫清單（array）。一般在庫仍用上方單值欄位。
        List<Guid> CustomerUIDs { get; set; }
        List<Guid> WarehouseUIDs { get; set; }
        //Guid? AreaUID { get; set; }
        //Guid? BinUID { get; set; }
        //Guid? SlotUID { get; set; }
    }
}
