using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.APIModels.Calendar
{
    public class CalendarFilterMasterModel
    {
        public string MinorGroup { get; set; }
        public string Title { get; set; }
        public string FormId { get; set; }
        public string FormTableName { get; set; }
        public List<CalendarFilterModel> DataList { get; set; }
    }
    public class CalendarFilterModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
    }

    public class CalendarDetailsModel
    {
        public int Id { get; set; }
        public DateTime created_at { get; set; }
        public string CALENDAR_NAME { get; set; }
        public string CALENDAR_PHOTO_NAME { get; set; }
        public string CALENDAR_PHOTO_PATH { get; set; }
        public int CALENDAR_CATEGORY_ID { get; set; }
        public string CALENDAR_SUB_CATEGORY_ID { get; set; }
        public string COMPANY_CODE { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string CALENDAR_SUB_CATEGORY_NAME { get; set; }
        public string CATEGORY_NAME { get; set; }
        public string DISTRICT_NAME { get; set; }
        public string TAGS { get; set; }
        public string IS_FEATURED { get; set; }
    }
}
