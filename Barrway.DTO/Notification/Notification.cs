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

}
