using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.BusinessModels
{
    public class SettlementCompanyReqModel
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }
    }
    public class SattlementCompanyModel
    {
        public string USER_ID { get; set; }
        public string COMPANY_CODE { get; set; }
        public string CALENDAR_NAME { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string ORDER_NO { get; set; }
        public string COMPANY_NAME_ENGLISH { get; set; }
        public string COMPANY_NAME_CHINESE { get; set; }
        public decimal? TOTAL_PAYMENT { get; set; }
        public decimal? TOTAL_COMPANY_PAYMENT { get; set; }
        public decimal? TOTAL_BARRWAY_PAYMENT { get; set; }
    }
    public class CompanyGroupSattlementModel
    {
        public string USER_ID { get; set; }
        public string COMPANY_CODE { get; set; }
        public string CALENDAR_NAME { get; set; }
        public List<SattlementCompanyModel> sattlementCompanyModels { get; set; }
    }
    public class CalendarGroupSattlementModel
    {
        public string CALENDAR_NAME { get; set; }
        public string CALENDAR_CODE { get; set; }
        public List<SattlementCompanyModel> sattlementCompanyModels { get; set; }
    }
    public class UpdateInvoiceStatusRequestModel
    {
        public string INVOICE_ID { get; set; }
        public string INVOICE_STATUS { get; set; }
        public string INVOICE_REMARKS { get; set; }
    }
}
