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

        public async Task<ActionResult> GetSessionList()
        {
            try
            {
                var SessionList = await NotificationService.GetSessionList(User.Identity.Name,"","","");

                return Json(new { data = SessionList }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }


        public async Task<ActionResult> GetClientList()
        {
            try
            {
                var ClientList = await NotificationService.GetClientList(User.Identity.Name);

                return Json(new { data = ClientList }, JsonRequestBehavior.AllowGet);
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



                var UserListPerCalander = await NotificationService.ParticiepentPerService(serviceId);

                if (UserListPerCalander.Count() > 0)
                {


                    for (int i = 0; i < UserListPerCalander.Count(); i++)
                    {
                        string Title = "Barrway";
                        //string token = "eE1iBLdlRMK4HeFMAq7zwu:APA91bHQ3HXyl-tHYjhfbMWbDeC5TTVMASvEY6Vq5mflBXeQTfou-9PHzrAQo4v3RgmaIZIyu_bpMU37wjcqiDA1fPkwKFHh4y7BiyOEEeovu7Q-11QLlvPT9YyLUY-EDE3miFLc3x3D";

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