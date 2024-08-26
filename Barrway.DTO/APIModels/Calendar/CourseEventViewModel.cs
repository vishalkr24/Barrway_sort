using Barrway.DTO.APIModels.SearchAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.APIModels.Calendar
{
    public class CourseEventViewModel
    {
        public string SERVICE_ID { get; set; }
        public string SERVICE_NAME { get; set; }
        public List<ResourceAndEventListModel> GROUPS { get; set; }
    }

    public class ResourceAndEventListModel
    {
        public string SERVICE_PROVIDER_ID { get; set; }
        public string SERVICE_PROVIDER_NAME { get; set; }
        public string LOCATION_ID { get; set; }
        public string LOCATION_NAME { get; set; }

        public List<EventDetails> EVENT_LIST { get; set; }

    }
}
