using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.IRepository
{
    public interface IReportService
    {
        Task<List<IDictionary<string, object>>> GetClientBookingActivity(GenerateDynamicFormData data);
        Task<AddUpdateDelete> RunSettlementfromCompany(SettlementCompanyReqModel data);
        Task<AddUpdateDelete> UpdateInvoiceStatus(UpdateInvoiceStatusRequestModel data);
        Task<List<IDictionary<string, object>>> GetSettlementInvoiceReport(GenerateDynamicFormData data);
        Task<List<IDictionary<string, object>>> GetCompanySettlementInvoiceReport(GenerateDynamicFormData data);
        Task<List<IDictionary<string, object>>> GetServiceProviderPaymentReport(GenerateDynamicFormData data);
        Task<List<IDictionary<string, object>>> GetClientPaymentHistory(GenerateDynamicFormData data);
        Task<AddUpdateDelete> GetPrintInvoiceDetail(string orderNo);
        Task<AddUpdateDelete> GetSettlementInvoicePrintDetails(string invoiceId);
    }
}
