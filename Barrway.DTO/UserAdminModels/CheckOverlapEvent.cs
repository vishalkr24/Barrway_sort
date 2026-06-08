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
        public int ID { get; set; }
        public string FORM_ID { get; set; }
    }
}
