# 上線部署 Checklist — Cache 維運工具 + Team Group 補資料

> 對象：正式機 `wms.capbarbell.com:8066`（IIS）/ DB `13.57.134.182 / WMS`
> 建議於**低流量 / 維護時段**執行（重整快取期間整站會顯示「準備中」）。

---

## 0. 這版改了什麼（摘要）
- 新增 **CacheController**（`/api/Cache/Health|Status|Reload`）：快取健康檢查、重整進度監看、強制重整。
- **DrKnowAll Redis 連線洩漏修正**（singleton `Rc.*`，解正式機 `max number of clients reached`）。
- **Reload 維護窗**：重整期間 `IsInitialized=false` → 一般請求收 -100「準備中」，避免讀到半載快取（T2-NA／收貨失敗那類）。
- **`BoardRedisController.SetLoaded` bug 修正**（原忽略參數硬寫 true，害 IsInitialized 設不成 false）。
- 其他：AddProduct 防呆、出貨 AvailableEach、假缺貨修正、GetInventory 效能。
- 安全：CacheController 掛 `[InternalOnly]`（僅本機/內網/白名單 IP，否則 403）。

---

## 1. 部署內容

### 1a. DLL（**Release** 重建後覆蓋；整包 bin 覆蓋最保險）
- `YAEP.WMS.API.dll`
- `YAEP.WMS.Cache.dll` ← 連線洩漏修 + 三支端點 + SetLoaded 修
- `YAEP.WMS.BLL.dll`
- `YAEP.WMS.DAL.dll`
- `YAEP.WMS.Interfaces.dll`
- `YAEP.Data.NoSql.Redis.dll` ← RD 修正的版本（連線池），與上面一起上

### 1b. Web.config（正式機）新增一行 appSettings
```xml
<add key="YAEP.WMS.API.CacheOps.AllowedIPs" value="127.,::1,192.168.,10.,172.,59.126.229.56"/>
```
> 逗號分隔 IP 前綴（StartsWith 比對）。**沒設此 key 會落到程式預設（不含 59.126.229.56）→ 你的外部 IP 會被擋。**
> ⚠ 若站台前有反向代理/LB，這裡看到的是代理 IP，需改放代理 IP（見 §7）。

---

## 2. 部署步驟（順序）
1. 公告維護窗 / 確認低流量。
2. 覆蓋 §1a 的 DLL。
3. 加 §1b 的 Web.config key。
4. 跑 §3 的 Team Group SQL（正式機 DB）。
5. 重啟站台（IIS recycle / 重啟 app pool）。
6. 重整快取：§4（按 Reload + 監看 Status）。
7. 驗證：§5。

---

## 3. Team Group 補資料 SQL（正式機 `13.57.134.182 / WMS`，SSMS 執行；冪等）
> 解「收貨完成失敗」：正式機 T2 倉庫群組 `2bb00716` 底下缺 team「T2- Team 01」+ 成員 → AddWorkder 無對象可指派。

```sql
-- 1) team group
IF NOT EXISTS (SELECT 1 FROM YAEP_Group WHERE UID='3b8666cf-c225-426b-a671-465a1cfe771c')
INSERT INTO YAEP_Group (UID, ID, ParentUID, Name, Description, Abbrev, Type, Status, Sort, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, DefaultRoleUID)
VALUES ('3b8666cf-c225-426b-a671-465a1cfe771c', 'T2- Team 01', '2bb00716-83d5-4df1-9bc8-fa0d1a92a116',
        'T2- Team 01', 'T2- Team 01', '', 800, 1, 0, 'admin', GETDATE(), 'admin', GETDATE(),
        'b65648bc-3e3c-4b8a-8d0a-44b359e219d4');

-- 2) 成員（正式機帳號：admin + T2WMS-InternalService）
IF NOT EXISTS (SELECT 1 FROM YAEP_GroupMembership WHERE GroupUID='3b8666cf-c225-426b-a671-465a1cfe771c' AND UserUID='6c1577a2-e855-48bf-9402-1a4e602739b2')
INSERT INTO YAEP_GroupMembership (GroupUID, UserUID, CreatedBy, CreatedOn)
VALUES ('3b8666cf-c225-426b-a671-465a1cfe771c', '6c1577a2-e855-48bf-9402-1a4e602739b2', 'admin', GETDATE());  -- admin

IF NOT EXISTS (SELECT 1 FROM YAEP_GroupMembership WHERE GroupUID='3b8666cf-c225-426b-a671-465a1cfe771c' AND UserUID='13ab69af-c2f8-4d67-8ba0-0007093c7fb3')
INSERT INTO YAEP_GroupMembership (GroupUID, UserUID, CreatedBy, CreatedOn)
VALUES ('3b8666cf-c225-426b-a671-465a1cfe771c', '13ab69af-c2f8-4d67-8ba0-0007093c7fb3', 'admin', GETDATE());  -- T2WMS-InternalService
```
> 註：DefaultRole `b65648bc` 在正式機是「21DG - Team 01」的 role（UID 沿用），FK 有效、不影響收貨；要乾淨可日後改 T2 專屬 role。

---

## 4. 重整快取（維護窗）
> 重啟站台**不會**重整快取（IsInitialized 存 Redis、loadCache 被跳過）→ 必須主動觸發。**不要執行中盲清整個 Redis**。
>
> 💡 主機本地端可用 **`docs/Cache-Ops.ps1`**（走 curl，主機無內建 curl 時用 `-CurlPath` 指定）：
> ```
> .\Cache-Ops.ps1 -CurlPath "C:\tools\curl.exe"                      # 重整全部+監看到完成
> .\Cache-Ops.ps1 -Scope product,party -CurlPath "C:\tools\curl.exe" # 分組多選
> .\Cache-Ops.ps1 -Action status -CurlPath "C:\tools\curl.exe"       # 看進度
> .\Cache-Ops.ps1 -Action health  -Token "<jwt>" -CurlPath "C:\tools\curl.exe"
> ```
> 預設打 `https://localhost:8066`；IIS 綁定為主機名時用 `-BaseUrl` 指定。

1. 觸發（白名單 IP 或伺服器本機）：
   ```
   GET https://wms.capbarbell.com:8066/api/Cache/Reload            ← 全部(14 類)
   GET https://wms.capbarbell.com:8066/api/Cache/Reload?scope=product       ← 只重整某分組
   GET https://wms.capbarbell.com:8066/api/Cache/Reload?scope=product,party ← 多選(逗號分隔)
   ```
   - scope 值：`all`(預設) / `geo` / `party` / `warehouse` / `product`。只動單一領域時用對應分組可大幅縮短維護窗（如 `party` 約數百 ms）。
2. 監看進度直到 `CompletedSteps=TotalSteps、IsReloading=false`：
   ```
   GET https://wms.capbarbell.com:8066/api/Cache/Status
   ```
3. 重整期間整站一般功能顯示「準備中」（-100），完成後自動恢復。全量 370k 約數分鐘；分組視內容快很多。
   - 已在重整中再觸發 → 回 `Queued=false`（原子守衛，不會並行）。萬一異常卡「準備中」→ 重啟站台會自動重整恢復。

---

## 5. 驗證

### 5a. 快取
```
GET /api/Cache/Health   （需帶 token）
```
各類 `RedisCount vs DbCount` 應為 `OK`（無 `EMPTY!`）；`IsInitialized=true`。

### 5b. Team group / 收貨（正式機 DB，唯讀）
```sql
-- team 應有 1 筆
SELECT UID, ID, Name FROM YAEP_Group WHERE ParentUID='2bb00716-83d5-4df1-9bc8-fa0d1a92a116';
-- 成員應有 2 筆
SELECT gm.UserUID, u.Account FROM YAEP_GroupMembership gm LEFT JOIN YAEP_User u ON u.UID=gm.UserUID
WHERE gm.GroupUID='3b8666cf-c225-426b-a671-465a1cfe771c';
```
- 再**新建一張入庫**（舊的卡 400 不會自動補完）→ 應指派到 team、完成到 **Status 500**、落 onhand。
```sql
SELECT m.ID, m.RefNo, m.Status,
  (SELECT COUNT(*) FROM WMS_PayLoad pl JOIN WMS_Vessel v ON v.UID=pl.VesselUID JOIN WMS_BOL b ON b.UID=v.BolUID
     WHERE b.ManifestUID=m.UID AND pl.Type=1 AND pl.Status=500) AS Stock500
FROM WMS_Manifest m WHERE m.RefNo='（新測試單）';
```

---

## 6. 端點速查
| 端點 | 方法 | Auth | 用途 |
|---|---|---|---|
| `/api/Cache/Health` | GET | 內網 + token | Redis vs DB 筆數對照 |
| `/api/Cache/Status` | GET | 內網（免 token） | 重整進度（可重整中監看）|
| `/api/Cache/Reload` | GET/POST | 內網（免 token） | 強制重整（維護窗）；`?scope=all\|geo\|party\|warehouse\|product`（可多選）|

---

## 7. 待確認 / 風險
- **反向代理**：部署後從瀏覽器打 `/api/Cache/Status`：通＝直連 IIS、白名單生效；**403＝可能前面有代理（看到代理 IP）**，需把代理 IP 列入白名單，或改讀 `X-Forwarded-For`（XFF 可偽造，要配合「只信任已知代理來源」）。
- **維護窗**：Reload 期間整站顯示「準備中」→ 務必低流量時段。
- **舊卡單**：先前卡 Status 400 的入庫單不會因補 team / 重整快取而自動完成，需作廢重收或人工處理。
