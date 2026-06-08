using Barrway.DTO.APIModels.Booking;
using Barrway.DTO.APIModels.Calendar;
using Barrway.DTO.APIModels.Dashboard;
using Barrway.DTO.APIModels.ChatModels;
using Barrway.DTO.APIModels.SearchAPI;
using Barrway.DTO.Common;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Service.Repository;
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
    public class ChatController : ApiController
    {
        private readonly IMobileAPIService mobileAPIService;

        public ChatController(IMobileAPIService mobileAPIService)
        {
            this.mobileAPIService = mobileAPIService;
        }

        //[HttpPost]
        //[Route("api/chat/updateinbox")]
        //[ResponseType(typeof(AddUpdateDelete))]
        //public async Task<IHttpActionResult> UpdateInbox(InboxModel model)
        //{
        //    try
        //    {
        //        var result = await mobileAPIService.CreateInbox(model);
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        return InternalServerError();
        //    }
        //}

        //[HttpPost]
        //[Route("api/chat/getinboxlist")]
        //[ResponseType(typeof(List<InboxViewModel>))]
        //public async Task<IHttpActionResult> GetInbox()
        //{
        //    try
        //    {
        //        var result = await mobileAPIService.GetInboxList(APIUserIdentity.UserName);
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        return InternalServerError();
        //    }
        //}

    }
}
