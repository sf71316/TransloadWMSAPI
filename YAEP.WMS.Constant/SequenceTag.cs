using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YAEP.WMS.Constant
{
    public class SequenceBelongTag
    {
        public const string MANIFEST_TAG = "M";
        public const string TRANSLOAD_MANIFEST_TAG = "TM";   // Transload 進出庫 manifest 取號計數器(與 M 隔離；key=客戶-IB/OB-年)
        public const string MANIFEST_ITEM_TAG = "MI";
        public const string BOL_TAG = "B";
        public const string VESSEL_TAG = "V";
        public const string VESSEL_MANIFEST_TAG = "VI";
        public const string WORKORDER_TAG = "W";
        public const string WORKORDER_POD_TAG = "WP";
        public const string WORKORDER_PAYLOAD_TAG = "WPL";
        public const string TICKET_TAG = "T";
        public const string TICKET_INFO_TAG = "TI";
        public const string POD_TAG = "WP";
        public const string PAYLOAD_TAG = "WPL";
        public const string SLOT_TAG = "S-";
        public const string BIN_TAG = "B-";
        public const string AREA_TAG = "A-";
        public const string BULKPICK_TAG = "BulkPick";
        public const string BULKPICK_INFO_TAG = "BulkPickInfo";
    }
    public class SequenceTag
    {
        public const string MANIFEST_TAG = "M";
        public const string MANIFEST_ITEM_TAG = "MI";
        public const string BOL_TAG = "Bol";
        public const string VESSEL_TAG = "Vessel";
        public const string VESSEL_MANIFEST_TAG = "V.I";
        public const string WORKORDER_TAG = "W";
        public const string WORKORDER_POD_TAG = "W.P";
        public const string WORKORDER_PAYLOAD_TAG = "W.P.L";
        public const string TICKET_TAG = "T";
        public const string TICKET_INFO_TAG = "T.I";
        public const string POD_TAG = "Pod";
        public const string PAYLOAD_TAG = "Payload";
        public const string SLOT_TAG = "Slot";
        public const string BIN_TAG = "Bin";
        public const string AREA_TAG = "Area";
        public const string BULKPICK_TAG = "BP";
        public const string BULKPICK_INFO_TAG = "I";
    }
}
