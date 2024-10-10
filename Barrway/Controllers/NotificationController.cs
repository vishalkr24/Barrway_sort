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
                var _companyList = new List<System.Web.Mvc.SelectListItem>() { new System.Web.Mvc.SelectListItem() { Text = "All company", Value = "All" } };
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

        [HttpPost]
        public async Task<ActionResult> GetClientList(GenerateDynamicFormData data)
        {
            try
            {
                var clientList = await NotificationService.GetClientList(User.Identity.Name, data.COMPANY_CODE, data.CALENDAR_CODE);

                return Json(new { data = clientList.Data,Message=clientList.Message,Satus=clientList.Status });
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() });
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
        public async Task<ActionResult> SendPushNotification(PushSendNotificationClient model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.InvaidRequest });
                }
                await SendNotification(model);
                return Json(new AddUpdateDelete() { Status = true, Message = "Success !" });
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() });
            }
        }

        private async Task SendNotification(PushSendNotificationClient model)
        {
            List<NotificationPerson> userList = new List<NotificationPerson>();
            if (model.NOTIFICATION_TYPE == "person")
            {
                userList = await NotificationService.ParticiepenPerClient(model.CLIENT_IDS);
            } else if (model.NOTIFICATION_TYPE == "session" || model.NOTIFICATION_TYPE == "upcoming_session")
            {
                userList = await NotificationService.ParticiepenPerSession(model.SESSION_IDS, model.CALENDAR_CODE);
            } else if (model.NOTIFICATION_TYPE == "all_user")
            {
                string levelType = string.IsNullOrEmpty(model.CALENDAR_CODE) ? "company" : "calendar";
                userList = await NotificationService.ParticiepentForAllUsers(User.Identity.Name,model.CALENDAR_CODE, model.COMPANY_CODE, levelType);
            }
            else if (model.NOTIFICATION_TYPE == "service")
            {
                userList= await NotificationService.ParticiepentPerService(model.SERVICE_IDS);
            }

            
            if (userList.Count() > 0)
            {


                for (int i = 0; i < userList.Count(); i++)
                {
                    string Title = "Barrway";

                    if (userList[i].FB_MESSAGE_TOKEN != null)
                    {
                        string Message = "";
                        if (userList[i].Preferred_language != null && userList[i].Preferred_language == "Traditional Chinese")
                        {
                            Message = model.MESSAGE_CHINESE;
                        }
                        if (userList[i].Preferred_language != null && userList[i].Preferred_language == "Englsih")
                        {
                            Message = model.MESSAGE_ENGLISH;
                        }
                        else
                        {
                            Message = model.MESSAGE_ENGLISH;
                        }

                        IPushNotificationFCMService PushmobileMessagingClient = DependencyResolver.Current.GetService<PushNotificationFCMService>();
                        var Notification_Result = PushmobileMessagingClient.SendToUser(userList[i].FB_MESSAGE_TOKEN, Title, Message);
                    }
                }
            }
            CreateNotification data = new CreateNotification();
            data.SendTo = model.NOTIFICATION_TYPE;
            data.CalendarCode = model.CALENDAR_CODE;
            data.CompanyCode = model.COMPANY_CODE;
            data.Status = "SENT";
            data.CreateUser = User.Identity.Name;
            data.NotificationEnglish = model.MESSAGE_ENGLISH;
            data.NotificationChinese = model.MESSAGE_CHINESE;
            data.ClientUserId = model.CLIENT_IDS;
            data.ServiceId = model.SERVICE_IDS;
            data.SessionId = model.SESSION_IDS;
            var result = await NotificationService.SeveNotificationDetails(data);
        }

        [HttpPost]
        public async Task<ActionResult> DeletePushNotification(int id) {
            return Json(await NotificationService.DeletePushNotification(id));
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