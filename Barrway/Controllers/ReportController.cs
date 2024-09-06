using Barrway.DTO.Common;
using Barrway.Security;
using Barrway.Service.IRepository;
using FormGeneratorDTOs.DTOs;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http.Results;
using System.Web.Mvc;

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
                var result=await reportService.GetClientBookingActivity(data);
                double last_page = 0;
                if (result != null && result.Count() > 0)
                {
                    var singData = result.FirstOrDefault();
                    var total_records = Convert.ToInt32(singData.Where(x => x.Key == "total_records").FirstOrDefault().Value);
                    var size = Convert.ToInt32(singData.Where(x => x.Key == "size").FirstOrDefault().Value);
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }
                return Json(new { data = result, last_page,Status=true,Message=AppMessage.Success });
            }catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete{ Status = false, Message = AppMessage.SomeInternalError });
            }
        }
    }
}