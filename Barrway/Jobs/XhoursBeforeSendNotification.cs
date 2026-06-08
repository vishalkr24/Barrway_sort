using Barrway.DTO.Notification;
using Barrway.Service.IRepository;
using Barrway.Service.Repository;
using Barrway.Utility.Common;
using Quartz;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Services;

namespace Barrway.Jobs
{
    public class XhoursBeforeSendNotification
    {
        //public async Task Execute(IJobExecutionContext context)
        //{
        //    INotificationService notificationService = DependencyResolver.Current.GetService<NotificationService>();

        //    var notificationMaster = await notificationService.GetNotificationMaster(NotificationCode.X_HOUR_BEFORE_CODE);
        //    //if (notificationMaster != null)
        //    //{
        //    //    var notiMaster = notificationMaster.Data;
        //    //    IJobService jobService = DependencyResolver.Current.GetService<JobService>();
        //    //    IMobileMessagingClient mobileMessagingClient = DependencyResolver.Current.GetService<MobileMessagingClient>();

        //    //    var result = await jobService.GetAllSessionXHoursBefore();

        //    //    if (result.Status)
        //    //    {
        //    //        var allusers = result.Data as List<IDictionary<string, object>>;

        //    //        if (allusers != null && allusers.Count() > 0)
        //    //        {

        //    //            foreach (var item in allusers)
        //    //            {
        //    //                string startTime = Convert.ToDateTime(item["start"]).ToString(AppSettings.job_date_format);
        //    //                int sessionId = Convert.ToInt32(item["Id"]);
        //    //                string M_USER_ID = item["M_USER_ID"]?.ToString();
        //    //                string CLLR_USER_ID = item["CLLR_USER_ID"]?.ToString();
        //    //                IDictionary<string, string> payload = new Dictionary<string, string>();
        //    //                notiMaster.N_DESC_ENG = notificationService.MsgReplaceDate(notiMaster.N_DESC_ENG, startTime);
        //    //                notiMaster.N_DESC_CHI = notificationService.MsgReplaceDate(notiMaster.N_DESC_CHI, startTime);
        //    //                payload.Add("title", notiMaster.N_TITLE);
        //    //                payload.Add("message", notiMaster.N_DESC_ENG);
        //    //                payload.Add("message_chi", notiMaster.N_DESC_CHI);
        //    //                payload.Add("N_CODE", notiMaster.N_CODE);
        //    //                payload.Add("user_name", M_USER_ID);
        //    //                await mobileMessagingClient.SendNotification(payload, M_USER_ID);
        //    //                payload["user_name"] = CLLR_USER_ID;
        //    //                await mobileMessagingClient.SendNotification(payload, CLLR_USER_ID);

        //    //                await notificationService.UpdateXHourBeforeStatusofSession(sessionId);
        //    //            }
        //    //        }
        //    //    }
        //    //}
        //}
    }
}