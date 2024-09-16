using Barrway.DTO.Common;
using Barrway.DTO.Notification;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.IRepository
{
    public interface INotificationService
    {
        Task<List<IDictionary<string, object>>> ParticiepentPerCalendar(string CalanderCode);
        Task<List<IDictionary<string, object>>> ParticiepenPerService(string CalanderCode);
        Task<List<IDictionary<string, object>>> ParticiepenPerClassORcourse(string CompanyCode, string CalanderCode);

        Task<FbToken> GetuserFBtoken(string userId);
        Task<AddUpdateDelete> UpdateFbMessageToken(string userId, string token);
    }
}
