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
    public class BusinessCalendarModel
    {
        public string Id { get; set; }
        
        public string CALENDAR_PHOTO_NAME { get; set; }

        public string CALENDAR_PHOTO_PATH { get; set; }
        public string STATUS { get; set; }
        public string IS_VISIBLE { get; set; }
        public string IS_VISIBLE_ON_MARKETPLACE_HOME { get; set; } = "Y";
        public string DEFAULT_RESOURCE { get; set; }
        public string DEFAULT_DATE { get; set; }
        public string DISPLAY_MIN_TIME { get; set; }
        public string DISPLAY_MAX_TIME { get; set; }
        public string BOOKING_DEADLINE { get; set; } = "0";
        public string ALLOW_OVERLAP { get; set; }
        public string NEED_ADDITIONAL_FORM { get; set; }
        public string ADDITIONAL_FORM_ID { get; set; }
        public string DEFAULT_CALENDAR_VIEW { get; set; }
        public string REQUIRED_CALENDAR_VIEWS { get; set; }
        public string COMPANY_CODE { get; set; }

        public string CALENDAR_CODE { get; set; }

        public string SERVICE_CHARGE_BY { get; set; } = "CLASS";

        public string CALENDAR_NAME { get; set; }
        
        public string COUNTRY_ID { get; set; }

        public string CITY_ID { get; set;}

        public string DISTRICT_ID { get; set; }

        public string CALENDAR_CATEGORY_ID { get; set; }
        
        public string CALENDAR_COMMON_CATEGORY_ID { get; set; }

        public string CALENDAR_SUB_CATEGORY_ID { get; set; }
        
        public string TAGS { get; set; }

        public string COMPANY_NAME_ENGLISH { get; set; }

        public string CITY_NAME { get; set; }

        public string SLOT_DURATION_IN_MINS { get; set; }

        public string CALENDAR_TEMPLATE_ID { get; set; }

        public string CALENDAR_FUNCTION_TYPE { get; set; }
        public string CALENDAR_USE_TYPE { get; set; }

        public string SCHEDULAR_ID { get; set; }
        public string INTERVAL_TIME { get; set; }
    }

    public class ServicesList
    {
        public string COMPANY_CODE { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string ACTIVITY_CODE { get; set; }
        public string ACTIVITY_NAME { get; set; }
        public string PHOTO { get; set; }
        public string CATEGORY { get; set; }
        public string SUB_CATEGORY { get; set; }
        public decimal REVIEW_SCORE { get; set; }
        public string START_DATETIME { get; set; }
        public string END_DATETIME { get; set; }
    }
}
