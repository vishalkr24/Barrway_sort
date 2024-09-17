using Barrway.DTO.Common;
using Barrway.DTO.Notification;
using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.IRepository
{
    public interface INotificationService
    {
       
        Task<AddUpdateDelete> GetNotificationList(GenerateDynamicFormData data, string userId);


        Task<AddUpdateDelete> SeveNotificationDetails(CreateNotification model);
        Task<FbToken> GetuserFBtoken(string userId);

        Task<AddUpdateDelete> UpdateFbMessageToken(string userId, string token);



        Task<AddUpdateDelete> GetCalendarList(string userId);
        Task<AddUpdateDelete> GetServiceList(string userId, string Calendercode);


        Task<AddUpdateDelete> GetSessionList(string userId, string CalendarCode, string fromDate, string Todate);
        Task<AddUpdateDelete> GetClientList(string userId, string CompanyCode);


        Task<List<NotificationPerson>> ParticiepentPerCalendar(string CalendarCode);




        Task<List<NotificationPerson>> ParticiepentPerService(string ActivityId);
        Task<List<IDictionary<string, object>>> ParticiepenPerSession(string EventID);
        Task<List<IDictionary<string, object>>> ParticiepenPerPerson();

    }
}
