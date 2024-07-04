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
}
