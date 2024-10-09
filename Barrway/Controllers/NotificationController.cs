using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Barrway.DTO.Common;
using Barrway.DTO.Notification;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Service.Repository;
using FormGeneratorDTOs.DTOs;
using NLog;

namespace Barrway.Controllers
{
    public class NotificationController : Controller
    {

        private readonly INotificationService NotificationService;
        private readonly IBusinessUserService businessUserService;
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        public NotificationController(INotificationService NotificationService, IBusinessUserService businessUserService)
        {

            this.NotificationService = NotificationService;
            this.businessUserService = businessUserService;
        }

        // GET: Notification
        public ActionResult Index()
        {
            return View();
        }

        public async Task<ActionResult> createNotification()
        {
            var companyListResult = (await businessUserService.GetAllCompaniesByUserId(UserIdentity.UserID)).Data;
            var companyList = companyListResult as List<IDictionary<string, object>>;
            if (companyList != null)
            {
                var _companyList = new List<System.Web.Mvc.SelectListItem>() { new System.Web.Mvc.SelectListItem() { Text = "All company", Value = "-1" } };
                _companyList.AddRange(companyList.Select(x => new System.Web.Mvc.SelectListItem { Text = x["COMPANY_NAME_ENGLISH"]?.ToString(), Value = x["Id"].ToString()+"-"+ x["COMPANY_CODE"].ToString() }).ToList());
                ViewBag.companyList = _companyList;
            }
            else
            {
                ViewBag.companyList = new List<System.Web.Mvc.SelectListItem>();
            }
            return View();
        }

        public async Task<ActionResult> GeNotificationList(GenerateDynamicFormData data)
        {
            try
            {

                var transactionData = await NotificationService.GetNotificationList(data, User.Identity.Name);
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetServiceList(string calendarCode)
        {
            try
            {
                var ServiceList = await NotificationService.GetServiceList(User.Identity.Name, calendarCode);

                return Json(new { data = ServiceList }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetClientList(string companyCode)
        {
            try
            {
                var ClientList = await NotificationService.GetClientList(User.Identity.Name, companyCode);

                return Json(new { data = ClientList }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> SeaveAsDraft(SaveDraftCreateNotificationService model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.InvaidRequest });
                }
                CreateNotification data = new CreateNotification();
                data.SendTo = model.NOTIFICATION_TYPE;
                data.CalendarCode = model.CALENDAR_CODE;
                data.CompanyCode = model.COMPANY_CODE;
                data.Status = "DRAFT";
                data.CreateUser = User.Identity.Name;
                data.NotificationEnglish = model.MESSAGE_ENGLISH;
                data.NotificationChinese = model.MESSAGE_CHINESE;
                data.ServiceId = model.SERVICE_IDS;
                data.ClientUserId = model.CLIENT_IDS;
                data.SessionId = model.SESSION_IDS;

                var result = await NotificationService.SeveNotificationDetails(data);

                if (result.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Message = "Notification saved successfully as draft !" }, JsonRequestBehavior.AllowGet);
                }

                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "not found !" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> SendPushNotificationAllUsers(PushCreateNotification model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.InvaidRequest });
                }
                string levelType = string.IsNullOrEmpty(model.CALENDAR_CODE) ? "company" : "calendar";
                var UserListPerCalander = await NotificationService.ParticiepentPerCalendar(model.CALENDAR_CODE, model.COMPANY_CODE, levelType);

                if (UserListPerCalander.Count() > 0)
                {
                    for (int i = 0; i < UserListPerCalander.Count(); i++)
                    {
                        string Title = "Barrway";
                        if (UserListPerCalander[i].FB_MESSAGE_TOKEN != null)
                        {
                            string Message = "";
                            if (UserListPerCalander[i].Preferred_language != null && UserListPerCalander[i].Preferred_language == "Traditional Chinese")
                            {
                                Message = model.MESSAGE_CHINESE;
                            }
                            if (UserListPerCalander[i].Preferred_language != null && UserListPerCalander[i].Preferred_language == "Englsih")
                            {
                                Message = model.MESSAGE_ENGLISH;
                            }
                            else
                            {
                                Message = model.MESSAGE_ENGLISH;
                            }
                            IPushNotificationFCMService PushmobileMessagingClient = DependencyResolver.Current.GetService<PushNotificationFCMService>();
                            var Notification_Result = PushmobileMessagingClient.SendToUser(UserListPerCalander[i].FB_MESSAGE_TOKEN, Title, Message);
                        }
                    }
                    CreateNotification data = new CreateNotification();
                    data.SendTo = model.NOTIFICATION_TYPE;
                    data.CalendarCode = model.CALENDAR_CODE;
                    data.Status = "SENT";
                    data.CreateUser = User.Identity.Name;
                    data.NotificationEnglish = model.MESSAGE_ENGLISH;
                    data.NotificationChinese = model.MESSAGE_CHINESE;
                    var result = await NotificationService.SeveNotificationDetails(data);
                    return Json(new AddUpdateDelete() { Status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> SendPushNotificationPerService(PushCreateNotificationService model)
        {
            try
            {

                if (!ModelState.IsValid)
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.InvaidRequest });
                }

                var UserListPerCalander = await NotificationService.ParticiepentPerService(model.SERVICE_IDS);

                if (UserListPerCalander.Count() > 0)
                {


                    for (int i = 0; i < UserListPerCalander.Count(); i++)
                    {
                        string Title = "Barrway";

                        if (UserListPerCalander[i].FB_MESSAGE_TOKEN != null)
                        {
                            string Message = "";
                            if (UserListPerCalander[i].Preferred_language != null && UserListPerCalander[i].Preferred_language == "Traditional Chinese")
                            {
                                Message = model.MESSAGE_CHINESE;
                            }
                            if (UserListPerCalander[i].Preferred_language != null && UserListPerCalander[i].Preferred_language == "Englsih")
                            {
                                Message = model.MESSAGE_ENGLISH;
                            }
                            else
                            {
                                Message = model.MESSAGE_ENGLISH;
                            }

                            IPushNotificationFCMService PushmobileMessagingClient = DependencyResolver.Current.GetService<PushNotificationFCMService>();
                            var Notification_Result = PushmobileMessagingClient.SendToUser(UserListPerCalander[i].FB_MESSAGE_TOKEN, Title, Message);
                        }
                    }
                }
                CreateNotification data = new CreateNotification();
                data.SendTo = model.NOTIFICATION_TYPE;
                data.CalendarCode = model.CALENDAR_CODE;
                data.Status = "SENT";
                data.CreateUser = User.Identity.Name;
                data.NotificationEnglish = model.MESSAGE_ENGLISH;
                data.NotificationChinese = model.MESSAGE_CHINESE;
                var result = await NotificationService.SeveNotificationDetails(data);
                return Json(new AddUpdateDelete() { Status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetSessionList(RequestSessionNotification data)
        {
            try
            {
                var result = await NotificationService.GetSessionList(data);
                return Json(new { data = result, Status = true, Message = AppMessage.Success });
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return Json(new AddUpdateDelete { Status = false, Message = AppMessage.SomeInternalError });
            }
        }
    }
}