using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.APIModels.Booking
{
    public class CalendarPackageCheckRequestModel
    {
        public string CompanyCode { get; set; }
        public string CalendarCode { get; set; }
        public string ServiceId { get; set; }
        public string start { get; set; }
        public string end { get; set; }
    }

    public class CommonTimeObject
    {
        public string Id { get; set; }
        public string start { get; set; }
        public string end { get; set; }
        public string IsOverlapped { get; set; } = "false";
    }
}
