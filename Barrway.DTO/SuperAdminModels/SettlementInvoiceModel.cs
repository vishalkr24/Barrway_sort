using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.SuperAdminModels
{
    public class SettlementInvoicePrintModel
    {
        public string Id { get; set; }
        public string CompanyName { get; set; }
        public string InvoiceNo { get; set; }
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public string ClientTotalPayment { get; set; }
        public string TotalCompanyPayment { get; set; }
        public string TotalBarrwayPayment { get; set; }
        public string SettlementStatus { get; set; }
        public string SettlementAmount { get; set; }
        public string Remarks { get; set; }
        public List<SettlementDetailsModel> SettlementDetails { get; set; }
    }

    public class SettlementDetailsModel
    {
        public string CalendarName { get; set; }
        public string CalendarCode { get; set; }
        public string ClientTotalPayment { get; set; }
        public string TotalCompanyPayment { get; set; }
        public string TotalBarrwayPayment { get; set; }
    }
}
