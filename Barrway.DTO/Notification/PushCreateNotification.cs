using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.Notification
{
    public class PushCreateNotification
    {
        public string CALENDAR_CODE { get; set; }
        [Required]
        public string COMPANY_CODE { get; set; }
        [Required]
        public string MESSAGE_CHINESE { get; set; }
        [Required]
        public string MESSAGE_ENGLISH { get; set; }
        [Required]
        public string NOTIFICATION_TYPE { get; set; }
    }
    public class PushCreateNotificationService
    {
        [Required]
        public string CALENDAR_CODE { get; set; }
        [Required]
        public string COMPANY_CODE { get; set; }
        [Required]
        public string MESSAGE_CHINESE { get; set; }
        [Required]
        public string MESSAGE_ENGLISH { get; set; }
        [Required]
        public string SERVICE_IDS { get; set; }
        [Required]
        public string NOTIFICATION_TYPE { get; set; }
    }
    public class PushCreateNotificationSession
    {
        [Required]
        public string CALENDAR_CODE { get; set; }
        [Required]
        public string COMPANY_CODE { get; set; }
        [Required]
        public string MESSAGE_CHINESE { get; set; }
        [Required]
        public string MESSAGE_ENGLISH { get; set; }
        [Required]
        public string SESSION_IDS { get; set; }
        [Required]
        public string NOTIFICATION_TYPE { get; set; }
    }
    public class PushSendNotificationClient
    {
        public string CALENDAR_CODE { get; set; }
        [Required]
        public string COMPANY_CODE { get; set; }
        [Required]
        public string MESSAGE_CHINESE { get; set; }
        [Required]
        public string MESSAGE_ENGLISH { get; set; }
        public string CLIENT_IDS { get; set; }
        public string SESSION_IDS { get; set; }
        public string SERVICE_IDS { get; set; }
        [Required]
        public string NOTIFICATION_TYPE { get; set; }
    }
    public class SaveDraftCreateNotificationService
    {
        public string CALENDAR_CODE { get; set; }
        [Required]
        public string COMPANY_CODE { get; set; }
        [Required]
        public string MESSAGE_CHINESE { get; set; }
        [Required]
        public string MESSAGE_ENGLISH { get; set; }
        public string SERVICE_IDS { get; set; }
        public string SESSION_IDS { get; set; }
        public string CLIENT_IDS { get; set; }
        [Required]
        public string NOTIFICATION_TYPE { get; set; }
    }
    public class RequestSessionNotification 
    {
        public string CALENDAR_CODE { get; set; }
        public string COMPANY_CODE { get; set; }
        public string FROM_DATE { get; set; }
        public string TO_DATE { get; set; }
    }
}
