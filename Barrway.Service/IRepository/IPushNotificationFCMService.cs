using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.IRepository
{
    public interface IPushNotificationFCMService
    {
        bool SendNotifcn(string title, string description);
        bool SendToUsers(List<string> tokens, string title, string description);
        bool SendToUser(string tokens, string title, string description);
    }
}
