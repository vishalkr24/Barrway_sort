using Barrway.DTO.APIModels.Calendar;
using Barrway.DTO.APIModels.SearchAPI;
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
    public class EventCalanderController : ApiController
    {
        private readonly IMobileAPIService mobileAPIService;

        public EventCalanderController(IMobileAPIService mobileAPIService)
        {
            this.mobileAPIService = mobileAPIService;
        }


        [AllowAnonymous]
        [Route("api/calendar/calanderdetails")]
        [HttpPost]
        [ResponseType(typeof(List<IDictionary<string, object>>))]
        public async Task<IHttpActionResult> CalanderDetails(FavoriteCalendarViewModel model)
        {
            try
            {

                return Ok(await mobileAPIService.GetcalanderDetails(model));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [AllowAnonymous]
        [Route("api/calendar/calanderevents")]
        [HttpPost]
        [ResponseType(typeof(List<IDictionary<string, object>>))]
        public async Task<IHttpActionResult> GetCalanderEvents(CalendarEventsViewModel model)
        {
            try
            {
                CalendarEvents data = new CalendarEvents();
                data.CALENDAR_CODE = data.CALENDAR_CODE;
                data.COMPANY_CODE = data.COMPANY_CODE;
                data.start = DateTime.Parse(model.start); 
                data.end = DateTime.Parse(model.end);
                return Ok(await mobileAPIService.GetCalnderEvents(data));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [Route("api/event/geteventdetails")]
        [HttpPost]
        [ResponseType(typeof(EventDetails))]
        public async Task<IHttpActionResult> GetEventDetails(string EventId)
        {
            try
            {
                return Ok(await mobileAPIService.GetSingleEventDetails(EventId));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }
    }
}
