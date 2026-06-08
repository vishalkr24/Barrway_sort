using Barrway.DTO.Common;
using Barrway.DTO.BusinessModels;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Barrway.DTO.AuthViewModel;
using FormGeneratorDTOs.DTOs;

namespace Barrway.Service.IRepository
{
    public interface IBusinessUserService
    {
        Task<AddUpdateDelete> GetBarrwayAdminAccount();

        #region Business Webiste
        Task<AddUpdateDelete> AddBusinessAssignedUser(BusinessAssignedUsersModel model);
        Task<AddUpdateDelete> UpdateAdmin(string NewSuperUserId, string oldSuperUserId, string BusinessAccountId);
        Task<AddUpdateDelete> UpdateAssignedCompany(UserAssignedCompanyModel data, string UserId);
        Task<AddUpdateDelete> DeleteAdmin(string Id);
        Task<AddUpdateDelete> GetSingleBusinessWebsite(string UserId, string CompanyCode, bool IsCompanyId = false);
        Task<AddUpdateDelete> GetAllAssignedBusinessList(string UserId);
        Task<AddUpdateDelete> GetSuperAssignedBusinessList(string UserId);
        Task<AddUpdateDelete> SendEmailInvite(BusinessUserInvitationModel inviteModel, IDictionary<string, object> userDetails);
        Task<AddUpdateDelete> ValidateInvitationTokenAndUser(string Token, string UserId);
        Task<AddUpdateDelete> UpdateInvitationStatus(string Token, string status, string UserId);
        Task<AddUpdateDelete> GetAllRecentInvites(GenerateDynamicFormData data, string UserId);

        #endregion


        #region Photo Album

        Task<AddUpdateDelete> GetCompanyPhotoAlbumByCompanyId(string CompanyId, bool checkVisibility = false);
        Task<AddUpdateDelete> AddCompanyPhotoAlbum(CompanyPhotoAlbumModel model);

        Task<AddUpdateDelete> GetSingleCompanyPhotoAlbum(string Id);
        Task<AddUpdateDelete> DeleteSingleCompanyPhotoAlbum(string Id);
        #endregion


        #region Business Company
        Task<AddUpdateDelete> GetSingleCompanyById(string Id);
        Task<AddUpdateDelete> UpdateUserCustomerId(string Username, string CustomerId);
        Task<AddUpdateDelete> GetAllCompaniesByUserId(string UserId);
        Task<AddUpdateDelete> GetAllActiveCompanies();
        Task<AddUpdateDelete> GetEnrollUserListPerCalendar(string CalendarCode);
        Task<AddUpdateDelete> GetAllCompaniesMasterByUserId(GenerateDynamicFormData data, string UserId);
        Task<AddUpdateDelete> GetAllBusinessAssignedUsers(GenerateDynamicFormData data, string CompanyId);
        Task<AddUpdateDelete> GetSingleBusinessUserMaster(GenerateDynamicFormData data, string UserId);
        Task<AddUpdateDelete> AddCompany(BusinessCompanyModel model, string UserName, string UserId, bool IsDefault = false);
        Task<AddUpdateDelete> SaveCompanyAccountDetails(CompanyAccountDetailsModel model, string UserName);
        Task<AddUpdateDelete> UpdateCompanyService(BusinessCompanyModel model);
        Task<AddUpdateDelete> UpdateTemplatePalette(BusinessCompanyModel model);

        Task<AddUpdateDelete> GetSingleCompanyByCompanyCode(string CompanyCode);
        Task<AddUpdateDelete> GetDefaultCompanyByUserId(string UserId);
        Task<AddUpdateDelete> GetCompanyAccountDetailsByCompanyCode(string CompanyCode, string Username);
        Task<AddUpdateDelete> UpdateBusinessCompanyProfileStatusByUserId(string userId, bool isActive);
        Task<AddUpdateDelete> getCompanyDashboardData(string CompanyCode, string UserId);
        Task<AddUpdateDelete> getAllAssignedCompanies(string UserId);
        Task<AddUpdateDelete> getCompanyCalendarDashboardData(string CompanyCode, string CalendarCode);
        #endregion


        #region Business Calendar

        Task<AddUpdateDelete> AddCalendar(BusinessCalendarModel model, string UserId);


        Task<AddUpdateDelete> GetAllCalendarTemplatesByCategory(string CalendarCategoryId);

        Task<AddUpdateDelete> GetSingleCalendarById(string Id);
        Task<AddUpdateDelete> UpdateCalendarType(string CalendarCode, string CalendarType);

        Task<AddUpdateDelete> PublishCalendar(string CalendarCode, string UserId);
        Task<AddUpdateDelete> DeleteCalendar(string CalendarCode);
        Task<AddUpdateDelete> UpdateStaffServiceMapping(List<StaffServiceMappingModel> model);
        Task<AddUpdateDelete> GetStaffServiceMappingData(string CalendarCode);
        Task<AddUpdateDelete> GetCompanyCalendarByCompanyId(string CompanyId);
        Task<AddUpdateDelete> GetMarcketPlaceCompanyCalendarByCompanyId(string CompanyId);
        Task<AddUpdateDelete> GetCompanyCalendars(GenerateDynamicFormData data, string CompanyId);
        Task<AddUpdateDelete> GetCompanyCalendarTemplates(GenerateDynamicFormData data, string CompanyCode);

        Task<AddUpdateDelete> GetCalendarUpcomingBookings(GenerateDynamicFormData data, string CompanyCode, string CalendarCode);
        Task<AddUpdateDelete> GetSchedule(string ScheduleId, string UserId);
        Task<AddUpdateDelete> GetSchedule(string CompanyCode, string CalendarCode, string UserId);
        Task<AddUpdateDelete> GetCourseEvents(string ServiceId, string userName);

        Task<AddUpdateDelete> AddSchedularForm(SchedularFormModel model, string formGroupKey, string UserId);

        Task<AddUpdateDelete> DeleteSchedule(int ScheduleId, bool deleteForm);

        Task<AddUpdateDelete> AddQueueSession(List<QueueMasterModel> queues, List<SessionMasterModel> sessions, string ScheduleId);
        Task<AddUpdateDelete> UpdateQueueDetails(List<QueueMasterModel> queues);

        Task<AddUpdateDelete> UpdateSessionDetails(List<SessionMasterModel> sessions);

        Task<AddUpdateDelete> GetQueueAndSession(string CompanyCode, string CalendarCode);

        Task<AddUpdateDelete> CheckOverlapingSlots(SchedularFormModel model);
        Task<AddUpdateDelete> CheckRoomRentalOverlapingSlots(SchedularFormModel model);


        Task<AddUpdateDelete> AddCalendarEventSlot(CalendarFormModel model, string formGroupKey);

        Task<AddUpdateDelete> AddCalendarReference(CalendarReferenceModel model);

        Task<AddUpdateDelete> UpdateTransactionAttendance(string TransactionId, bool IsPresent = false);

        Task<AddUpdateDelete> UpdateTransactionAttendance(List<BulkAttendanceModel> BulkAttendance, string userId);
        #endregion



        #region Company Suscription

        Task<AddUpdateDelete> GetAllSubscriptionPlansForBusiness(string Username);

        Task<AddUpdateDelete> GetSubscriptionDashboardData(string Username, string CompanyId);

        Task<AddUpdateDelete> GetCompanyPaymentHistory(GenerateDynamicFormData data, string Username, DateTime? StartDate, DateTime? EndDate);
        Task<AddUpdateDelete> GetCompanyPaymentHistoryByOrderId(string OrderId);

        //Task<AddUpdateDelete> GetCompanyFreeSubscriptionDetails(string CompanyId);

        Task<AddUpdateDelete> GetFreeCompanyPackage();

        Task<AddUpdateDelete> GetCompanySuperUserByCompanyCode(string CompanyCode);

        Task<AddUpdateDelete> GetUserActiveSubscriptionDetails(string Username);

        Task<AddUpdateDelete> GetCompanyActiveSubscriptionDetails(string CompanyCode, string UserId, bool IsCompanyId = false);

        Task<AddUpdateDelete> GetSessionsForThisMonth(string CompanyCode, string CalendarCode);

        Task<AddUpdateDelete> GetSessionsForAllSubscriptionMonth(string CompanyCode, string CalendarCode);

        Task<AddUpdateDelete> CheckSessionValidationForSchedular(SchedularFormModel model, bool chopIntoSessions = false);

        Task<AddUpdateDelete> GetSessionsForThisMonthCalendarWise(string CompanyCode);

        Task<AddUpdateDelete> GetBookingsForThisMonth(string CompanyCode, string SlotId);

        Task<AddUpdateDelete> CheckValidationsForSubscription(string packageId, string Username, string UserId);
        
        Task<AddUpdateDelete> GetPackageChangeType(string packageId, string Username);

        Task<AddUpdateDelete> GetSingleBusinessOrder(string OrderNo);
        Task<AddUpdateDelete> GetSingleBusinessOrderBySubscriptionId(string SubscriptionId);

        Task<AddUpdateDelete> GetCompleteBusinessOrderPerUser(string Username);

        Task<AddUpdateDelete> GetUserActiveOrder(string Username);

        Task<AddUpdateDelete> GetUserActiveOrderBySubscriptionId(string SubscriptionId);

        Task<AddUpdateDelete> GetSinglePromotionCode(string PromotionCode);

        Task<AddUpdateDelete> CreateWebhookLog(string WebhookId, string Status);

        Task<AddUpdateDelete> UpdateWebhookStatus(string WebhookId, string Status);

        Task<AddUpdateDelete> CheckPromotionCodeByUsername(string Id, string Username);

        Task<AddUpdateDelete> ValidatePromotionCode(string PromotionCode, string Username, string OrderNo);

        Task<AddUpdateDelete> UpdateUserPaymentMethod(string Username, string PaymentMethodId);

        Task<AddUpdateDelete> UpdatePayPalPaymentMethod(string Username, string PaymentMethodId);

        #endregion


        Task<AddUpdateDelete> GetCalendarDetails(string calendarCode, string UserId = null);

        Task<AddUpdateDelete> GetServiceList(string calendarCode, string CompanyCode);

        bool CheckCmpanyUrlExists(string PageName, string CompanyCode);

        Task<AddUpdateDelete> GetCompanyCodeByPageUrl(string PageUrl);

        Task<AddUpdateDelete> getCalendarUploadFiles(int eventId);
        Task<AddUpdateDelete> updateCalendarUploadFiles(int eventId, string downloadable_attachment, string download_file_list);
        Task<AddUpdateDelete> updateCalendarOtherField(int eventId, Dictionary<string, object> data);
        Task<AddUpdateDelete> updateSchedularCalendarOtherField(int schedularId, SchedularFormModel schedularForm);


        Task<AddUpdateDelete> GetFeaturedBlogs();
        Task<AddUpdateDelete> GetBlogs();
        //Task<AddUpdateDelete> GetBlogsTags();
        Task<Resultdata> GetAllBlogsTags();
        Task<AddUpdateDelete> GetBlogbyId(string Id);
        Task<AddUpdateDelete> GetEnrollUserDetails(int eventId, string userName);
        Task<AddUpdateDelete> updateAssesstmentUploadFiles(int transactionId, string downloadable_attachment, string download_file_list);

        Task<AddUpdateDelete> GetCalanderSubCategoryNameList(string CompanyCode);
        Task<AddUpdateDelete> GetCalanderCategoryNameList(string CompanyCode);

        Task<AddUpdateDelete> GetCompanyServiceList(string CompanyCode);
        Task<bool> CheckAddtionalFormUserEntry(int formId, int createdId, string companyCode);

        Task<bool> IsDuplicateCompanyNameEnglish(string companyName);
        Task<bool> IsDuplicateCompanyNameChines(string companyName);

        Task<AddUpdateDelete> UnpublishCompay(BusinessCompanyModel model);

        Task<AddUpdateDelete> DraftCalander(string Id);
        Task<AddUpdateDelete> PublishCalander(string Id);


        #region chat & Messaging

        Task<AddUpdateDelete> CreateInbox(InboxModel model);

        Task<AddUpdateDelete> GetInboxList(string CompanyCode);

        #endregion

        Task<AddUpdateDelete> GetCompanyPackages(string Id);

        Task<List<IDictionary<string, object>>> SplitResourceValues(List<IDictionary<string, object>> result);

    }
}
