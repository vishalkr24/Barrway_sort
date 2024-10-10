using Barrway.Service.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using NLog;
using Barrway.DTO.Notification;
using System.Collections.ObjectModel;
using System.IO;
using Newtonsoft.Json;
using Barrway.DTO.Common;

namespace Barrway.Service.Repository
{
    public class MobileMessagingClient : IMobileMessagingClient
    {
        private readonly FirebaseMessaging messaging;
        public MobileMessagingClient()
        {
            if (FirebaseApp.DefaultInstance == null)
            {
                var app = FirebaseApp.Create(new AppOptions() { Credential = GoogleCredential.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "service_account.json")).CreateScoped("https://www.googleapis.com/auth/firebase.messaging") });
                messaging = FirebaseMessaging.GetMessaging(app);
            }
            else
            {
                var app = FirebaseApp.DefaultInstance;
                messaging = FirebaseMessaging.GetMessaging(app);
            }
        }
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();


        public async Task<string> SendNotification(string title, string body, string body_chi, IDictionary<string, string> customData, string userName)
        {
            if (customData != null)
            {
                customData.Add("title", title);
                customData.Add("message", body);
                customData.Add("message_chi", body_chi);
                customData.Add("user_name", userName);
            }

            //var result = await messaging.SendAsync(CreateNotification(title, body, customData, userName));
            var result = await SendNotificationWebReq(customData, userName);
            return AppMessage.Success;
        }

        public async Task<string> SendNotification(IDictionary<string, string> customData, string userName)
        {
            //var result = await messaging.SendAsync(CreateNotification(title, body, customData, userName));
            var result = await SendNotificationWebReq(customData, userName);
            return AppMessage.Success;
        }



        public async Task<string> SendNotificationWebReq(IDictionary<string, string> customData, string userName)
        {

            //var sqlString = $@"select top 1 FIRBASE_REG_ID from USER_MASTER_1921 where [USER_NAME]=N'{userName}'";

            //var regId = (await sqlFunction.ExecuteSqlQuery<string>(sqlString)).FirstOrDefault();
            var regId = "";
            if (string.IsNullOrEmpty(regId))
            {

                return "no regId found";
            }
            List<string> FB_TOKEN = new List<string>();
            FB_TOKEN.Add(regId);
            var result = await SendNotificationAllWebReq(customData, FB_TOKEN);
            return AppMessage.Success;
        }



        public async Task<string> SendNotificationAllWebReq(IDictionary<string, string> customData, List<string> FB_TOKEN)
        {


            try
            {
                List<Message> messages = new List<Message>();
                foreach (var item in FB_TOKEN)
                {
                    var message = CreateNotification(customData["title"].ToString(), customData["message"].ToString(), customData, item);


                    logger.Info("----------------------------------registerIds---------------------------------------------");
                    logger.Info(JsonConvert.SerializeObject(item));
                    logger.Info("----------------------------------customData----------------------------------------------");
                    logger.Info(JsonConvert.SerializeObject(message));
                    logger.Info("------------------------------------------------------------------------------------------");

                    messages.Add(message);
                }
                var result = await messaging.SendAllAsync(messages);


                logger.Info("------------------------- FailureCount:" + result.FailureCount + "-------");
                logger.Info("------------------------- SuccessCount:" + result.SuccessCount + "-------");

                //result.Responses

                return AppMessage.Success;
            }
            catch (Exception ex)
            {
                logger.Error(ex);
                return ex.Message;
            }
        }




        private Message CreateNotification(string title, string notificationBody, IDictionary<string, string> customData, string FB_TOKEN)
        {
            return new Message()
            {
                //Token = token,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High
                },
                //Notification = new Notification()
                //{
                //    Body = notificationBody,
                //    Title = title
                //},
                Apns = new ApnsConfig()
                {
                    Aps = new Aps()
                    {
                        Alert = new ApsAlert()
                        {
                            Body = notificationBody,
                            Title = title
                        },
                        Sound = "default",
                        MutableContent = true
                    }
                },
                Data = new ReadOnlyDictionary<string, string>(customData),
                Token = FB_TOKEN,

            };
        }

        
    }
}
