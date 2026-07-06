using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using YAEP.Core.Item.Interfaces.Models;
using YAEP.WMS.Constant.Enums;

namespace YAEP.WMS.Interfaces
{
    public interface IAllocatedRequest
    {
        bool UsePackingStation { get; set; }
        DateTime ETD { get; set; }
        string RequestBy { get; set; }
        /// <summary>操作者帳號(前端指定，寫入 WMS_Manifest.CreatedBy；未給則退回 RequestBy)。</summary>
        string CreatedBy { get; set; }
        Guid WarehouseUID { get; set; }
        Guid CustomerUID { get; set; }
        string RefNo { get; set; }
        string CustomerPartyName { get; set; }
        string ReceiverUrl { get; set; }
        string ReceiverSecret { get; set; }
        string ShipToAddress { get; set; }
        string ShipToZip { get; set; }
        string ShipToCity { get; set; }
        string ShipToState { get; set; }
        string ShipToCountry { get; set; }
        /// <summary>出貨追蹤號(寫入 WMS_BOL.TrackingNumber)。Transload 出貨表頭欄位。</summary>
        string TrackingNumber { get; set; }
        /// <summary>承運商(自由文字，寫入 WMS_BOL.Carrier)。Transload 出貨表頭欄位。</summary>
        string Carrier { get; set; }
        int OrderType { get; set; }
        bool PassPackageVersion { get; set; }
        AllocateType AllocateMode { get; set; }
        IList<IAllocatedItemRequest> Items { get; set; }
    }
    public interface IAllocatedItemRequest
    {
        IList<IItemModel> VirtualItems { get; set; }
        PackingStationCarrier? Carrier { get; set; }
        Guid ManifestItemUID { get; set; }
        Guid VesselManifestUID { get; set; }
        Guid ShipPackageUID { get; set; }
        Guid ShipViaUID { get; set; }
        int PalletID { get; set; }
        string PalletBarcode { get; set; }
        int Line_No { get; set; }
        int ComponentType { get; set; }
        string ItemNo { get; set; }
        string ParentItemNo { get; set; }
        string VirtualItemParentItemNo { get; set; }
        int Qty { get; set; }
        bool UseMiniPackage { get; set; }
        int ShipViaNo { get; set; }
        bool IsHasVirtualItem { get; set; }
        int AllocatedOnhandType { get; set; }
        Guid? ItemGroupUID { get; set; }
        /// <summary>Transload 指定來源 onhand Stock PayloadUID(只從此 payload 扣)。null＝不指定，走 ArrivalDate FIFO。僅 TransloadAllocate 模式使用。</summary>
        Guid? SourcePayloadUID { get; set; }
    }
}
