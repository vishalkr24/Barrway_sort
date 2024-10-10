using Firebase.Database;
using Firebase.Database.Query;
using Barrway.Service.IRepository;
using Barrway.DTO.BusinessModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Threading.Tasks;
using Barrway.DTO.Common;
using System.IO;
using Barrway.Security;
using System.Security.Claims;
using System.Configuration;
using Firebase.Storage;
using Microsoft.AspNet.Http;
using Newtonsoft.Json;
using Barrway.Resources;

namespace Barrway.Controllers
{
    [BusinessAuthorize(Roles = "BUSINESS_USER,SUPERADMIN_USER,GENERAL_USER")]
    public class ChatController : BaseController
    {
        private readonly IBusinessUserService businessUserService;
        private readonly IGlobalMasterService globalMasterService;
        private readonly IPublicUserService publicUserService;
        private readonly IAuthService authService;
        private static string Bucket = ConfigurationManager.AppSettings["Bucket"];
        private readonly FirebaseClient firebaseClient;

        public ChatController(IBusinessUserService businessUserService, IGlobalMasterService globalMasterService, IAuthService authService, IPublicUserService publicUserService)
        {
            this.businessUserService = businessUserService;
            this.globalMasterService = globalMasterService;
            this.publicUserService = publicUserService;
            this.authService = authService;
            this.firebaseClient = new FirebaseClient(Bucket);
        }

        [HttpPost]
        public async Task<ActionResult> SaveNotificationTokenToFirebase()
        {
            try
            {
                //string message = Request.Form["message"];
                string cmtoken = Request.Form["cmtoken"];

                //added toen for mobile app
                var identity = (ClaimsIdentity)User.Identity;
                IEnumerable<Claim> claims = identity.Claims;

                var uid = APIUserIdentity.UserName;
                var currentUserDetails = new { message_token = cmtoken };
                await firebaseClient.Child("users/" + uid).PatchAsync(currentUserDetails);

                return Json(new AddUpdateDelete() { Status = true, Message = Resource.Success }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.Something_went_wrong }, JsonRequestBehavior.AllowGet); ;
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetInboxList(string UserId)
        {
            try
            {
                var companyResult = await businessUserService.GetSingleCompanyByCompanyCode(UserId);

                var dbSendertoRecieverChats = await firebaseClient
                      .Child("recent_chat")
                      .Child(UserId).OnceAsync<RecentChatFirebaseModel>();

                List<InboxViewModel> messages = new List<InboxViewModel>();

                foreach (var item in dbSendertoRecieverChats)
                {
                    messages.Add(new InboxViewModel()
                    {
                        CHAT_USER_ID = item.Object.user_id,
                        COMPANY_NAME = "",
                        FULL_NAME = item.Object.name,
                        LAST_MESSAGE = item.Object.message,
                        MESSAGE_TIME = UnixSecondsToDateTime(long.Parse(item.Object.time.ToString())).ToString("dd MMM - hh:mm tt"),
                        READ_STATUS = item.Object.seen ? "Y" : "N",
                        PROFILE_PHOTO = item.Object.image,
                        USER_ID = UserId,
                        Id = item.Object.user_id
                    });
                }

                return Json(new AddUpdateDelete() { Status = true, Message = Resource.Success, Data = messages }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete());
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetCompanyList()
        {
            try
            {
                var companyResult = await businessUserService.GetAllActiveCompanies();

                var companyListData = companyResult.Data as List<IDictionary<string, object>>;

                List<RecentChatFirebaseModel> messages = new List<RecentChatFirebaseModel>();

                foreach (var item in companyListData)
                {
                    messages.Add(new RecentChatFirebaseModel()
                    {
                        user_id = item["COMPANY_CODE"]?.ToString(),
                        name = item["COMPANY_NAME_ENGLISH"]?.ToString(),
                        message = "",
                        time = 0,
                        seen = false,
                        image = ConfigurationManager.AppSettings["baseurl"]  + item["COMPANY_LOGO_PATH"]?.ToString()?.Replace("~", "")
                    });
                }

                return Json(new AddUpdateDelete() { Status = true, Message = Resource.Success, Data = messages }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete());
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetEnrolledUsersList(string CalendarCode)
        {
            try
            {
                var companyResult = await businessUserService.GetEnrollUserListPerCalendar(CalendarCode);

                var companyListData = companyResult.Data as List<IDictionary<string, object>>;

                List<RecentChatFirebaseModel> messages = new List<RecentChatFirebaseModel>();

                if (companyListData != null)
                {
                    foreach (var item in companyListData)
                    {
                        messages.Add(new RecentChatFirebaseModel()
                        {
                            user_id = item["USER_MASTER_ID"]?.ToString(),
                            name = item["FIRST_NAME"]?.ToString() + " " + item["LAST_NAME"]?.ToString() + " (" + item["USER_ID"]?.ToString() + ")",
                            message = "",
                            time = 0,
                            seen = false,
                            image = ConfigurationManager.AppSettings["baseurl"] + item["PROFILE_PHOTO_PATH"]?.ToString()?.Replace("~", "")
                        });
                    }
                }
                
                return Json(new AddUpdateDelete() { Status = true, Message = "Success", Data = messages }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete());
            }
        }

        [HttpPost]
        public async Task<JsonResult> SendMessage(string Message, string Contact, string UserId, string CompanyName)
        {
            try
            {
                var identity = (ClaimsIdentity)User.Identity;
                IEnumerable<Claim> claims = identity.Claims;
                string myUID = APIUserIdentity.UserID;
                string userName = APIUserIdentity.UserName;

                DateTimeOffset dto = new DateTimeOffset(DateTime.UtcNow);
                string currentTime = dto.ToUnixTimeMilliseconds().ToString();

                var sendMessageData = new MessageDataModel()
                {
                    message = Message,
                    time = long.Parse(currentTime),
                    username = CompanyName,
                    user_id = UserId,
                    attachment_type = "",
                    attachment_name = "",
                    attachment_size = 0,
                    attachment_url = "",
                    message_type = "text",
                    seen = false
                };

                if (!string.IsNullOrEmpty(Message))
                {
                    
                    var checkResult = await firebaseClient.Child("recent_chat/" + UserId).OnceAsync<RecentChatFirebaseModel>();
                    bool checkStatus = false;

                    foreach (var item in checkResult)
                    {
                        if (item.Key == Contact)
                        {
                            checkStatus = true;
                            break;
                        }
                    }

                    if (checkStatus)
                    {
                        var recentChatFirebaseModel = new UpdateRecentChatFirebaseModel()
                        {
                            message = Message,
                            seen = true,
                            time = long.Parse(currentTime)
                        };

                        firebaseClient.Child("recent_chat/" + UserId + "/" + Contact).PatchAsync(recentChatFirebaseModel);

                        recentChatFirebaseModel.seen = false;

                        firebaseClient.Child("recent_chat/" + Contact + "/" + UserId).PatchAsync(recentChatFirebaseModel);
                    }
                    else
                    {
                        AddUpdateDelete MyUser, ContactUser;
                        string name = "", image = "", user_id = "";

                        if (UserId == UserIdentity.UserID)
                        {
                            // public user
                            MyUser = await publicUserService.GetSinglePublicUserAccountById(UserId);
                            ContactUser = await businessUserService.GetSingleCompanyByCompanyCode(Contact);

                            name = MyUser.Data["FIRST_NAME"]?.ToString() + " " + MyUser.Data["LAST_NAME"]?.ToString();
                            image = ConfigurationManager.AppSettings["baseurl"]?.ToString() + MyUser.Data["PROFILE_PHOTO_PATH"]?.ToString()?.Replace("~", "");
                            user_id = UserId;

                            var recentChatFirebaseModel = new RecentChatFirebaseModel()
                            {
                                message = Message,
                                seen = false,
                                time = long.Parse(currentTime),
                                image = image,
                                user_id = user_id,
                                name = name,
                            };

                            firebaseClient.Child("recent_chat/" + Contact + "/" + UserId).PatchAsync(recentChatFirebaseModel);



                            name = ContactUser.Data["COMPANY_NAME_ENGLISH"]?.ToString();
                            image = ConfigurationManager.AppSettings["baseurl"]?.ToString() + ContactUser.Data["COMPANY_LOGO_PATH"]?.ToString()?.Replace("~", "");
                            user_id = Contact;

                            recentChatFirebaseModel = new RecentChatFirebaseModel()
                            {
                                message = Message,
                                seen = true,
                                time = long.Parse(currentTime),
                                image = image,
                                user_id = user_id,
                                name = name,
                            };

                            firebaseClient.Child("recent_chat/" + UserId + "/" + Contact).PatchAsync(recentChatFirebaseModel);



                        }
                        else
                        {
                            // company user
                            MyUser = await publicUserService.GetSinglePublicUserAccountById(Contact);
                            ContactUser = await businessUserService.GetSingleCompanyByCompanyCode(UserId);

                            name = MyUser.Data["FIRST_NAME"]?.ToString() + " " + MyUser.Data["LAST_NAME"]?.ToString();
                            image = ConfigurationManager.AppSettings["baseurl"]?.ToString() + MyUser.Data["PROFILE_PHOTO_PATH"]?.ToString()?.Replace("~", "");
                            user_id = Contact;

                            var recentChatFirebaseModel = new RecentChatFirebaseModel()
                            {
                                message = Message,
                                seen = true,
                                time = long.Parse(currentTime),
                                image = image,
                                user_id = user_id,
                                name = name,
                            };

                            firebaseClient.Child("recent_chat/" + UserId + "/" + Contact).PatchAsync(recentChatFirebaseModel);



                            name = ContactUser.Data["COMPANY_NAME_ENGLISH"]?.ToString();
                            image = ConfigurationManager.AppSettings["baseurl"]?.ToString() + ContactUser.Data["COMPANY_LOGO_PATH"]?.ToString()?.Replace("~", "");
                            user_id = Contact;

                            recentChatFirebaseModel = new RecentChatFirebaseModel()
                            {
                                message = Message,
                                seen = false,
                                time = long.Parse(currentTime),
                                image = image,
                                user_id = user_id,
                                name = name,
                            };

                            firebaseClient.Child("recent_chat/" + Contact + "/" + UserId).PatchAsync(recentChatFirebaseModel);
                        }

                        
                    }

                    //firebaseClient.Child("messages/" + UserId + "/" + Contact).PostAsync(sendMessageData);
                    //firebaseClient.Child("messages/" + Contact + "/" + UserId).PostAsync(sendMessageData);
                    var key = (await firebaseClient.Child("messages/" + UserId + "/" + Contact).PostAsync(sendMessageData)).Key;

                    // Post the message data using the generated key
                    await firebaseClient.Child("messages/" + UserId + "/" + Contact + "/" + key).PutAsync(sendMessageData);
                    await firebaseClient.Child("messages/" + Contact + "/" + UserId + "/" + key).PutAsync(sendMessageData);
                }

                return Json("success");
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        [HttpPost]
        public async Task<ActionResult> SendImages()
        {
            // Validate the file input
            if (Request.Files.Count == 0)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.No_files_uploaded }, JsonRequestBehavior.AllowGet);
            }

            var files = Request.Files;

            DateTimeOffset dto = new DateTimeOffset(DateTime.UtcNow);
            string currentTime = dto.ToUnixTimeMilliseconds().ToString();

            string UserId = Request.Form["UserId"]?.ToString();
            string CompanyName = Request.Form["CompanyName"]?.ToString();
            string Contact = Request.Form["Contact"]?.ToString();
            string Message = Request.Form["Message"]?.ToString();

            var uploadResults = new List<MessageDataModel>();

            try
            {
                for (int i = 0; i < files.Count; i++)
                {
                    var file = files[i];
                    if (file != null && file.ContentLength > 0)
                    {
                        var downloadUrl = await UploadFileToFirebaseAsync(file, UserId, Contact);
                        uploadResults.Add(new MessageDataModel()
                        {
                            attachment_url = downloadUrl,
                            attachment_name = file.FileName,
                            seen = false,
                            attachment_size = file.ContentLength,
                            attachment_type = file.ContentType,
                            message = "attachment",
                            message_type = "attachment",
                            time = long.Parse(currentTime),
                            username = CompanyName,
                            user_id = UserId
                        });
                    }
                }

                var recentChatFirebaseModel = new UpdateRecentChatFirebaseModel()
                {
                    message = uploadResults.LastOrDefault().message,
                    seen = false,
                    time = long.Parse(currentTime)
                };

                firebaseClient.Child("recent_chat/" + UserId + "/" + Contact).PatchAsync(recentChatFirebaseModel);
                firebaseClient.Child("recent_chat/" + Contact + "/" + UserId).PatchAsync(recentChatFirebaseModel);

                for (int i = 0; i < uploadResults.Count; i++)
                {
                    var result = uploadResults[i];
                    firebaseClient.Child("messages/" + UserId + "/" + Contact).PostAsync(result);
                    firebaseClient.Child("messages/" + Contact + "/" + UserId).PostAsync(result);
                }

                if (!string.IsNullOrEmpty(Message))
                {
                    var sendMessageResult = SendMessage(Message, Contact, UserId, CompanyName);
                }


                return Json(new AddUpdateDelete() { Status = true, Message = Resource.Success }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                // Handle errors and display them in the view
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.No_files_uploaded }, JsonRequestBehavior.AllowGet);
            }
        }

        // Helper method to upload a file to Firebase Storage
        private async Task<string> UploadFileToFirebaseAsync(HttpPostedFileBase file, string UserId, string Contact)
        {

            var storage = new FirebaseStorage(
                "barrway-b1b6f.appspot.com",
                new FirebaseStorageOptions
                {
                    ThrowOnCancel = true
                });

            string downloadUrl = "";

            using (var stream = new MemoryStream())
            {
                await file.InputStream.CopyToAsync(stream);

                stream.Position = 0;

                var uploadTask = storage.Child(UserId + "/" + Contact)
                                        .Child(file.FileName)
                                        .PutAsync(stream);

                downloadUrl = await uploadTask;
            }

            return downloadUrl;
        }

        [HttpPost]
        public async Task<JsonResult> DeleteMessage(string MessageId, string Contact, string UserId)
        {
            try
            {
                var identity = (ClaimsIdentity)User.Identity;
                IEnumerable<Claim> claims = identity.Claims;
                string myUID = APIUserIdentity.UserID;
                string userName = APIUserIdentity.UserName;

                if (!string.IsNullOrEmpty(MessageId))
                {
                    var messageData = await firebaseClient.Child("messages/" + UserId + "/" + Contact + "/").OnceAsync<Object>();

                    foreach (var item in messageData)
                    {
                        if (item.Key == MessageId)
                        {
                            var temp = JsonConvert.DeserializeObject<MessageDataViewModel>(JsonConvert.SerializeObject(item.Object));
                            if (temp.user_id == UserId)
                            {
                                firebaseClient.Child("messages/" + UserId + "/" + Contact + "/" + MessageId).DeleteAsync();
                                firebaseClient.Child("messages/" + Contact + "/" + UserId + "/" + MessageId).DeleteAsync();
                                break;
                            }
                            
                        }
                    }

                    //await firebaseClient.Child("recent_chat/" + CompanyCode + "/" + Contact).PatchAsync(recentChatFirebaseModel);
                    //await firebaseClient.Child("recent_chat/" + Contact + "/" + CompanyCode).PatchAsync(recentChatFirebaseModel);
                }

                return Json("success");
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private DateTime UnixSecondsToDateTime(long timestamp, bool local = false)
        {
            var offset = DateTimeOffset.FromUnixTimeMilliseconds(timestamp);
            return local ? offset.LocalDateTime : offset.UtcDateTime;
        }
    }

    public class FileUploadModel
    {
        public IFormFile File { get; set; }
    }

    public class UpdateRecentChatFirebaseModel
    {
        public string message { get; set; }
        public bool seen { get; set; }
        public double time { get; set; }
    }

    public class UpdateSeenStatusModel
    {
        public bool seen { get; set; }
        public double seen_time { get; set; }
    }

    public class RecentChatFirebaseModel
    {
        public string image { get; set; }
        public string message { get; set; }
        public string name { get; set; }
        public bool seen { get; set; }
        public double time { get; set; }
        public double seen_time { get; set; }
        public string user_id { get; set; }
    }


    public class MessageDataViewModel
    {
        public string message { get; set; }
        public string time { get; set; }
        public string username { get; set; }
        public string user_id { get; set; }
        public string attachment_type { get; set; }
        public string attachment_name { get; set; }
        public string attachment_size { get; set; }
        public string attachment_url { get; set; }
        public string message_type { get; set; }
        public bool seen { get; set; }
        public string seen_time { get; set; }
    }

    public class MessageDataModel
    {
        public string message { get; set; }
        public double time { get; set; }
        public string username { get; set; }
        public string user_id { get; set; }
        public string attachment_type { get; set; }
        public string attachment_name { get; set; }
        public double attachment_size { get; set; }
        public string attachment_url { get; set; }
        public string message_type { get; set; }
        public bool seen { get; set; }
        public double seen_time { get; set; }
    }

}