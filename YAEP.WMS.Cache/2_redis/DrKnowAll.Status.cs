using System;
using System.Collections.Generic;
using System.Linq;

namespace YAEP.WMS.Cache.Redis
{
    public static partial class DrKnowAll
    {
        // ===== 快取重載進度追蹤(供 CacheStatus 端點監看 370k 大快取重整) =====
        private static readonly object _statusLock = new object();
        private static bool _isReloading;
        private static DateTime? _reloadStartedAt;
        private static DateTime? _reloadFinishedAt;
        private static int _reloadTotal;
        private static string _reloadCurrentKey;
        private sealed class KeyTiming { public string Key; public long Ms; public bool Ok; }
        private static readonly List<KeyTiming> _reloadCompleted = new List<KeyTiming>();

        /// <summary>
        /// 原子地宣告「開始重整」：若已在重整中回 false(呼叫端應拒絕重複觸發)。
        /// 用於 API 端點「同步」卡關——避免「Queued 之後、背景 BeginAll 之前」的空窗讓第二個請求溜進來造成並行重整
        /// (並行會讓進度錯亂、且 IsInitialized 兩進兩出可能卡在 false)。背景結束的 ReloadStatus_EndAll 會清旗標。
        /// </summary>
        public static bool TryBeginReload()
        {
            lock (_statusLock)
            {
                if (_isReloading) return false;
                _isReloading = true;
                return true;
            }
        }

        private static void ReloadStatus_BeginAll(int total)
        {
            lock (_statusLock)
            {
                _isReloading = true;
                _reloadStartedAt = DateTime.UtcNow;
                _reloadFinishedAt = null;
                _reloadTotal = total;
                _reloadCurrentKey = null;
                _reloadCompleted.Clear();
            }
        }
        private static void ReloadStatus_BeginKey(string key)
        {
            lock (_statusLock) { _reloadCurrentKey = key; }
        }
        private static void ReloadStatus_EndKey(string key, long ms, bool ok)
        {
            lock (_statusLock)
            {
                _reloadCompleted.Add(new KeyTiming { Key = key, Ms = ms, Ok = ok });
                _reloadCurrentKey = null;
            }
        }
        private static void ReloadStatus_EndAll()
        {
            lock (_statusLock)
            {
                _isReloading = false;
                _reloadFinishedAt = DateTime.UtcNow;
                _reloadCurrentKey = null;
            }
        }

        /// <summary>
        /// 快取重載進度快照(供 TransloadController.CacheStatus)。
        /// 在「重整 370k 大快取」時輪詢此端點，可看到：正在載哪一類、已完成幾類、各類耗時、總耗時、是否就緒。
        /// </summary>
        public static Dictionary<string, object> GetReloadStatus()
        {
            lock (_statusLock)
            {
                var start = _reloadStartedAt;
                var end = _reloadFinishedAt;
                int elapsedSec = start.HasValue ? (int)(((end ?? DateTime.UtcNow) - start.Value).TotalSeconds) : 0;
                return new Dictionary<string, object>
                {
                    ["IsInitialized"] = IsInitialized,
                    ["IsReloading"] = _isReloading,
                    ["StartedAt"] = start.HasValue ? start.Value.ToString("yyyy-MM-dd HH:mm:ss") + "Z" : null,
                    ["FinishedAt"] = end.HasValue ? end.Value.ToString("yyyy-MM-dd HH:mm:ss") + "Z" : null,
                    ["ElapsedSec"] = elapsedSec,
                    ["TotalSteps"] = _reloadTotal,
                    ["CompletedSteps"] = _reloadCompleted.Count,
                    ["CurrentKey"] = _reloadCurrentKey,
                    ["Completed"] = _reloadCompleted.Select(c => new Dictionary<string, object>
                    {
                        ["Key"] = c.Key,
                        ["Ms"] = c.Ms,
                        ["Ok"] = c.Ok,
                    }).ToList(),
                };
            }
        }
    }
}
