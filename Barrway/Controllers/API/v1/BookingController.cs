using Barrway.DTO.APIModels.Booking;
using Barrway.DTO.APIModels.Calendar;
using Barrway.DTO.APIModels.Dashboard;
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
    public class BookingController : ApiController
    {
        private readonly IMobileAPIService mobileAPIService;

        public BookingController(IMobileAPIService mobileAPIService)
        {
            this.mobileAPIService = mobileAPIService;
        }

        [HttpPost]
        [Route("api/user/upcommingbooking")]
        [ResponseType(typeof(List<ModifiedMyBooking>))]
        public async Task<IHttpActionResult> UpcommingBooking(MyBookingApiModel model)
        {
            try
            {
                var result = await mobileAPIService.GetMyBookings(model, APIUserIdentity.UserEmail, "1");
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpPost]
        [Route("api/user/bookinggdetails")]
        [ResponseType(typeof(ModifiedMyBooking))]
        public async Task<IHttpActionResult> BookinggDetails(string EventId)
        {
            try
            {
                var result = await mobileAPIService.GetMyBookingsDetails(APIUserIdentity.UserEmail, EventId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }


        [HttpPost]
        [Route("api/user/cancelbooking/{slot}")]
        public async Task<IHttpActionResult> CancelBooking(string slot)
        {
            try
            {
                var result = await mobileAPIService.CancelBooking(slot, APIUserIdentity.UserName); //APIUserIdentity.UserID
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }


        [HttpPost]
        [Route("api/user/slot/review")]
        public async Task<IHttpActionResult> SessionReview(Session_ReviewViewModel model)
        {
            try
            {
                SessionReview data = new SessionReview();
                data.CALENDAR_CODE = model.CALENDAR_CODE;
                data.EVENT_ID = model.EVENT_ID;
                data.COMPANY_CODE = model.COMPANY_CODE;
                data.REVIEW_SCORE = model.REVIEW_SCORE;
                data.REVIEW_COMMENT = model.REVIEW_COMMENT;
                data.USER_ID = APIUserIdentity.UserName;
                var result = await mobileAPIService.SessionReview(data);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpPost]
        [Route("api/user/pastbooking")]
        [ResponseType(typeof(List<ModifiedMyBooking>))]
        public async Task<IHttpActionResult> PastBooking(MyBookingApiModel model)
        {
            try
            {
                var result = await mobileAPIService.GetMyBookings(model, APIUserIdentity.UserEmail, "2");
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpPost]
        [Route("api/user/paymenthistory")]
        [ResponseType(typeof(List<PaymentHistoryApiModel>))]
        public async Task<IHttpActionResult> PaymentHistory(PaymentHistorySearchApiModel data)
        {
            try
            {
                var result = await mobileAPIService.PaymentHistory(data, APIUserIdentity.UserName);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }


        [HttpGet]
        [Route("api/user/paymentcompanylist")]
        [ResponseType(typeof(List<MyFavouriteCompany>))]
        public async Task<IHttpActionResult> PaymentCompanyList()
        {
            try
            {
                var result = await mobileAPIService.GetPaymentCompanyList(APIUserIdentity.UserName);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpGet]
        [Route("api/user/paymentyearlist")]
        [ResponseType(typeof(List<MyFavouriteCompany>))]
        public async Task<IHttpActionResult> PaymentYearList()
        {
            try
            {
                var result = await mobileAPIService.GetPaymentYearList(APIUserIdentity.UserName);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpPost]
        [Route("api/user/markattendance")]
        public async Task<IHttpActionResult> MarkAttendance(string EventId)
        {
            try
            {
                var result = await mobileAPIService.MarkPresent(EventId, APIUserIdentity.UserName);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        [HttpPost]
        [Route("api/user/getcurrentpackagedetails")]
        public async Task<IHttpActionResult> GetCurrentPackageDetails(CalendarPackageCheckRequestModel model)
        {
            try
            {
                var result = await mobileAPIService.GetCurrentPackageDetails(APIUserIdentity.UserName, model.CompanyCode, model.CalendarCode, model.ServiceId, new CommonTimeObject() { start = model.start, end = model.end });
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        #region course booking

        [HttpPost]
        [Route("api/user/enrollcourse")]
        public async Task<IHttpActionResult> EnrollCourse(CourseRequestModel model)
        {
            try
            {
                var result = await mobileAPIService.EnrollCourse(new CalendarEnrollModel()
                {
                    ACTIVITY_NAME = "",
                    RESOURCE_NAME = "",
                    USER_EMAIL = APIUserIdentity.UserEmail,
                    FormGroupKey = Guid.NewGuid().ToString(),
                    USER_ID = APIUserIdentity.UserName,
                    participant = new CalendarParticipantModel()
                    {
                        DESCRIPTION = ""
                    },
                    transaction = new TransactionMasterModel()
                    {
                        TRAN_USER_ID = APIUserIdentity.UserName,
                        SLOT = "",
                        RESOURCE = "",
                        ACTIVITY = model.SERVICE_ID,
                        STUDENT = "",
                        REMARKS = "",
                        FEES = "",
                        ATTENDANCE = "NOT-MARKED",
                        COMPANY_CODE = model.COMPANY_CODE,
                        CALENDAR_CODE = model.CALENDAR_CODE
                    }
                }, false);

                return Ok(result);

            }
            catch (Exception ex)
            {
                return InternalServerError();
            }
        }

        #endregion

        #region slot booking

        [Route("api/user/enrollevent")]
        [HttpPost]
        public async Task<IHttpActionResult> EnrollPublicUserForCalendar(CalendarEnrollRequestModel model)
        {
            try
            {
                var result = await mobileAPIService.EnrollPublicUserForCalendar(new CalendarEnrollModel()
                {
                    ACTIVITY_NAME = "",
                    RESOURCE_NAME = "",
                    USER_EMAIL = APIUserIdentity.UserEmail,
                    FormGroupKey = model.FormGroupKey,
                    USER_ID = APIUserIdentity.UserName,
                    participant = new CalendarParticipantModel()
                    {
                        DESCRIPTION = ""
                    },
                    transaction = new TransactionMasterModel()
                    {
                        TRAN_USER_ID = UserIdentity.UserName,
                        SLOT = model.SLOT_ID,
                        RESOURCE = model.RESOURCE_ID,
                        ACTIVITY = model.ACTIVITY_ID,
                        STUDENT = "",
                        REMARKS = "",
                        FEES = "",
                        ATTENDANCE = "NOT-MARKED",
                        COMPANY_CODE = model.COMPANY_CODE,
                        CALENDAR_CODE = model.CALENDAR_CODE
                    }
                }, false);

                if (result.Status)
                {
                    // send email to user
                    //var resultEmail = await masterService.SendCalendarFile(UserIdentity.UserEmail, result.Data?.ToString());
                }

                return Ok(result);

            }
            catch (Exception ex)
            {
                return InternalServerError();
                //return Json(new AddUpdateDelete() { Status = false, Message = "Failed" }, JsonRequestBehavior.AllowGet);
            }
        }
        #endregion

    }
}
