using Firebase.Auth;
using Firebase.Database;
using Firebase.Database.Query;
using Barrway.Service.IRepository;
using Barrway.DTO.BusinessModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json;
using System.Threading.Tasks;
using Barrway.DTO.Common;
using System.IO;
using Barrway.Security;
using FormGeneratorDTOs.DTOs;
using System.Text;
using System.Net.Http.Headers;
using System.Net.Http;
using Barrway.Utility.Common;
using Microsoft.AspNet.SignalR;
using Barrway.WebSocket;
using Microsoft.IdentityModel.Tokens;
using DocumentFormat.OpenXml.Office2010.Excel;

using Barrway.DTO.MarketplaceModels;

using DocumentFormat.OpenXml.EMMA;
using System.Security.Claims;
using System.Net.Sockets;
using System.Configuration;
using System.Runtime.CompilerServices;
using Firebase.Storage;
using Microsoft.AspNet.Http;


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

                return Json(new AddUpdateDelete() { Status = true, Message = "Success" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = "Something went wrong" }, JsonRequestBehavior.AllowGet); ;
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetInboxList(string CompanyCode)
        {
            try
            {
                var companyResult = await businessUserService.GetSingleCompanyByCompanyCode(CompanyCode);

                var dbSendertoRecieverChats = await firebaseClient
                      .Child("recent_chat")
                      .Child(CompanyCode).OnceAsync<RecentChatFirebaseModel>();

                List<InboxViewModel> messages = new List<InboxViewModel>();

                foreach (var item in dbSendertoRecieverChats)
                {
                    messages.Add(new InboxViewModel()
                    {
                        CHAT_USER_ID = item.Object.user_id,
                        COMPANY_NAME = companyResult.Data["COMPANY_NAME_ENGLISH"]?.ToString(),
                        FULL_NAME = item.Object.name,
                        LAST_MESSAGE = item.Object.message,
                        MESSAGE_TIME = UnixSecondsToDateTime(long.Parse(item.Object.time.ToString())).ToString("dd MMM - hh:mm tt"),
                        READ_STATUS = item.Object.seen ? "Y" : "N",
                        PROFILE_PHOTO = item.Object.image,
                        USER_ID = CompanyCode,
                        Id = item.Object.user_id
                    });
                }

                return Json(new AddUpdateDelete() { Status = true, Message = "Success", Data = messages }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete());
            }
        }

        [HttpPost]
        public async Task<JsonResult> SendMessage(string Message, string Contact, string CompanyCode, string CompanyName)
        {
            try
            {
                var identity = (ClaimsIdentity)User.Identity;
                IEnumerable<Claim> claims = identity.Claims;
                string myUID = APIUserIdentity.UserID;
                string userName = APIUserIdentity.UserName;

                DateTimeOffset dto = new DateTimeOffset(DateTime.UtcNow);
                string currentTime = dto.ToUnixTimeMilliseconds().ToString();

                var user = await publicUserService.GetSinglePublicUserAccountById(Contact);

                var sendMessageData = new MessageDataModel()
                {
                    message = Message,
                    time = long.Parse(currentTime),
                    username = CompanyName,
                    user_id = CompanyCode,
                    attachment_type = "",
                    attachment_name = "",
                    attachment_size = 0,
                    attachment_url = "",
                    message_type = "text",
                    seen = false
                };

                var recentChatFirebaseModel = new UpdateRecentChatFirebaseModel()
                {
                    message = Message,
                    seen = false,
                    time = long.Parse(currentTime)
                };

                if (!string.IsNullOrEmpty(Message))
                {
                    await firebaseClient.Child("recent_chat/" + CompanyCode + "/" + Contact).PatchAsync(recentChatFirebaseModel);
                    await firebaseClient.Child("recent_chat/" + Contact + "/" + CompanyCode).PatchAsync(recentChatFirebaseModel);

                    await firebaseClient.Child("messages/" + CompanyCode + "/" + Contact).PostAsync(sendMessageData);
                    await firebaseClient.Child("messages/" + Contact + "/" + CompanyCode).PostAsync(sendMessageData);
                }

                return Json("success");
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        [HttpPost]
        public async Task<ActionResult> SendImages(IEnumerable<HttpPostedFileBase> files)
        {
            // Validate the file input
            if (files == null || !files.GetEnumerator().MoveNext())
            {
                return Json(new AddUpdateDelete() { Status = false, Message = "Please upload at least one file." });
            }

            DateTimeOffset dto = new DateTimeOffset(DateTime.UtcNow);
            string currentTime = dto.ToUnixTimeMilliseconds().ToString();

            string CompanyCode = Request.Form["CompanyCode"]?.ToString();
            string CompanyName = Request.Form["CompanyName"]?.ToString();
            string Contact = Request.Form["Contact"]?.ToString();

            var uploadResults = new List<MessageDataModel>();

            try
            {
                // Iterate over each file and upload to Firebase
                foreach (var file in files)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        var downloadUrl = await UploadFileToFirebaseAsync(file, CompanyCode, Contact);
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
                            user_id = CompanyCode
                        });
                    }
                }

                var recentChatFirebaseModel = new UpdateRecentChatFirebaseModel()
                {
                    message = uploadResults.LastOrDefault().message,
                    seen = false,
                    time = long.Parse(currentTime)
                };

                await firebaseClient.Child("recent_chat/" + CompanyCode + "/" + Contact).PatchAsync(recentChatFirebaseModel);
                await firebaseClient.Child("recent_chat/" + Contact + "/" + CompanyCode).PatchAsync(recentChatFirebaseModel);

                uploadResults.ForEach(async result =>
                {
                    await firebaseClient.Child("messages/" + CompanyCode + "/" + Contact).PostAsync(result);
                    await firebaseClient.Child("messages/" + Contact + "/" + CompanyCode).PostAsync(result);
                });

                return Json(new AddUpdateDelete() { Status = true, Message = "Success" });
            }
            catch (Exception ex)
            {
                // Handle errors and display them in the view
                return Json(new AddUpdateDelete() { Status = false, Message = "Failed to send files!" });
            }
        }

        // Helper method to upload a file to Firebase Storage
        private async Task<string> UploadFileToFirebaseAsync(HttpPostedFileBase file, string CompanyCode, string Contact)
        {
            // Initialize Firebase Storage with your Firebase Storage bucket URL
            var storage = new FirebaseStorage(
                "your-firebase-storage-bucket-url", // Replace with your Firebase Storage bucket URL
                new FirebaseStorageOptions
                {
                    ThrowOnCancel = true
                });

            // Convert HttpPostedFileBase to a MemoryStream
            using (var stream = new MemoryStream())
            {
                await file.InputStream.CopyToAsync(stream);
                stream.Position = 0;

                // Upload the file stream to Firebase Storage
                var uploadTask = storage.Child(CompanyCode)
                                        .Child(Contact)
                                        .Child(file.FileName)
                                        .PutAsync(stream);

                // Optional: Track the upload progress
                uploadTask.Progress.ProgressChanged += (s, e) =>
                {
                    Console.WriteLine($"Upload Progress: {e.Percentage}%");
                };

                // Await the task to get the download URL
                string downloadUrl = await uploadTask;
                return downloadUrl;
            }
        }

        [HttpPost]
        public async Task<JsonResult> DeleteMessage(string MessageId, string Contact, string CompanyCode)
        {
            try
            {
                var identity = (ClaimsIdentity)User.Identity;
                IEnumerable<Claim> claims = identity.Claims;
                string myUID = APIUserIdentity.UserID;
                string userName = APIUserIdentity.UserName;

                if (!string.IsNullOrEmpty(MessageId))
                {
                    var message = await firebaseClient.Child("messages/" + CompanyCode + "/" + Contact + "/" + MessageId).OnceAsync<RecentChatFirebaseModel>();

                    if (message.FirstOrDefault().Object.user_id == CompanyCode)
                    {
                        await firebaseClient.Child("messages/" + CompanyCode + "/" + Contact + "/" + MessageId).DeleteAsync();
                        await firebaseClient.Child("messages/" + Contact + "/" + CompanyCode + "/" + MessageId).DeleteAsync();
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

    public class RecentChatFirebaseModel
    {
        public string image { get; set; }
        public string message { get; set; }
        public string name { get; set; }
        public bool seen { get; set; }
        public double time { get; set; }
        public string user_id { get; set; }
    }


    public class MessageDataViewModel
    {
        public string message { get; set; }
        public double time { get; set; }
        public bool myMessage { get; set; }
        public string id { get; set; }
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
    }

}