using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.FormAPI
{
    public class ReferalFormDataResponseModel
    {
        public List<IDictionary<string,object>> events { get; set; }
        public List<IDictionary<string,object>> activityEvents { get; set; }
        public List<DynamicDropdownNew> resourceDetails { get; set; }
        public List<DynamicDropdownNew> activityDetails { get; set; }

    }

    public class EventList
    {
        public string Date { get; set; }
        public List<EventTiming> EventTimes { get; set; }

    }

    public class EventTiming
    {
        public string Timeing { get; set; }
        public List<Event> eventData { get; set; }
        
    }

    public class Event
    {
        public int ROWNUMBER { get; set; }
        public int Id { get; set; }
        public string FormGroupKey { get; set; }
        public int FormID { get; set; }
        public int UserID { get; set; }
        public string Current_Status { get; set; }
        public int Cycle { get; set; }
        public int MasterFormID { get; set; }
        public string MasterFormRow { get; set; }
        public int FormRecordOrder { get; set; }
        public int FormRecordStatus { get; set; }
        public string ApprovalStatus { get; set; }
        public string COMPANY_CODE { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string Hidden_Fullcalendar { get; set; }
        public string SchedulerFormGroupKey { get; set; }
        public string Title { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string AllDay { get; set; }
        public string Resources { get; set; }
        public string Activities { get; set; }
        public string Description { get; set; }
        public string Color { get; set; }
        public DateTime Created_At { get; set; }
        public DateTime Updated_At { get; set; }
        public string Created_By { get; set; }
        public string Updated_By { get; set; }
        public string ResForm_2304 { get; set; }
        public string ActFormID { get; set; }
        public string ParentID { get; set; }
        public string SeperatedFormIDs { get; set; }
        public string SeperatedTitles { get; set; }
        public string SeperatedIds { get; set; }
        public string SeperatedResFormIDs { get; set; }
        public string SeperatedResEntryIDs { get; set; }
        public string SeperatedResColValues { get; set; }
        public string SeperatedColorValues { get; set; }
        public string Tabulator_1683726769059 { get; set; }
        public string Tabulator_1683785383381 { get; set; }
        public string SCHEDULAR_FORM_ID { get; set; }
        public string CREATION_TYPE { get; set; }
        public string SLOT_DURATION_IN_MINS { get; set; }
        public string EVENT_TYPE { get; set; }
        public string COMPANY_SUBSCRIPTION_ID { get; set; }
        public string IS_UPLOAD_REQUIRED { get; set; }
        public string UPLOAD_TIME { get; set; }
        public string DOWNLOADABLE_ATTACHMENT { get; set; }
        public string DOWNLOAD_FILE_LIST { get; set; }
        public string IS_COURSE_EVENT { get; set; }
        public string ResourceId { get; set; }
        public string CustomFourthTitle { get; set; }
        public string CustomTitle { get; set; }
        public string CustomForms { get; set; }
        public string CustomFormIds { get; set; }
        public string Referrences_1 { get; set; }
        public string Referrences_2 { get; set; }
        public string Referrences_3 { get; set; }
    }

}
