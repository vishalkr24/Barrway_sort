using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FirebaseAdmin.Messaging;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.SqlServer.Server;
using Newtonsoft.Json;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Web.Hosting;
using Newtonsoft.Json.Linq;
using Barrway.Service.IRepository;

namespace Barrway.Service.Repository
{


    public class PushNotificationFCMService: IPushNotificationFCMService
    {
        private string bearertoken = "";

        public PushNotificationFCMService()
        {
            //    string credentialsPath = HostingEnvironment.MapPath("~/cps-mungra-firebase-adminsdk-czgej-64814323c4.json"); //Download from Firebase Console ServiceAccount

            //    if (FirebaseApp.DefaultInstance == null)
            //    {
            //        FirebaseApp.Create(new AppOptions()
            //        {
            //            Credential = GoogleCredential.FromFile(credentialsPath),
            //        });
            //    }

            string fileName = HostingEnvironment.MapPath("~/service_account.json"); //Download from Firebase Console ServiceAccount

            string scopes = "https://www.googleapis.com/auth/firebase.messaging";
            using (var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read))
            {
                bearertoken = GoogleCredential
                  .FromStream(stream) // Loads key file
                  .CreateScoped(scopes) // Gathers scopes requested
                  .UnderlyingCredential // Gets the credentials
                  .GetAccessTokenForRequestAsync().Result; // Gets the Access Token

            }
        }

        //public string GenerateFCM_Auth()
        //{
        //    //----------Generating Bearer token for FCM---------------

        //    string fileName = HostingEnvironment.MapPath("~/cps-mungra-firebase-adminsdk-czgej-64814323c4.json"); //Download from Firebase Console ServiceAccount

        //    string scopes = "https://www.googleapis.com/auth/firebase.messaging";
        //    using (var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read))
        //    {

        //        bearertoken = GoogleCredential
        //          .FromStream(stream) // Loads key file
        //          .CreateScoped(scopes) // Gathers scopes requested
        //          .UnderlyingCredential // Gets the credentials
        //          .GetAccessTokenForRequestAsync().Result; // Gets the Access Token

        //    }

        //    return bearertoken;
        //}

        public bool SendNotifcn(string title, string description)
        {
            ///--------Calling FCM-----------------------------

            var clientHandler = new HttpClientHandler();
            var client = new HttpClient(clientHandler);

            client.BaseAddress = new Uri("https://fcm.googleapis.com/v1/projects/cps-mungra/messages:send"); // FCM HttpV1 API

            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearertoken); // Authorization Token in this variable

            //---------------Assigning Of data To Model --------------

            Root_All rootObj;

            rootObj = new Root_All();
            rootObj.message = new Message_All();

            rootObj.message.topic = "CPS_STUDENT_ALL"; //FCM Token id

            rootObj.message.data = new Data()
            {
                title = title,
                description = description
                
            };

            rootObj.message.android = new AndroidC()
            {
                direct_boot_ok = true,
                priority = "high"
            };

            var jsonObj = JsonConvert.SerializeObject(rootObj);

            //------------------------Calling Of FCM Notify API-------------------

            var data = new StringContent(jsonObj, Encoding.UTF8, "application/json");
            data.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            var response = client.PostAsync("https://fcm.googleapis.com/v1/projects/cps-mungra/messages:send", data).Result; // Calling The FCM httpv1 API

            //---------- Deserialize Json Response from API ----------------------------------

            var jsonResponse = response.Content.ReadAsStringAsync().Result;
            var responseObj = JsonConvert.DeserializeObject(jsonResponse);
            return response.IsSuccessStatusCode ? true : false;

        }

        //public async Task<bool> SendToUsers(List<string> tokens, string title, string description)
        //{
        //    var message = new MulticastMessage()
        //    {
        //        Tokens = tokens,
        //        Notification = new Notification
        //        {
        //            Title = title,
        //            Body = description
        //        }
        //    };

        //    try
        //    {
        //        var response = await FirebaseMessaging.DefaultInstance.SendMulticastAsync(message);

        //        if (response.SuccessCount > 0)
        //        {
        //            return true;
        //        }
        //        else
        //        {
        //            return false;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return false;
        //        Console.WriteLine("Error sending message: " + ex.Message);
        //    }
        //}

        public bool SendToUsers(List<string> tokens, string title, string description)
        {
            ///--------Calling FCM-----------------------------

            var clientHandler = new HttpClientHandler();
            var client = new HttpClient(clientHandler);

            client.BaseAddress = new Uri("https://fcm.googleapis.com/v1/projects/barrway-b1b6f/messages:send"); // FCM HttpV1 API

            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearertoken); // Authorization Token in this variable

            //---------------Assigning Of data To Model --------------

            var obj = new
            {
                message = new
                {
                    //token = tokens.FirstOrDefault(),
                    token = tokens,
                    data = new Data()
                    {
                        title = title,
                        description = description
                       
                    }
                }
            };

            bool status = false;

           


            return status;

            tokens.ForEach(x =>
            {
                var jsonObj = JsonConvert.SerializeObject(obj);

                //------------------------Calling Of FCM Notify API-------------------

                var data = new StringContent(jsonObj, Encoding.UTF8, "application/json");
                data.Headers.ContentType = new MediaTypeHeaderValue("application/json");

                var response = client.PostAsync("https://fcm.googleapis.com/v1/projects/barrway-b1b6f/messages:send", data).Result; // Calling The FCM httpv1 API

                //---------- Deserialize Json Response from API ----------------------------------

                var jsonResponse = response.Content.ReadAsStringAsync().Result;
                var responseObj = JsonConvert.DeserializeObject(jsonResponse);

                status = response.IsSuccessStatusCode ? true : status;
            });

            return status;
        }

        public bool SendToUser(string tokens, string title, string description)
        {
            ///--------Calling FCM-----------------------------

            var clientHandler = new HttpClientHandler();
            var client = new HttpClient(clientHandler);

            client.BaseAddress = new Uri("https://fcm.googleapis.com/v1/projects/barrway-b1b6f/messages:send"); // FCM HttpV1 API

            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearertoken); // Authorization Token in this variable

            //---------------Assigning Of data To Model --------------

            var obj = new
            {
                message = new
                {
                    //token = tokens.FirstOrDefault(),
                    token = tokens,
                    data = new Data()
                    {
                        title = title,
                        description = description

                    }
                }
            };

            bool status = false;

            var jsonObj = JsonConvert.SerializeObject(obj);

            //------------------------Calling Of FCM Notify API-------------------

            var data = new StringContent(jsonObj, Encoding.UTF8, "application/json");
            data.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            var response = client.PostAsync("https://fcm.googleapis.com/v1/projects/barrway-b1b6f/messages:send", data).Result; // Calling The FCM httpv1 API

            //---------- Deserialize Json Response from API ----------------------------------

            var jsonResponse = response.Content.ReadAsStringAsync().Result;
            var responseObj = JsonConvert.DeserializeObject(jsonResponse);

            status = response.IsSuccessStatusCode ? true : status;


            return status;

      
        }


        



        public class Data
        {
            public string title
            {
                get;
                set;
            }

            public string description
            {
                get;
                set;
            }

            public string session
            {
                get;
                set;
            }

        }

        public class Message
        {

            public List<string> tokens
            {
                get;
                set;
            }

            public Data data
            {
                get;
                set;
            }

            public AndroidC android
            {
                get;
                set;
            }

        }

        public class Message_All
        {

            public string topic
            {
                get;
                set;
            }

            public Data data
            {
                get;
                set;
            }

            public AndroidC android
            {
                get;
                set;
            }

        }

        public class AndroidC
        {

            public string priority
            {
                get;
                set;
            }

            public bool direct_boot_ok
            {
                get;
                set;
            }

        }

        public class Root
        {

            public Message message
            {
                get;
                set;
            }

        }

        public class Root_All
        {

            public Message_All message
            {
                get;
                set;
            }

        }

    }

    

   
}
