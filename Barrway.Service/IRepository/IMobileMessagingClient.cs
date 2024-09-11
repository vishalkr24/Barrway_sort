using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.IRepository
{
    public interface IMobileMessagingClient
    {
        Task<string> SendNotification(string title, string body, string body_chi, IDictionary<string, string> customData, string userName);
        Task<string> SendNotificationAllWebReq(IDictionary<string, string> customData, List<string> userNames);
        Task<string> SendNotification(IDictionary<string, string> customData, string userName);
    }
}
