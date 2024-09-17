using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.Notification
{
    public class NotificationBody
    {
        public string Title { get; set; }
        public string Body { get; set; }
    }

    public class Message_
    {
        public  string Token { get; set; }
        public  data Data { get; set; }
        public NotificationBody Notification { get; set; }
    }
    public class data
    {
        public string Body { get; set; }
        public string title { get; set; }
        public string Key1 { get; set; }
        public string Key2 { get; set; }
    }

    public class Notification
    {
        public Message_ message { get; set; }
    
}

    public class FbToken
    {
        [Required]
        public string message_token { get; set; }
    }


    public class CreateNotification
    {
        public string SendTo { get; set; }
        public string ServiceId { get; set; }
        public string SessionId { get; set; }
        public string ClientUserId { get; set; }
        public DateTime SendDateTime { get; set; }
        public string NotificationEnglish { get; set; }
        public string NotificationChinese { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
        public string CalendarCode { get; set; }
        public string CompanyCode { get; set; }
        public string CreateUser { get; set; }
    }


}
