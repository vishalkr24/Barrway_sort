using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.DTO.Notification;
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

        public ActionResult createNotification()
        {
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




        public async Task<ActionResult> GetCalanderList()
        {
            try
            {
                var CalanderList = await NotificationService.GetCalendarList(User.Identity.Name);  

                return Json(new { data = CalanderList }, JsonRequestBehavior.AllowGet);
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

        public async Task<ActionResult> GetSessionList(string CalendarCode,string start,string End)
        {
            try
            {
                var SessionList = await NotificationService.GetSessionList(User.Identity.Name, CalendarCode, start, End);

                return Json(new { data = SessionList }, JsonRequestBehavior.AllowGet);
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
        public async Task<ActionResult> SeaveasDraft(string MessageEnglish, string MessageChinese,string NotificationType, string NotificationTypePerm)
        {
            try
            {
                CreateNotification data = new CreateNotification();
                if (MessageEnglish == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Please enter Message in English" }, JsonRequestBehavior.AllowGet);
                }
                if (MessageChinese == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Please enter Message in Chinese" }, JsonRequestBehavior.AllowGet);
                }


                if (NotificationType == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Notification type required !" }, JsonRequestBehavior.AllowGet);
                }

                if (NotificationTypePerm == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Invalid request!" }, JsonRequestBehavior.AllowGet);
                }

                if(NotificationType == "Calendar")
                {
                    data.SendTo = "Calendar all users";
                    data.CalendarCode = NotificationTypePerm;
                    data.Status = "DRAFT";
                    data.CreateUser = User.Identity.Name;
                    data.NotificationEnglish = MessageEnglish;
                    data.NotificationChinese = MessageChinese;

                }

                if (NotificationType == "Service")
                {
                    data.SendTo = "Calendar service users";
                    data.ServiceId = NotificationTypePerm;
                    data.Status = "DRAFT";
                    data.CreateUser = User.Identity.Name;
                    data.NotificationEnglish = MessageEnglish;
                    data.NotificationChinese = MessageChinese;

                }







                var result = await NotificationService.SeveNotificationDetails(data);

                if (result.Status)
                {
                    return Json(new { status = true, Message = "Notification saved successfully as draft !" }, JsonRequestBehavior.AllowGet);
                }
               
                else
                {
                    return Json(new { status = false, Message = "not found !" }, JsonRequestBehavior.AllowGet);
                }



            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }







        [HttpPost]
        public async Task<ActionResult> SendpushnotificationPerCalendar(string MessageEnglish,string MessageChinese,string CalanderCode)
        {
            try
            {

                if(MessageEnglish == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Please enter Message in English" }, JsonRequestBehavior.AllowGet);
                }
                if (MessageChinese == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Please enter Message in Chinese" }, JsonRequestBehavior.AllowGet);
                }
                if (CalanderCode == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Calender code is not available" }, JsonRequestBehavior.AllowGet);
                }


                var UserListPerCalander = await NotificationService.ParticiepentPerCalendar(CalanderCode);

                if(UserListPerCalander.Count() > 0)
                {


                    for (int i = 0; i < UserListPerCalander.Count(); i++)
                    {
                        string Title = "Barrway";
                        //string token = "eE1iBLdlRMK4HeFMAq7zwu:APA91bHQ3HXyl-tHYjhfbMWbDeC5TTVMASvEY6Vq5mflBXeQTfou-9PHzrAQo4v3RgmaIZIyu_bpMU37wjcqiDA1fPkwKFHh4y7BiyOEEeovu7Q-11QLlvPT9YyLUY-EDE3miFLc3x3D";
                        
                        if (UserListPerCalander[i].FB_MESSAGE_TOKEN !=null)
                        {
                            string Message = "";
                            if(UserListPerCalander[i].Preferred_language !=null && UserListPerCalander[i].Preferred_language== "Traditional Chinese")
                            {
                                Message = MessageChinese;
                            }
                            if (UserListPerCalander[i].Preferred_language != null && UserListPerCalander[i].Preferred_language == "Englsih")
                            {
                                Message = MessageEnglish;
                            }
                            else
                            {
                                 Message = MessageChinese;
                            }

                            IPushNotificationFCMService PushmobileMessagingClient = DependencyResolver.Current.GetService<PushNotificationFCMService>();
                            var Notification_Result = PushmobileMessagingClient.SendToUser(UserListPerCalander[i].FB_MESSAGE_TOKEN, Title, Message);

                           
                        }     
                    }


                    CreateNotification data = new CreateNotification();

                    data.SendTo = "Calendar all users";
                    data.CalendarCode = CalanderCode;
                    data.Status = "SENT";
                    data.CreateUser = User.Identity.Name;
                    data.NotificationEnglish = MessageEnglish;
                    data.NotificationChinese = MessageChinese;




                    var result = await NotificationService.SeveNotificationDetails(data);

                    return Json(new { status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new { status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);
                }


                
               
               
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }


        [HttpPost]
        public async Task<ActionResult> SendpushnotificationPerService(string MessageEnglish, string MessageChinese, string ServiceIds)
        {
            try
            {

                if (MessageEnglish == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Please enter Message in English" }, JsonRequestBehavior.AllowGet);
                }
                if (MessageChinese == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Please enter Message in Chinese" }, JsonRequestBehavior.AllowGet);
                }
                if (ServiceIds == "")
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Calender code is not available" }, JsonRequestBehavior.AllowGet);
                }

                string serviceId = ServiceIds.Split(',')[0];

                var serviceList = ServiceIds.Split(',');

               
                for (int k = 0; k < serviceList.Count(); k++)
                {

                    var UserListPerCalander = await NotificationService.ParticiepentPerService(serviceList[k]);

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
                                    Message = MessageChinese;
                                }
                                if (UserListPerCalander[i].Preferred_language != null && UserListPerCalander[i].Preferred_language == "Englsih")
                                {
                                    Message = MessageEnglish;
                                }
                                else
                                {
                                    Message = MessageChinese;
                                }

                                IPushNotificationFCMService PushmobileMessagingClient = DependencyResolver.Current.GetService<PushNotificationFCMService>();
                                var Notification_Result = PushmobileMessagingClient.SendToUser(UserListPerCalander[i].FB_MESSAGE_TOKEN, Title, Message);
                            }
                        }

                        
                    }
                    //else
                    //{
                    //    return Json(new { status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);
                    //}

                }

                return Json(new { status = true, Message = "Success !" }, JsonRequestBehavior.AllowGet);


            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }





        [HttpPost]
        public async Task<ActionResult> Sendpushnotification(string Message)
        {
            try
            {
                //IMobileMessagingClient mobileMessagingClient = DependencyResolver.Current.GetService<MobileMessagingClient>();
                IPushNotificationFCMService PushmobileMessagingClient = DependencyResolver.Current.GetService<PushNotificationFCMService>();
                IDictionary<string, string> payload = new Dictionary<string, string>();
                payload.Add("title", "Test Barrway");
                payload.Add("message", Message);                
                List<string> FB_TOKEN = new List<string>();
                string token = "eE1iBLdlRMK4HeFMAq7zwu:APA91bHQ3HXyl-tHYjhfbMWbDeC5TTVMASvEY6Vq5mflBXeQTfou-9PHzrAQo4v3RgmaIZIyu_bpMU37wjcqiDA1fPkwKFHh4y7BiyOEEeovu7Q-11QLlvPT9YyLUY-EDE3miFLc3x3D";
                FB_TOKEN.Add(token);
               // await mobileMessagingClient.SendNotificationAllWebReq(payload, FB_TOKEN);

                string Title = "Barrway notification testing";
               
                var i=PushmobileMessagingClient.SendToUsers(FB_TOKEN, Title, Message);


                return Json(new { status=true,Message="Success !" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }




        //private async Task Sendpushnotification(int id)
        //{
        //    var Result = await NotificationService.ParticiepenPerSession("EventID");
        //    var notification = Result.FirstOrDefault();
        //    if (notification != null)
        //    {
        //        int page = 1;
        //        int size = 500;
        //        string sendTo = notification["PNOTI_SENDTO"]?.ToString() ?? "";

        //        IMobileMessagingClient mobileMessagingClient = DependencyResolver.Current.GetService<MobileMessagingClient>();
        //        if (!string.IsNullOrEmpty(sendTo))
        //        {
        //            IDictionary<string, string> payload = new Dictionary<string, string>();
        //            string PNOTI_ENG = notification["PNOTI_ENG"]?.ToString() ?? "";
        //            string PNOTI_CHI = notification["PNOTI_CHI"]?.ToString() ?? "";
        //            string N_CODE = notification["PNOTI_PAGE_LINK"]?.ToString() ?? "";
        //            string IS_DETAIL = notification["PNOTI_IS_DETAIL"]?.ToString() ?? "";
        //            string PNOTI_DETAIL_ID = notification["PNOTI_DETAIL_ID"]?.ToString() ?? "";

        //            payload.Add("title", "Moodies Care");
        //            payload.Add("message", PNOTI_ENG);
        //            payload.Add("message_chi", PNOTI_CHI);
        //            payload.Add("N_CODE", N_CODE);
        //            payload.Add("DETAIL_ID", PNOTI_DETAIL_ID);
        //            payload.Add("IS_DETAIL", IS_DETAIL);

        //            if (sendTo.ToLower() == "counsellor")
        //            {
        //                while (true)
        //                {
        //                    var counsellorList = await NotificationService.ParticiepenPerSession("EventID");

        //                    if (counsellorList.Count() == 0)
        //                    {
        //                        break;
        //                    }
        //                    var counsellorNameList = counsellorList.Where(x => !string.IsNullOrEmpty(x["FIRBASE_REG_ID"]?.ToString())).Select(x => x["FIRBASE_REG_ID"].ToString().Trim()).ToList();
        //                    await mobileMessagingClient.SendNotificationAllWebReq(payload, counsellorNameList);
        //                    page++;
        //                }

        //            }
        //            if (sendTo.ToLower() == "general user")
        //            {
        //                while (true)
        //                {
        //                    var generalUserList = await NotificationService.ParticiepenPerSession("EventID");

        //                    if (generalUserList.Count() == 0)
        //                    {
        //                        break;
        //                    }
        //                    var generalUserNameList = generalUserList.Where(x => !string.IsNullOrEmpty(x["FIRBASE_REG_ID"]?.ToString())).Select(x => x["FIRBASE_REG_ID"].ToString().Trim()).ToList();
        //                    await mobileMessagingClient.SendNotificationAllWebReq(payload, generalUserNameList);

        //                    page++;
        //                }
        //            }
        //        }
        //    }

        //}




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