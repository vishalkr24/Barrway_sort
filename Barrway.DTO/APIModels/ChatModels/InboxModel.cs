using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.APIModels.ChatModels
{
    public class InboxModel
    {
        public string Id { get; set; }
        public string USER_ID { get; set; }
        public string CHAT_USER_ID { get; set; }
        public string READ_STATUS { get; set; } = "N";
        public string LAST_MESSAGE { get; set; }
        public string MESSAGE_TIME { get; set; }
    }

    public class InboxViewModel
    {
        public string Id { get; set; }
        public string USER_ID { get; set; }
        public string COMPANY_NAME { get; set; }
        public string CHAT_USER_ID { get; set; }
        public string PROFILE_PHOTO { get; set; }
        public string FULL_NAME { get; set; }
        public string READ_STATUS { get; set; } = "N";
        public string LAST_MESSAGE { get; set; }
        public string MESSAGE_TIME { get; set; }
    }
}
