using Barrway.DTO.APIModels.Account;
using Barrway.DTO.APIModels.Calendar;
using Barrway.DTO.APIModels.SearchAPI;
using Barrway.DTO.Common;
using Barrway.DTO.Notification;
using Barrway.Security;
using Barrway.Service.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Description;

namespace Barrway.Controllers.API.v1
{
    [JwtAuthentication]
    public class NotificationController : ApiController
    {
       
        private readonly INotificationService notificationService;

        public NotificationController(INotificationService NotificationService)
        {
            this.notificationService = NotificationService;
        }

        //[HttpGet]
        //[Route("api/user/GetFBtoken")]       
        //public async Task<IHttpActionResult> GetFBtoken()
        //{
        //    try
        //    {
        //        var result = await notificationService.GetuserFBtoken(APIUserIdentity.UserName);
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        return InternalServerError();
        //    }
        //}

        [HttpPost]

        [Route("api/user/update/messagetoken")]
        [ResponseType(typeof(AddUpdateDelete))]

        public async Task<IHttpActionResult> UpdateFBtoken(FbToken data)
        {
            try
            {
                var result = await notificationService.UpdateFbMessageToken(APIUserIdentity.UserName, data.message_token);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

    }
}
