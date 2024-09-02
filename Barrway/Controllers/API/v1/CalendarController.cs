using Barrway.DTO.APIModels.Calendar;
using Barrway.DTO.APIModels.SearchAPI;
using Barrway.DTO.Common;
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
    public class CalendarController : ApiController
    {
        private readonly IMobileAPIService mobileAPIService;

        public CalendarController(IMobileAPIService mobileAPIService)
        {
            this.mobileAPIService = mobileAPIService;
        }

        [Route("api/calendar/events")]
        [HttpPost]
        [ResponseType(typeof(List<IDictionary<string, object>>))]
        public async Task<IHttpActionResult> GetEvents(CalendarRequestModel model)
        {
            try
            {
                return Ok(await mobileAPIService.GetEvents(model, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [Route("api/calendar/myevents")]
        [HttpPost]
        [ResponseType(typeof(List<IDictionary<string, object>>))]
        public async Task<IHttpActionResult> Userevents(UserEventsViewmodel model)
        {
            try
            {

                return Ok(await mobileAPIService.GetUserEvents(model,APIUserIdentity.UserEmail));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [Route("api/calendar/getfilters")]
        [HttpPost]
        public async Task<IHttpActionResult> GetCalendarFilters(string CompanyCode, string CalendarCode = null)
        {
            try
            {
                return Ok(await mobileAPIService.GetCalendarFilters(CompanyCode, CalendarCode));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [Route("api/calendar/getcalendarlist")]
        [HttpPost]
        public async Task<IHttpActionResult> getCalendarList(string CompanyCode)
        {
            try
            {
                return Ok(await mobileAPIService.getCalendarList(CompanyCode));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [Route("api/calendar/myfavorite/companys")]
        [HttpGet]
        [ResponseType(typeof(List<MyFavouriteCompany>))]
        public async Task<IHttpActionResult> MyfavoriteCompanysList()
        {
            try
            {
                return Ok(await mobileAPIService.GetMyfavoriteCompanyList(APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }



        [Route("api/calendar/myfavorite/addtofavoritecalanders")]
        [HttpPost]
        [ResponseType(typeof(AddUpdateDeleteAPI))]
        public async Task<IHttpActionResult> AddtoFavoriteCalanders(FavoriteCalendarViewModel data)
        {
            try
            {               

                return Ok(await mobileAPIService.AddToFavoriteCalendar(data, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }


        [Route("api/calendar/myfavorite/removefavoritecalendar")]
        [HttpPost]
        [ResponseType(typeof(AddUpdateDeleteAPI))]
        public async Task<IHttpActionResult> RemoveFavoriteCalendar(FavoriteCalendarViewModel data)
        {
            try
            {

                return Ok(await mobileAPIService.RemoveFavoriteCalendar(data, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }



        [Route("api/calendar/getcalendardetails")]
        [HttpPost]
        [ResponseType(typeof(FavouriteCalendarDetails))]
        public async Task<IHttpActionResult> GetCalendarDetails(FavoriteCalendarViewModel data)
        {
            try
            {

                return Ok(await mobileAPIService.CalendarDtails(data, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }



        [Route("api/calendar/myfavorite/calendars")]
        [HttpPost]
        [ResponseType(typeof(List<FavouriteCalendar>))]
        public async Task<IHttpActionResult> MyFavoriteCalanders(FavouriteClanderData data)
        {
            try
            {
                return Ok(await mobileAPIService.GetMyFavoriteCalendars(data, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }


        [Route("api/calendar/mywallet/companys")]
        [HttpGet]
        [ResponseType(typeof(List<MyWalletCalander>))]
        public async Task<IHttpActionResult> GetMyWalletCompanyList()
        {
            try
            {
                return Ok(await mobileAPIService.GetMyWalletCompanyList(APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }


        [Route("api/calendar/mywallet/calanders")]
        [HttpPost]
        [ResponseType(typeof(List<MyWalletCalander>))]
        public async Task<IHttpActionResult> GetMyWalletCalendars(MyWalletClanderApiModel data)
        {
            try
            {
                return Ok(await mobileAPIService.GetMyWalletCalendars(data, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }



        [Route("api/event/geteventdetails/{EventId}")]
        [HttpPost]
        [ResponseType(typeof(EventDetails))]
        public async Task<IHttpActionResult> GetEventDetails(string EventId)
        {
            try
            {
                return Ok(await mobileAPIService.GetSingleEventDetails(EventId, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [Route("api/event/getcourseevents")]
        [HttpPost]
        [ResponseType(typeof(CourseEventViewModel))]
        public async Task<IHttpActionResult> GetCourseEvents(CourseRequestModel model)
        {
            try
            {
                return Ok(await mobileAPIService.GetCourseEvents(model, APIUserIdentity.UserName));
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

    }
}
