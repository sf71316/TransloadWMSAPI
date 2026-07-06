using System;
using System.Collections.Generic;
using System.Linq;
using YAEP.WMS.Cache.Models;

namespace YAEP.WMS.Cache.Redis.Controllers
{
    public class BoardRedisController : AbstractDefaultConnectSettingController<Board>
    {
        public BoardRedisController() : base(o => o.ID)
        {
            this.AppendIndex(nameof(Board.IsLoaded), o => o.IsLoaded);
            this.AppendIndex(nameof(Board.ExpiresAt), o => o.ExpiresAt); 
        }

        public void SetLoaded(string key, bool isLoaded)
        {
            // 修正：原本硬寫 IsLoaded = true，忽略參數 → SetIsInitialized(false) 形同無效(永遠 true)，
            // 導致無法把系統切回「準備中」。改為照 isLoaded 參數寫。唯一呼叫者為 DrKnowAll.SetIsInitialized。
            this.Delete(key);
            this.Create(new Board()
            {
                ID = key,
                IsLoaded = isLoaded
            });

        }

 

    }

}
