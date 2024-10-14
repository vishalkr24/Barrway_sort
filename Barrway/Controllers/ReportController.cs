using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Utility.Common;
using FormGeneratorDTOs.DTOs;
using Google.Apis.Services;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http.Results;
using System.Web.Mvc;
using System.Windows.Controls;
using Rotativa;
using Barrway.DTO.SuperAdminModels;

namespace Barrway.Controllers
{
    [BusinessAuthorize(Roles = "BUSINESS_USER,SUPERADMIN_USER,GENERAL_USER")]
    public class ReportController : Controller
    {
        private readonly IReportService reportService;
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        public ReportController(IReportService reportService)
        {
            this.reportService = reportService;
        }

        // GET: Report
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<ActionResult> GetClientBookingActivity(GenerateDynamicFormData data)
        {
            try
            {
                var result = await reportService.GetClientBookingActivity(data);
                double last_page = 0;
                if (result != null && result.Count() > 0)
                {
                    var singData = result.FirstOrDefault();
                    var total_records = Convert.ToInt32(singData.Where(x => x.Key == "total_records").FirstOrDefault().Value);
                    var size = Convert.ToInt32(singData.Where(x => x.Key == "size").FirstOrDefault().Value);
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }
                return Json(new { data = result, last_page, Status = true, Message = AppMessage.Success });
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetSettlementInvoiceReport(GenerateDynamicFormData data)
        {
            try
            {
                var result = await reportService.GetSettlementInvoiceReport(data);
                double last_page = 0;
                if (result != null && result.Count() > 0)
                {
                    var singData = result.FirstOrDefault();
                    var total_records = Convert.ToInt32(singData.Where(x => x.Key == "total_records").FirstOrDefault().Value);
                    var size = Convert.ToInt32(singData.Where(x => x.Key == "size").FirstOrDefault().Value);
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }
                return Json(new { data = result, last_page, Status = true, Message = AppMessage.Success });
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }
        [HttpPost]
        public async Task<ActionResult> GetCompanySettlementInvoiceReport(GenerateDynamicFormData data)
        {
            try
            {
                var result = await reportService.GetCompanySettlementInvoiceReport(data);
                double last_page = 0;
                if (result != null && result.Count() > 0)
                {
                    var singData = result.FirstOrDefault();
                    var total_records = Convert.ToInt32(singData.Where(x => x.Key == "total_records").FirstOrDefault().Value);
                    var size = Convert.ToInt32(singData.Where(x => x.Key == "size").FirstOrDefault().Value);
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }
                return Json(new { data = result, last_page, Status = true, Message = AppMessage.Success });
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetServiceProviderPaymentReport(GenerateDynamicFormData data)
        {
            try
            {
                var result = await reportService.GetServiceProviderPaymentReport(data);
                double last_page = 0;
                if (result != null && result.Count() > 0)
                {
                    var singData = result.FirstOrDefault();
                    var total_records = Convert.ToInt32(singData.Where(x => x.Key == "total_records").FirstOrDefault().Value);
                    var size = Convert.ToInt32(singData.Where(x => x.Key == "size").FirstOrDefault().Value);
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }
                return Json(new { data = result, last_page, Status = true, Message = AppMessage.Success });
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }
        [HttpPost]
        public async Task<ActionResult> GetClientPaymentHistory(GenerateDynamicFormData data)
        {
            try
            {
                var result = await reportService.GetClientPaymentHistory(data);
                double last_page = 0;
                if (result != null && result.Count() > 0)
                {
                    var singData = result.FirstOrDefault();
                    var total_records = Convert.ToInt32(singData.Where(x => x.Key == "total_records").FirstOrDefault().Value);
                    var size = Convert.ToInt32(singData.Where(x => x.Key == "size").FirstOrDefault().Value);
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }
                return Json(new { data = result, last_page, Status = true, Message = AppMessage.Success });
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }

        [HttpPost]
        public async Task<ActionResult> RunSettlementfromCompany(SettlementCompanyReqModel data)
        {
            try
            {
                var result = await reportService.RunSettlementfromCompany(data);
                return Json(result);
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }

        [HttpPost]
        public async Task<ActionResult> UpdateInvoiceStatus(UpdateInvoiceStatusRequestModel data)
        {
            try
            {
                var result = await reportService.UpdateInvoiceStatus(data);
                return Json(result);
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }



        #region Generate Slip
        [HttpGet]
        public async Task<ActionResult> GeneratePaySlip(string startdate, string enddate, string companycode)
        {
            GenerateDynamicFormData request = new GenerateDynamicFormData() { start = startdate, end = enddate, COMPANY_CODE = companycode, page = -1, size = -1 };
            var result = await reportService.GetServiceProviderPaymentReport(request);
            List<Dictionary<string, object>> data = new List<Dictionary<string, object>>();

            if (result.Count() > 0)
            {
                data = result.GroupBy(x => new { SERVICE_PROVIDER_ID = x["SERVICE_PROVIDER_ID"]?.ToString() }).Where(x => x.Key.SERVICE_PROVIDER_ID != null).Select(x =>
                  new
                  {
                      SERVICE_PROVIDER_ID = x.Key.SERVICE_PROVIDER_ID,
                      SERVICE_PROVIDER_NAME = x.FirstOrDefault()["SERVICE_PROVIDER_NAME"]?.ToString(),
                      TRANSACTION_LIST = x.ToList(),
                      TOTAL_AMOUNT = x.Select(y => Convert.ToDecimal(y["TOTAL_PAYMENT"])).Sum(y => y)
                  }.AsDictionary()).ToList();
            }
            ViewBag.startDate = startdate;
            ViewBag.endDate = enddate;
            return View(data);
        }
        #endregion
        #region Print Invoice
        [HttpGet]
        public async Task<ActionResult> PrintInvoice(string orderno)
        {
            var result = await reportService.GetPrintInvoiceDetail(orderno);
            return View(result);
        }

        //[HttpPost]
        public async Task<ActionResult> PrintSettlementInvoice(string Id)
        {
            var result = (await reportService.GetSettlementInvoicePrintDetails(Id)).Data as SettlementInvoicePrintModel;
            
            if (result != null)
            {
                return View(result);
            }
            else
            {
                return View(result);
            }

            
        }

        #endregion
    }
}