using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.DTO.UserAdminModels;
using Barrway.Models;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Service.Repository;
using Barrway.Utility.Common;
using ClosedXML.Excel;
using FormGeneratorDTOs.DTOs;
using Newtonsoft.Json;

namespace Barrway.Controllers
{
    public class NotificationController : Controller
    {

        private readonly INotificationService NotificationService;

        public NotificationController(INotificationService NotificationService)
        {

            this.NotificationService = NotificationService;
        }

        // GET: Notification
        public ActionResult Index()
        {
            return View();
        }

        public ActionResult GetNotifications()
        {
            return View();
        }


        [HttpPost]
        public async Task<ActionResult> GetFbTocken()
        {

            return Json(new { });
        }



        [HttpPost]
        public async Task<ActionResult> sendNotificationPerCalendar()
        {

            return Json(new { });
        }


        [HttpPost]
        public async Task<ActionResult> sendNotificationPerservice()
        {

            return Json(new { });
        }

        [HttpPost]
        public async Task<ActionResult> sendNotificationPerCourse_Class()
        {

            return Json(new { });
        }


        [HttpPost]
        public async Task<ActionResult> sendNotificationPerCourseSession()
        {

            return Json(new { });
        }

        [HttpPost]
        public async Task<ActionResult> sendNotificationPerPersion()
        {

            return Json(new { });
        }

    }
}