using Barrway.DTO.CustomValidations;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace Barrway.DTO.BusinessModels
{
    public class BusinessCalendarViewModel
    {
        public string Id { get; set; }
        public string CALENDAR_PHOTO_NAME { get; set; }
        public HttpPostedFileBase CALENDAR_PHOTO_PATH { get; set; }
        public string IS_VISIBLE { get; set; }
        public string STATUS { get; set; }
        public string COMPANY_CODE { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string UNIVERSAL_ERROR { get; set; }
        public string DISPLAY_MAX_TIME { get; set; }
        public string DISPLAY_MIN_TIME { get; set; }
        public string DEFAULT_RESOURCE { get; set; }
        public string DEFAULT_DATE { get; set; }
        public string BOOKING_DEADLINE { get; set; }
        public string ALLOW_OVERLAP { get; set; }
        public string NEED_ADDITIONAL_FORM { get; set; }
        public string ADDITIONAL_FORM_ID { get; set; }
        public string DEFAULT_CALENDAR_VIEW { get; set; }
        public List<string> REQUIRED_CALENDAR_VIEWS { get; set; }
        public string CALENDAR_TEMPLATE_ID { get; set; }
        public string SCHEDULAR_ID { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Calendar_name_is_required", ErrorMessage = null)]
        public string CALENDAR_NAME { get; set; }
        
        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_country", ErrorMessage = null)]
        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_country", ErrorMessage = null)]
        public string COUNTRY_ID { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_city", ErrorMessage = null)]
        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_city", ErrorMessage = null)]
        public string CITY_ID { get; set;}

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_district", ErrorMessage = null)]
        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_district", ErrorMessage = null)]
        public string DISTRICT_ID { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_a_calendar_category", ErrorMessage = null)] 
        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_a_calendar_category", ErrorMessage = null)]
        public string CALENDAR_CATEGORY_ID { get; set; }
       
        public string CALENDAR_COMMON_CATEGORY_ID { get; set; }

        public string SERVICE_CHARGE_BY { get; set; } = "CLASS";

        //[Required(ErrorMessage = "Please select a sub category")]
        //[ValidDropdownValue(ErrorMessage = "Please select a sub category")]
        public string CALENDAR_SUB_CATEGORY_ID { get; set; }
        //[Required(ErrorMessage = "Please select a sub category")]
        //[ValidDropdownValue(ErrorMessage = "Please select a sub category")]
        public List<string> CALENDAR_SUB_CATEGORY { get; set; }
         
        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_interval_time", ErrorMessage = null)]
        public string INTERVAL_TIME { get; set; }
        public List<string> TAGS { get; set; }
        
        public string SLOT_DURATION_IN_MINS { get; set; }
        public string CALENDAR_USE_TYPE { get; set; }
        public string CALENDAR_Image { get; set; }

    }

    public enum CalendarCategory
    {
        Category1 = 1,
        Category2 = 2
    }

    public enum PublicPrivateOptions
    {
        PUBLIC,
        PRIVATE
    }

    public enum DropdownDefault
    {
        Select = -1
    }

    public enum UserAdminGroupNameOptions
    {

    }

    public enum CalendarFormatOptions
    {
        Simple, Advanced
    }
}
