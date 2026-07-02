using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YAEP.Interfaces;

namespace YAEP.WMS.Interfaces
{
    public interface ISequenceRepository
    {

        //IActionResult<ISequenceModel> Find(Guid belongtoUID, string belongtoTag);
        //IActionResult<bool> UpdateSeqeuce(Guid belongtoUID, string belongtoTag);
        IActionResult<ISequenceModel> GetSeqeuce(string belongtoUID, string belongtoTag);
        IActionResult<List<ISequenceModel>> GetSeqeuceByBatch(string belongtoUID, string belongtoTag, int BatchCount);
        /// <summary>原子取號(走 SP_GetSequenceAtomic，UPDLOCK/SERIALIZABLE 防併發取到同號)。Transload 取號用。</summary>
        IActionResult<ISequenceModel> GetSeqeuceAtomic(string belongtoUID, string belongtoTag);
    }
}
