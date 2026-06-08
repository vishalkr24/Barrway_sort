using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.UserAdminModels
{
    public class CheckOverlapEvent
    {
        public string CALENDAR_CODE { get; set; }
        public string START_TIME { get; set; }
        public string TO_TIME { get; set; }
        public int RESOURCE_ID { get; set; }
        public string RESOURCE_FORMID { get; set; }
    }
}
