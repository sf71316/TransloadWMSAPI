using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YAEP.Data.ORM.Interfaces;
using YAEP.Interfaces;
using YAEP.Utilities;
using YAEP.WMS.Constant;
using YAEP.WMS.Constant.Enums;
using YAEP.WMS.DAL.Model;
using YAEP.WMS.Interfaces;
using General.Data.ColumnMapper;
using General.Data.SQLConditionConverter;
using General.Data.SQLConditionConverter.Interfaces;
using YAEP.WMS.DAL.Extension;

namespace YAEP.WMS.DAL.Repository
{
    public class ManifestRepository<T> : AbstractRepository<T>, IManifestRepository where T : class, IManifestModel
    {
        public ManifestRepository(IRepositoryHandler<T> handler) : base(handler)
        {
            this._Handler.IsAutoHandleError = false;

        }

        public IActionResult<bool> Add(IManifestModel Model)
        {
            var rs = ActionResultTemplates.Result<bool>();

            rs.Content = this._Handler.CreateByDynamic(Model);
            rs.Success = true;


            return rs;
        }

        public IActionResult<bool> Delete(IManifestDeleteParameters Parameters)
        {
            var rs = ActionResultTemplates.Result<bool>();
            try
            {
                rs.Content = this._Handler.DeleteByDynamicConditions(new { UID = Parameters.UID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }
        public IActionResult<bool> Update(dynamic Model)
        {
            this._Handler.IsAllUpdate = false;
            var rs = ActionResultTemplates.Result<bool>();
            try
            {
                var condition = new { UID = Model.UID };
                rs.Content = this._Handler.UpdateByDynamicConditions(Model, condition);
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        private string getCondition(IManifestSearchParameters Parameters)
        {
            List<string> Condition = new List<string>();
            if (Parameters.CustomerList != null && Parameters.CustomerList.Length > 0 && Parameters.CustomerList.All(p => p != Guid.Empty))
            {
                Condition.Add("([Party].UID IN @CustomerList)");
            }
            if (Parameters.Customer != null)
            {
                Condition.Add("([Party].UID = @Customer)");
            }
            if (Parameters.Warehouse != null && Parameters.Warehouse.Length > 0 && Parameters.Warehouse.All(p => p != Guid.Empty))
            {
                Condition.Add("([Warehouse].UID IN @Warehouse)");
            }
            if (Parameters.Type.HasValue)
            {
                Condition.Add("([Manifest].Type=@Type)");
            }
            if (Parameters.Option?.ToLower() == "vesselref")
            {
                Condition.Add("([Vessel].RefNo LIKE @OptionText)");
                Parameters.OptionText = "%" + Parameters.OptionText + "%";
            }
            else if (Parameters.Option?.ToLower() == "vesselname")
            {
                Condition.Add("([Vessel].Name LIKE @OptionText)");
                Parameters.OptionText = "%" + Parameters.OptionText + "%";
            }
            else if (Parameters.Option?.ToLower() == "bolref")
            {
                Condition.Add("([Bol].RefNo LIKE @OptionText)");
                Parameters.OptionText = "%" + Parameters.OptionText + "%";
            }
            else if (Parameters.Option?.ToLower() == "bolname")
            {
                Condition.Add("([Bol].Name LIKE @OptionText)");
                Parameters.OptionText = "%" + Parameters.OptionText + "%";
            }
            if (!string.IsNullOrEmpty(Parameters.manifestid))
            {
                Condition.Add("([Manifest].ID LIKE @manifestid)");
                Parameters.manifestid = "%" + Parameters.manifestid + "%";
            }
            if (!string.IsNullOrEmpty(Parameters.manifestname))
            {
                Condition.Add("([Manifest].Name LIKE @manifestname)");
                Parameters.manifestname = "%" + Parameters.manifestname + "%";
            }
            if (!string.IsNullOrEmpty(Parameters.manifestref))
            {
                Condition.Add("([Manifest].RefNo LIKE @manifestref)");
                Parameters.manifestref = "%" + Parameters.manifestref + "%";
            }
            if (Parameters.PHierarchy?.Count() > 0)
            {
                Condition.Add("(ManifestItem.ItemUID IN @PHierarchy)");
            }
            Condition.Add("([Manifest].Status  >0)");
            //Condition.Add("([Bol].Status  >0 OR [Bol].UID IS NULL)");
            //Condition.Add("([Vessel].Status  >0 OR [Vessel].UID IS NULL)");
            return Condition.Count > 0 ? "WHERE " + string.Join("AND", Condition) : "";
        }

        public IActionResult<IManifestModel> GetInfo(Guid ManifestUID)
        {
            var rs = ActionResultTemplates.Result<IManifestModel>();
            try
            {
                rs.Content = this._Handler.Retrieve(ManifestUID);
                if (rs.Content.Status == (int)ManifestStatus.Void)
                {
                    rs.Content = null;
                }

                rs.Success = true;

            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }
        public IActionResult<IEnumerable<IManifestModel>> GetList(object condition)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<IManifestModel>>();
            try
            {
                rs.Content = this._Handler.RetrieveCollectionByDynamicConditions(condition).Where(p => p.Status > (int)ManifestStatus.Void);
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
                throw ex;
            }
            return rs;
        }
        public IActionResult<IEnumerable<IManifestModel>> GetListBySQLConverter(IQueryConditionExtractor conditionExtractor)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<IManifestModel>>();
            try
            {
                var query = @"SELECT *  FROM [WMS_Manifest]  WHERE {0}";
                query = string.Format(query, conditionExtractor.Translate());
                var param = conditionExtractor.Parameters.ConvertDapperParameters();
                if (param.ParameterNames.Count() > 0)
                {
                    rs.Content = this._Handler.Instance.Query<ManifestInnerModel>(query, param);
                    rs.Success = true;
                }
                else
                {
                    rs.Success = false;
                    rs.Message = "must have parameter";
                }


            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
                throw ex;
            }
            return rs;
        }
        public IActionResult<IEnumerable<ILocationMapping>> GetWarehouseMapping()
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ILocationMapping>>();
            var query = @"select * from WMS_LocationMapping";
            rs.Content = this._Handler.Instance.Query<LocationMappingInnerModel>(query, null);
            rs.Success = true;
            return rs;
        }
        public IActionResult<IEnumerable<R>> GetManifestList<R>(IManifestSearchParameters Parameters)
            where R : class, IManifestListViewModel
        {
            var rs = ActionResultTemplates.Result<IEnumerable<R>>();
            var query = @"SELECT [Manifest].PartyUID,[Manifest].WarehouseUID,[Manifest].UID,[Manifest].Name ManifestName,[Manifest].ID ManifestNo ,[Manifest].Type,[Manifest].Status,[Party].Name CustNo,
                          [Manifest].RefNo
                          FROM [WMS_Manifest] AS [Manifest]
                          INNER JOIN [WMS_Warehouse] AS [Warehouse] ON  [Manifest].WarehouseUID=[Warehouse].UID
                          LEFT JOIN [WMS_Manifest_Item_List] AS [ManifestItem] ON [Manifest].UID=[ManifestItem].ManifestUID AND [ManifestItem].Status>0                  
                          LEFT JOIN [WMS_Bol] AS [Bol] ON [Bol].ManifestUID=[Manifest].UID AND [Bol].Status  >0
                          LEFT JOIN [WMS_Vessel] AS [Vessel] ON [Vessel].BolUID=[Bol].UID AND [Vessel].Status  >0 
						  INNER JOIN [YAEP_Party] AS [Party] ON [Party].UID=[Manifest].PartyUID
						  INNER JOIN [YAEP_Party_Type_Relation] AS [PartyRelation] ON [PartyRelation].PartyUID=[Manifest].PartyUID and [PartyRelation].Status>0
						  INNER JOIN [YAEP_Party_Type] AS [PartyType] on [PartyType].UID=[PartyRelation].TypeUID 
						  {0}
						  Group by [Manifest].ID,[Manifest].UID,[Manifest].Name ,[Manifest].Type,[Manifest].Status,[Party].Name,[Manifest].RefNo,[Manifest].PartyUID,
                                    [Manifest].WarehouseUID,[Manifest].Createdon
                          ORDER BY [Manifest].Createdon DESC";
            try
            {
                query = string.Format(query, this.getCondition(Parameters));
                rs.Content = this._Handler.Instance.Query<R>(
                query, Parameters);
                foreach (var item in rs.Content)
                {
                    item.StatusName = item.Status.ToString();
                    item.TypeName = item.Type.ToString();
                }
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        public IActionResult<ITransloadInboundListResult> GetTransloadInboundList(Guid? customerUID, int? status, string key)
        {
            var rs = ActionResultTemplates.Result<ITransloadInboundListResult>();
            // 先把符合條件的入庫 Manifest UID 篩進暫存表 #M，三個結果集都以 #M 為界，避免重複篩選邏輯。
            // 結果集1（每 manifest 一列）彙總走互不干擾的 LEFT JOIN 子查詢：
            //   ContainerCount ← BOL→Vessel                   (COUNT DISTINCT Vessel)
            //   ReceivedQty    ← WorkOrder→Ticket→TicketInfo   (SUM ActQty, Ticket.Type=Receiving 100)  ＝實到數量(原生包裝單位)
            //   OnhandQty      ← BOL→Vessel→PayLoad            (SUM Quantity, Type=Stock 1)              ＝在倉數量(原生包裝單位)
            //   ArrivalDate    ← BOL→Vessel                    (MIN Vessel.ArrivalDate)                  ＝最早到倉日
            // 結果集2＝在倉 by package、結果集3＝收貨 by package(DISTINCT)，交 API 層解析 UOM 名稱。
            var query = @"
                SELECT M.UID INTO #M
                FROM WMS_Manifest M
                WHERE M.Type=1 AND M.Status>0
                  AND (@CustomerUID IS NULL OR M.PartyUID=@CustomerUID)
                  AND (@Status IS NULL OR M.Status=@Status)
                  AND (@Key IS NULL
                       OR M.Name LIKE '%'+@Key+'%'
                       OR EXISTS (SELECT 1 FROM WMS_BOL B2
                                  INNER JOIN WMS_Vessel V2 ON V2.BolUID=B2.UID AND V2.Status>0
                                  WHERE B2.ManifestUID=M.UID AND B2.Status>0 AND V2.RefNo LIKE '%'+@Key+'%'));

                SELECT M.UID, M.Name AS ManifestName, M.ID AS ManifestNo,
                       M.PartyUID, M.WarehouseUID, M.Description, M.Status, M.CreatedOn,
                       ISNULL(VC.ContainerCount,0) AS ContainerCount,
                       ISNULL(RC.ReceivedQty,0)    AS ReceivedQty,
                       ISNULL(PL.OnhandQty,0)      AS OnhandQty,
                       AD.ArrivalDate              AS ArrivalDate
                FROM WMS_Manifest M
                INNER JOIN #M ON #M.UID = M.UID
                LEFT JOIN (
                    SELECT B.ManifestUID, COUNT(DISTINCT V.UID) AS ContainerCount
                    FROM WMS_BOL B
                    INNER JOIN WMS_Vessel V ON V.BolUID=B.UID AND V.Status>0
                    WHERE B.Status>0
                    GROUP BY B.ManifestUID
                ) VC ON VC.ManifestUID = M.UID
                LEFT JOIN (
                    SELECT WO.ManifestUID, SUM(TI.ActQty) AS ReceivedQty
                    FROM WMS_WorkOrder WO
                    INNER JOIN WMS_Ticket T ON T.WorkOrderUID=WO.UID AND T.Status>0 AND T.Type=100
                    INNER JOIN WMS_TicketInfo TI ON TI.TicketUID=T.UID AND TI.Status>0
                    WHERE WO.Status>0
                    GROUP BY WO.ManifestUID
                ) RC ON RC.ManifestUID = M.UID
                LEFT JOIN (
                    SELECT B.ManifestUID, SUM(PL.Quantity) AS OnhandQty
                    FROM WMS_BOL B
                    INNER JOIN WMS_Vessel  V  ON V.BolUID=B.UID AND V.Status>0
                    INNER JOIN WMS_PayLoad PL ON PL.VesselUID=V.UID AND PL.Status>0 AND PL.Type=1
                    WHERE B.Status>0
                    GROUP BY B.ManifestUID
                ) PL ON PL.ManifestUID = M.UID
                LEFT JOIN (
                    SELECT B.ManifestUID, MIN(V.ArrivalDate) AS ArrivalDate
                    FROM WMS_BOL B
                    INNER JOIN WMS_Vessel V ON V.BolUID=B.UID AND V.Status>0
                    WHERE B.Status>0
                    GROUP BY B.ManifestUID
                ) AD ON AD.ManifestUID = M.UID
                ORDER BY M.CreatedOn DESC;

                SELECT B.ManifestUID, PL.PackageUID, SUM(PL.Quantity) AS Qty
                FROM WMS_BOL B
                INNER JOIN #M ON #M.UID = B.ManifestUID
                INNER JOIN WMS_Vessel  V  ON V.BolUID=B.UID AND V.Status>0
                INNER JOIN WMS_PayLoad PL ON PL.VesselUID=V.UID AND PL.Status>0 AND PL.Type=1
                WHERE B.Status>0
                GROUP BY B.ManifestUID, PL.PackageUID;

                SELECT DISTINCT WO.ManifestUID, WOPL.PackageUID, 0 AS Qty
                FROM WMS_WorkOrder WO
                INNER JOIN #M ON #M.UID = WO.ManifestUID
                INNER JOIN WMS_Ticket T ON T.WorkOrderUID=WO.UID AND T.Status>0 AND T.Type=100
                INNER JOIN WMS_TicketInfo TI ON TI.TicketUID=T.UID AND TI.Status>0
                INNER JOIN WMS_WorkOrder_Pod WOP ON WOP.UID=TI.WorkOrderPodUID AND WOP.Status>0
                INNER JOIN WMS_WorkOrder_Payload WOPL ON WOPL.WorkOrderPodUID=WOP.UID AND WOPL.Status>0
                WHERE WO.Status>0;

                DROP TABLE #M;";
            try
            {
                var result = this._Handler.Instance.QueryMultiple(query,
                    new { CustomerUID = customerUID, Status = status, Key = key });
                // 立即 ToList 物化（GridReader 後續會被釋放、#M 會被 DROP）。
                var rows = result.Read<TransloadInboundRowInnerModel>().ToList();
                var onhandPackages = result.Read<TransloadInboundPackageInnerModel>().ToList();
                var receivedPackages = result.Read<TransloadInboundPackageInnerModel>().ToList();
                rs.Content = new TransloadInboundListResult
                {
                    Rows = rows,
                    OnhandPackages = onhandPackages,
                    ReceivedPackages = receivedPackages
                };
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        public IActionResult<IEnumerable<ITransloadInventoryRowViewModel>> GetTransloadInventoryList(Guid? customerUID, string key)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadInventoryRowViewModel>>();
            // 粒度 = 在庫 PayLoad：Type=Stock 1、Status=Active 500（已上架可用庫存）。
            // 容器/客戶/倉/到倉日經 PayLoad.VesselUID→Vessel→BOL→Manifest；SKU 經 YAEP_Item。
            // Key 同時比對 SKU(Item.ID) 與 ConNo(Vessel.RefNo)；OnHandPcs 交 BLL 換算。
            var query = @"
                SELECT
                    PL.UID            AS PayLoadUID,
                    PL.ItemUID        AS ItemUID,
                    I.ID              AS SKU,
                    I.Name            AS ItemName,
                    M.PartyUID        AS PartyUID,
                    M.WarehouseUID    AS WarehouseUID,
                    PL.PackageUID     AS PackageUID,
                    PL.Quantity       AS Qty,
                    V.RefNo           AS ConNo,
                    V.SealNo          AS SealNo,
                    V.ContainerSize   AS ContainerSize,
                    V.LoadingType     AS LoadingType,
                    V.StackableType   AS StackableType,
                    M.UID             AS ManifestUID,
                    V.ArrivalDate     AS ArrivalDate
                FROM WMS_PayLoad PL
                INNER JOIN WMS_Vessel   V ON V.UID = PL.VesselUID AND V.Status>0
                INNER JOIN WMS_BOL      B ON B.UID = V.BolUID     AND B.Status>0
                INNER JOIN WMS_Manifest M ON M.UID = B.ManifestUID AND M.Status>0
                LEFT  JOIN YAEP_Item    I ON I.UID = PL.ItemUID
                WHERE PL.Type=1 AND PL.Status=500
                  AND (@CustomerUID IS NULL OR M.PartyUID=@CustomerUID)
                  AND (@Key IS NULL OR I.ID LIKE '%'+@Key+'%' OR V.RefNo LIKE '%'+@Key+'%')
                ORDER BY PL.CreatedOn DESC;";
            try
            {
                rs.Content = this._Handler.Instance.Query<TransloadInventoryRowInnerModel>(query,
                    new { CustomerUID = customerUID, Key = key });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        public IActionResult<bool> ChangeManifestStatus(Guid manifestUID, ManifestStatus status, string modifiedBy = "")
        {

            var rs = ActionResultTemplates.Result<bool>();
            //try
            //{
            var _manifest = this._Handler.UpdateByDynamicConditions(
                new { Status = (int)status, ModifiedBy = modifiedBy, ModifiedOn = DateTime.UtcNow },
                new { UID = manifestUID });
            rs.Content = _manifest;
            rs.Success = true;
            //}
            //catch (Exception ex)
            //{
            //    rs.Message = ex.Message;
            //    rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
            //    rs.Success = false;
            //    rs.InnerException = ex;
            //    this.OnExpcetion(ex);
            //}
            return rs;
        }

        public IActionResult<IManifestModel> GetData(object condition)
        {
            var rs = ActionResultTemplates.Result<IManifestModel>();
            try
            {
                rs.Content = this._Handler.RetrieveCollectionByDynamicConditions(condition).Where(p => p.Status > (int)ManifestStatus.Void).FirstOrDefault();
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
                throw ex;
            }
            return rs;
        }

        public IActionResult<IEnumerable<IManifestModel>> GetDataFromBOL(IEnumerable<Guid> bolUIDs)
        {

            var rs = ActionResultTemplates.Result<IEnumerable<IManifestModel>>();
            try
            {
                var query = @"SELECT WM.* FROM WMS_Manifest [WM]
                              INNER JOIN WMS_BOL AS [BOL] ON [WM].UID=[BOL].ManifestUID AND [WM].Status>0
                              WHERE [BOL].Status>0 AND [BOL].UID in @bolUIDs";
                rs.Content = this._Handler.Instance.Query<ManifestInnerModel>(query, new { bolUIDs = bolUIDs });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }
    }
}
