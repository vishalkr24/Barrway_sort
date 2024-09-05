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
       
        private readonly INotificationService NotificationService;

        public NotificationController(INotificationService NotificationService)
        {
            this.NotificationService = NotificationService;
        }

        [HttpGet]
        [Route("api/user/GetFBtoken")]       
        public async Task<IHttpActionResult> GetFBtoken()
        {
            try
            {
                var result = await NotificationService.GetuserFBtoken(APIUserIdentity.UserName);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpPost]
        [Route("api/user/updateFBToken/{FBTocken}")]
        public async Task<IHttpActionResult> UpdateFBtoken(FbToken data)
        {
            try
            {
                var result = await NotificationService.UpdateFBtoken(APIUserIdentity.UserName, data.FB_TOKEN);
               
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

    }
}
