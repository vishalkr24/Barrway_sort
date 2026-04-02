using Barrway.Service.IRepository;
using Barrway.DTO.BusinessModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json;
using System.Threading.Tasks;
using Barrway.DTO.Common;
using System.IO;
using Barrway.Security;
using FormGeneratorDTOs.DTOs;
using System.Text;
using System.Net.Http.Headers;
using System.Net.Http;
using Barrway.Utility.Common;
using Microsoft.AspNet.SignalR;
using Barrway.WebSocket;
using Microsoft.IdentityModel.Tokens;
using DocumentFormat.OpenXml.Office2010.Excel;

using Barrway.DTO.MarketplaceModels;
using Barrway.Resources;

using DocumentFormat.OpenXml.EMMA;
using Stripe;
using PayPal.Api;
using System.Windows;
using System.Reactive.Joins;
using Barrway.Configuration;
using Barrway.DTO.Paypal.Responses;
using System.Numerics;
using System.Configuration;


namespace Barrway.Controllers
{
    [BusinessAuthorize(Roles = "BUSINESS_USER,SUPERADMIN_USER,GENERAL_USER")]
    public class BusinessAdminController : BaseController
    {

        private readonly IBusinessUserService businessUserService;
        private readonly IGlobalMasterService globalMasterService;
        private readonly IPublicUserService publicUserService;
        private readonly IAuthService authService;
        private readonly IQueueService queueService;
        private HttpClient _client;

        public BusinessAdminController(IBusinessUserService businessUserService, IGlobalMasterService globalMasterService, IAuthService authService, IQueueService queueService, IPublicUserService publicUserService)
        {
            this.businessUserService = businessUserService;
            this.globalMasterService = globalMasterService;
            this.publicUserService = publicUserService;
            this.authService = authService;
            this.queueService = queueService;
        }

        #region View Methods
        // GET: Business
        public async Task<ActionResult> Index()
        {
            return View();
        }

        //private async Task<bool> CheckRoleTypeClaim()
        //{
        //    var result = await authService.CheckRoleTypeClaim(UserIdentity.UserEmail);
        //    if (result.Status)
        //    {
        //        var refine = result.Data as List<IDictionary<string, object>>;
        //        if (refine.Count > 0)
        //        {
        //            if (refine[0]["ROLE_TYPE"]?.ToString() != UserIdentity.UserRoleType)
        //            {
        //                var finalResult = UserIdentity.UpdateClaim("UserRoleType", refine[0]["ROLE_TYPE"]?.ToString());
        //            }
        //        }
        //    }
        //    return true;
        //}


        public async Task<ActionResult> Dashboard(string id)
        {
            try
            {
                //var claimResult = await CheckRoleTypeClaim();

                if (!string.IsNullOrEmpty(TempData["ErrorMessage"]?.ToString()))
                {
                    ViewBag.ErrorMessage = TempData["ErrorMessage"]?.ToString();
                }


                if (!string.IsNullOrEmpty(TempData["SuccessMessage"]?.ToString()))
                {
                    ViewBag.SuccessMessage = TempData["SuccessMessage"]?.ToString();
                }

                if (Session["FIRST_COMP_CREATE"]?.ToString() == "Y")
                {
                    var result = await ExecuteCompanyProfileDetails(new CompanyProfileViewModel()
                    {
                        COMPANY_NAME_ENGLISH = Session["COMPANY_NAME_ENGLISH"]?.ToString(),
                        COMPANY_NAME_CHINESE = Session["COMPANY_NAME_CHINESE"]?.ToString(),
                    }, true);

                    if (result.Status)
                    {
                        ViewBag.SuccessMessage = result.Message;
                        ViewBag.CompanyId = result.Data;
                    }
                    else
                    {
                        ViewBag.ErrorMessage = result.Message;
                    }

                    Session.Remove("FIRST_COMP_CREATE");
                    Session.Remove("COMPANY_NAME_ENGLISH");
                    Session.Remove("COMPANY_NAME_CHINESE");
                }

                //AddUpdateDelete userWebsite = await businessUserService.GetSingleBusinessWebsite(User.Identity.Name, id, true);

                //if (userWebsite.Status)
                //{
                //    string currentStep = userWebsite.Data["CURRENT_STEP"]?.ToString();

                //    if (currentStep == "REGISTRATION")
                //    {
                //        TempData["VERIFICATION"] = "Pending";
                //        TempData["VERIFICATION_EMAIL"] = User.Identity.Name.ToString();
                //        return RedirectToAction("EmailVerification", "Account");
                //    }
                //    else
                //    {
                //        return View();
                //    }
                //}
                //else
                //{
                //    // Business Website Entry not found

                //    if (UserIdentity.Role == "SUPERADMIN_USER")
                //    {
                //        return View();
                //    }

                //    Session.Clear();
                //    Session.RemoveAll();
                //    Session.Abandon();
                //    TempData.Clear();

                //    if (HttpContext != null)
                //    {
                //        HttpContext.Request.Cookies.Clear();
                //    }

                //    HttpContext.GetOwinContext().Authentication.SignOut();
                //    return RedirectToAction("BusinessLogin", "Account");
                //}

            }
            catch (Exception ex)
            {

            }


            return View();
        }

        public async Task<ActionResult> AccountInformation(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("Dashboard");
            }

            CompanyAccountDetailsModel accountDetailsViewModel = new CompanyAccountDetailsModel() { COMPANY_CODE = id };

            if (!string.IsNullOrEmpty(TempData["ErrorMessage"]?.ToString()))
            {
                ViewBag.ErrorMessage = TempData["ErrorMessage"]?.ToString();
            }


            if (!string.IsNullOrEmpty(TempData["SuccessMessage"]?.ToString()))
            {
                ViewBag.SuccessMessage = TempData["SuccessMessage"]?.ToString();
            }

            try
            {
                var assignedCompanies = await businessUserService.getAllAssignedCompanies(UserIdentity.UserID);

                if (assignedCompanies.Status)
                {
                    var assignedCompaniesData = assignedCompanies.Data as List<IDictionary<string, object>>;

                    if (!assignedCompaniesData.Any(x => x["COMPANY_CODE"]?.ToString() == id && x["ROLE_TYPE"]?.ToString() == "SUPERUSER"))
                    {
                        return RedirectToAction("Dashboard");
                    }
                }
                else
                {
                    return RedirectToAction("Dashboard");
                }

                var accountDetails = await businessUserService.GetCompanyAccountDetailsByCompanyCode(id, UserIdentity.UserName);

                if (accountDetails.Status)
                {
                    accountDetailsViewModel = JsonConvert.DeserializeObject<CompanyAccountDetailsModel>(JsonConvert.SerializeObject(accountDetails.Data));
                }
            }
            catch (Exception ex)
            {

            }

            return View(accountDetailsViewModel);
        }


        [HttpPost]
        public async Task<ActionResult> SaveCompanyAccountDetails(CompanyAccountDetailsModel model)
        {
            if (string.IsNullOrEmpty(model.COMPANY_CODE))
            {
                return RedirectToAction("Dashboard");
            }

            var assignedCompanies = await businessUserService.getAllAssignedCompanies(UserIdentity.UserID);

            if (assignedCompanies.Status)
            {
                var assignedCompaniesData = assignedCompanies.Data as List<IDictionary<string, object>>;

                if (!assignedCompaniesData.Any(x => x["COMPANY_CODE"]?.ToString() == model.COMPANY_CODE && x["ROLE_TYPE"]?.ToString() == "SUPERUSER"))
                {
                    return RedirectToAction("Dashboard");
                }
            }
            else
            {
                return RedirectToAction("Dashboard");
            }

            var saveDataResult = await businessUserService.SaveCompanyAccountDetails(model, UserIdentity.UserName);

            if (saveDataResult.Status)
            {
                TempData["SuccessMessage"] = saveDataResult.Message;
            }
            else
            {
                TempData["ErrorMessage"] = saveDataResult.Message;
            }


            return RedirectToAction("AccountInformation", "BusinessAdmin", new { id = model.COMPANY_CODE });
        }

        public async Task<ActionResult> QuickStartGuide(string id)
        {
            try
            {
                //var claimResult = await CheckRoleTypeClaim();

                if (!string.IsNullOrEmpty(TempData["ErrorMessage"]?.ToString()))
                {
                    ViewBag.ErrorMessage = TempData["ErrorMessage"]?.ToString();
                }


                if (!string.IsNullOrEmpty(TempData["SuccessMessage"]?.ToString()))
                {
                    ViewBag.SuccessMessage = TempData["SuccessMessage"]?.ToString();
                }

            }
            catch (Exception ex)
            {

            }


            return View();
        }


        public async Task<ActionResult> SetupCompanyProfile(bool IsNew = false)
        {
            ViewBag.IsNew = IsNew;
            if (IsNew)
            {
                return View(new CompanyProfileViewModel());
            }

            var company = await businessUserService.GetDefaultCompanyByUserId(UserIdentity.UserID.ToString());

            if (company.Status)
            {
                CompanyProfileViewModel model = new CompanyProfileViewModel()
                {
                    Id = ((int)company.Data["Id"]).ToString(),
                    COMPANY_NAME_CHINESE = company.Data["COMPANY_NAME_CHINESE"].ToString(),
                    COMPANY_NAME_ENGLISH = company.Data["COMPANY_NAME_ENGLISH"].ToString(),
                };

                return View(model);
            }
            else
            {
                return View();
            }


        }

        public async Task<ActionResult> Reports()
        {
            return View();
        }


        public async Task<ActionResult> CompanyPreview(string id)
        {
            try
            {

                string CompanyCode = id;
                var Compay = await businessUserService.GetCompanyCodeByPageUrl(id);
                if (Compay.Status == true)
                {
                    CompanyCode = Compay.Data["COMPANY_CODE"];
                }
                else
                {
                    return RedirectToAction("Error404", "Marketplace");
                }
                var companyData = await businessUserService.GetSingleCompanyByCompanyCode(CompanyCode);
                if (companyData.Data == null)
                {
                    return RedirectToAction("Index", "Marketplace");
                }

                var data = JsonConvert.SerializeObject(companyData.Data);

                MarketplaceCompanyModel companyModel = JsonConvert.DeserializeObject<MarketplaceCompanyModel>(data);
                if (companyModel.CREATED_USER_ID != UserIdentity.UserID)
                {
                    return RedirectToAction("Index", "Marketplace");
                }

                companyModel.PAGE_URL = id;

                var ClanderSubCategory = await businessUserService.GetCalanderSubCategoryNameList(CompanyCode);
                if (ClanderSubCategory.Data != null)
                {

                    companyModel.CALENDAR_SUB_CATEGORY_NAME_List = JsonConvert.DeserializeObject<List<CALENDAR_SUB_CATEGORY>>(JsonConvert.SerializeObject(ClanderSubCategory.Data));
                }


                var ClanderCategory = await businessUserService.GetCalanderCategoryNameList(CompanyCode);
                if (ClanderCategory.Data != null)
                {
                    companyModel.CALENDAR_CATEGORY_NAME_List = JsonConvert.DeserializeObject<List<CALENDAR_CATEGORY>>(JsonConvert.SerializeObject(ClanderCategory.Data));
                }



                if (!string.IsNullOrEmpty(companyModel.TAGS) && isJsonString(companyModel.TAGS))
                {
                    companyModel.TAGs = JsonConvert.DeserializeObject<List<TagsObject>>(companyModel.TAGS);
                }
                else if (!string.IsNullOrEmpty(companyModel.TAGS))
                {
                    companyModel.TAGs = new List<TagsObject>() { new TagsObject() { value = companyModel.TAGS } };
                }

                var userData = (await publicUserService.GetSinglePublicUserAccount(User.Identity.Name)).Data as IDictionary<string, object>;
                if (userData != null)
                {
                    ViewBag.ProfilePic = userData["PROFILE_PHOTO_PATH"]?.ToString();
                }

                ViewBag.Title = companyModel.COMPANY_NAME_ENGLISH;
                if (!string.IsNullOrEmpty(companyModel.IS_TEMPLATE))
                {
                    if (companyModel.IS_TEMPLATE == "Y")
                        return RedirectToAction("Error404", "Marketplace");
                }

                return View(companyModel);
            }
            catch (Exception ex)
            {
                return RedirectToAction("Error404", "Marketplace");
            }
        }

        private bool isJsonString(string json)
        {
            try
            {
                if (string.IsNullOrEmpty(json?.Trim()))
                {
                    return false;
                }
                var parse_json = JsonConvert.DeserializeObject<List<IDictionary<string, object>>>(json);
                return true;
            }
            catch (Exception ex)
            {

                return false;
            }

        }


        public async Task<ActionResult> SetupCompanyCalendar(string CompanyId = null, bool IsPartial = false, string CalendarCode = null)
        {
            try
            {
                BusinessCalendarViewModel calendarModel = new BusinessCalendarViewModel();
                ViewBag.IsPartial = IsPartial;

                if (string.IsNullOrEmpty(CalendarCode))
                {
                    if (string.IsNullOrEmpty(CompanyId) || CompanyId == "null")
                    {
                        // If Company Id is not passed
                        if (CompanyId == "null")
                        {
                            return RedirectToAction("Dashboard");
                        }

                        var company = await businessUserService.GetDefaultCompanyByUserId(UserIdentity.UserID.ToString());

                        if (company.Status)
                        {
                            calendarModel.COMPANY_CODE = company.Data["COMPANY_CODE"].ToString();
                        }

                    }
                    else
                    {
                        // If Company Id is passed
                        var company = await businessUserService.GetSingleCompanyById(CompanyId);

                        if (company.Status)
                        {
                            calendarModel.COMPANY_CODE = company.Data["COMPANY_CODE"].ToString();
                        }
                        else
                        {
                            // Company Id is passed but company is not found
                            return RedirectToAction("Dashboard");
                            // BLUNDER
                        }
                    }

                }
                else
                {
                    var data = await businessUserService.GetCalendarDetails(CalendarCode, UserIdentity.UserID);
                    if (data.Status)
                    {
                        if (TempData.ContainsKey("IsStep2"))
                        {
                            ViewBag.IsStep2 = TempData["IsStep2"];
                        }

                        BusinessCalendarModel calendarModel2 = new BusinessCalendarModel();
                        calendarModel2 = JsonConvert.DeserializeObject<BusinessCalendarModel>(JsonConvert.SerializeObject(data.Data));
                        calendarModel.CALENDAR_CATEGORY_ID = calendarModel2.CALENDAR_CATEGORY_ID;
                        calendarModel.CALENDAR_NAME = calendarModel2.CALENDAR_NAME;
                        calendarModel.CALENDAR_COMMON_CATEGORY_ID = calendarModel2.CALENDAR_COMMON_CATEGORY_ID;
                        calendarModel.CALENDAR_PHOTO_NAME = calendarModel2.CALENDAR_PHOTO_NAME;
                        calendarModel.CALENDAR_SUB_CATEGORY_ID = calendarModel2.CALENDAR_SUB_CATEGORY_ID;
                        calendarModel.CALENDAR_SUB_CATEGORY = calendarModel2.CALENDAR_SUB_CATEGORY_ID.Contains(",") ? calendarModel2.CALENDAR_SUB_CATEGORY_ID.Split(',').ToList() : new List<string>() { calendarModel2.CALENDAR_SUB_CATEGORY_ID };
                        calendarModel.CITY_ID = calendarModel2.CITY_ID;
                        calendarModel.COMPANY_CODE = calendarModel2.COMPANY_CODE;
                        calendarModel.CALENDAR_CODE = calendarModel2.CALENDAR_CODE;
                        calendarModel.COUNTRY_ID = calendarModel2.COUNTRY_ID;
                        calendarModel.DISPLAY_MIN_TIME = calendarModel2.DISPLAY_MIN_TIME;
                        calendarModel.DISPLAY_MAX_TIME = calendarModel2.DISPLAY_MAX_TIME;
                        calendarModel.DEFAULT_RESOURCE = calendarModel2.DEFAULT_RESOURCE;
                        calendarModel.DEFAULT_DATE = (!string.IsNullOrEmpty(calendarModel2.DEFAULT_DATE)) ? Convert.ToDateTime(calendarModel2.DEFAULT_DATE).ToString("MM/dd/yyyy") : null;
                        calendarModel.DISTRICT_ID = calendarModel2.DISTRICT_ID;
                        calendarModel.ADDITIONAL_FORM_ID = calendarModel2.ADDITIONAL_FORM_ID;
                        calendarModel.NEED_ADDITIONAL_FORM = calendarModel2.NEED_ADDITIONAL_FORM;
                        calendarModel.REQUIRED_CALENDAR_VIEWS = calendarModel2.REQUIRED_CALENDAR_VIEWS.Contains(",") ? calendarModel2.REQUIRED_CALENDAR_VIEWS.Split(',').ToList() : new List<string>() { calendarModel2.REQUIRED_CALENDAR_VIEWS };
                        calendarModel.DEFAULT_CALENDAR_VIEW = calendarModel2.DEFAULT_CALENDAR_VIEW;
                        calendarModel.Id = calendarModel2.Id;
                        calendarModel.IS_VISIBLE = calendarModel2.IS_VISIBLE;
                        calendarModel.SLOT_DURATION_IN_MINS = calendarModel2.SLOT_DURATION_IN_MINS;
                        calendarModel.TAGS = calendarModel2.TAGS.Split(',').ToList();
                        calendarModel.INTERVAL_TIME = calendarModel2.INTERVAL_TIME;
                        calendarModel.CALENDAR_Image = calendarModel2.CALENDAR_PHOTO_PATH.Replace("~", "");

                        calendarModel.BOOKING_DEADLINE = (!string.IsNullOrEmpty(calendarModel2.BOOKING_DEADLINE)) ? Convert.ToDouble(calendarModel2.BOOKING_DEADLINE).ToString("N0") : "0";
                    }
                    else
                    {
                        return RedirectToAction("CalendarMaster");
                    }

                }

                return View(calendarModel);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Some Error Occured";
                return View();
            }

        }

        public async Task<ActionResult> SetupCalendarEvent(string CompanyId = null, string CalendarCode = null, int Step = 3)
        {
            try
            {
                ViewBag.IsPartial = false;
                if (TempData.ContainsKey("SuccessMessage"))
                {
                    ViewBag.SuccessMessage = TempData["SuccessMessage"];
                }

                if (TempData.ContainsKey("ErrorMessage"))
                {
                    ViewBag.ErrorMessage = TempData["ErrorMessage"];
                }

                if (TempData.ContainsKey("ReturnUrl"))
                {
                    ViewBag.ReturnUrl = TempData["ReturnUrl"];
                }

                if (string.IsNullOrEmpty(CompanyId) && string.IsNullOrEmpty(CalendarCode))
                {
                    return RedirectToAction("Dashboard");
                }

                BusinessCalendarViewModel calendarModel = new BusinessCalendarViewModel();

                if (string.IsNullOrEmpty(CalendarCode))
                {
                    return RedirectToAction("Dashboard");
                }
                else
                {
                    var data = await businessUserService.GetCalendarDetails(CalendarCode, UserIdentity.UserID);
                    if (data.Status)
                    {
                        BusinessCalendarModel calendarModel2 = new BusinessCalendarModel();
                        calendarModel2 = JsonConvert.DeserializeObject<BusinessCalendarModel>(JsonConvert.SerializeObject(data.Data));
                        calendarModel.CALENDAR_CATEGORY_ID = calendarModel2.CALENDAR_CATEGORY_ID;
                        calendarModel.CALENDAR_COMMON_CATEGORY_ID = calendarModel2.CALENDAR_COMMON_CATEGORY_ID;
                        calendarModel.CALENDAR_NAME = calendarModel2.CALENDAR_NAME;
                        calendarModel.CALENDAR_PHOTO_NAME = calendarModel2.CALENDAR_PHOTO_NAME;
                        calendarModel.CALENDAR_SUB_CATEGORY_ID = calendarModel2.CALENDAR_SUB_CATEGORY_ID;
                        calendarModel.CITY_ID = calendarModel2.CITY_ID;
                        calendarModel.COMPANY_CODE = calendarModel2.COMPANY_CODE;
                        calendarModel.CALENDAR_CODE = calendarModel2.CALENDAR_CODE;
                        calendarModel.COUNTRY_ID = calendarModel2.COUNTRY_ID;
                        calendarModel.DISTRICT_ID = calendarModel2.DISTRICT_ID;
                        calendarModel.Id = calendarModel2.Id;
                        calendarModel.IS_VISIBLE = calendarModel2.IS_VISIBLE;
                        calendarModel.SLOT_DURATION_IN_MINS = calendarModel2.SLOT_DURATION_IN_MINS;
                        calendarModel.TAGS = calendarModel2.TAGS.Split(',').ToList();
                    }
                    else
                    {
                        return RedirectToAction("CalendarMaster");
                    }

                }

                return View(calendarModel);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Some Error Occured";
                return View();
            }

        }

        public async Task<ActionResult> ManageCompanyWebsite(string CompanyId, int PId = 1) // PID is page id 1 for company details, 2 for service, 3 for calendar package, 4 for photo album
        {
            AddUpdateDelete userWebsite = await businessUserService.GetSingleBusinessWebsite(User.Identity.Name, CompanyId, true);

            if (userWebsite.Status)
            {

                if (userWebsite.Data["COMPANY_PROFILE_STATUS"].ToString() == "Y" && userWebsite.Data["COMPANY_CALENDAR_STATUS"].ToString() == "Y")
                {

                    var company = await businessUserService.GetSingleCompanyById(CompanyId);
                    var photoAlbumData = await businessUserService.GetCompanyPhotoAlbumByCompanyId(CompanyId);
                    var Package = await businessUserService.GetCompanyPackages(CompanyId);
                    if (company.Status)
                    {
                        BusinessCompanyViewModel businessCompanyModel = new BusinessCompanyViewModel()
                        {
                            COMPANY_ADDRESS = company.Data["COMPANY_ADDRESS"].ToString(),
                            COMPANY_BANNER_NAME = company.Data["COMPANY_BANNER_NAME"].ToString(),

                            CITY_ID = company.Data["CITY_ID"].ToString(),
                            //COMPANY_CATEGORY_ID = company.Data["COMPANY_CATEGORY_ID"].ToString(),
                            COMPANY_CODE = company.Data["COMPANY_CODE"].ToString(),
                            COMPANY_DESCRIPTION = company.Data["COMPANY_DESCRIPTION"].ToString(),
                            COMPANY_LOGO_NAME = company.Data["COMPANY_LOGO_NAME"].ToString(),
                            TEMPLATE_ID = company.Data["TEMPLATE_ID"].ToString(),
                            PALETTE_ID = company.Data["PALETTE_ID"].ToString(),
                            COMPANY_NAME_CHINESE = company.Data["COMPANY_NAME_CHINESE"].ToString(),
                            COMPANY_NAME_ENGLISH = company.Data["COMPANY_NAME_ENGLISH"].ToString(),
                            COMPANY_PHONE = company.Data["COMPANY_PHONE"].ToString(),
                            COMPANY_SERVICE = company.Data["COMPANY_SERVICE"].ToString(),
                            //COMPANY_SUB_CATEGORY_ID = company.Data["COMPANY_SUB_CATEGORY_ID"].ToString(),
                            FACEBOOK_URL = company.Data["FACEBOOK_URL"].ToString(),
                            INSTAGRAM_URL = company.Data["INSTAGRAM_URL"].ToString(),
                            IS_DEFAULT = company.Data["IS_DEFAULT"].ToString(),
                            IS_SEARCHABLE_IN_MARKETPLACE = company.Data["IS_SEARCHABLE_IN_MARKETPLACE"].ToString(),
                            PAGE_URL = company.Data["PAGE_URL"].ToString(),
                            TAGS = company.Data["TAGS"].ToString(),
                            TOTAL_WEBSITE_VISITS = (float)Convert.ToDouble(company.Data["TOTAL_WEBSITE_VISITS"].ToString()),
                            WECHAT_URL = company.Data["WECHAT_URL"].ToString(),
                            COUNTRY_ID = company.Data["COUNTRY_ID"].ToString(),
                            DISTRICT_ID = company.Data["DISTRICT_ID"].ToString(),
                            COMPANY_POSTAL_CODE = company.Data["COMPANY_POSTAL_CODE"].ToString(),
                            Latitude = company.Data["Latitude"].ToString(),
                            Longitude = company.Data["Longitude"].ToString(),
                            Id = company.Data["Id"].ToString(),
                            TWITTER_URL = company.Data["TWITTER_URL"].ToString(),
                            photoAlbumList = new List<CompanyPhotoAlbumModel>(),
                            COMPANY_EMAIL = company.Data["COMPANY_EMAIL"]?.ToString() ?? ""

                        };


                        if (photoAlbumData.Status)
                        {
                            List<CompanyPhotoAlbumModel> photoAlbums = new List<CompanyPhotoAlbumModel>();

                            foreach (var item in photoAlbumData.Data)
                            {
                                CompanyPhotoAlbumModel photoAlbum = new CompanyPhotoAlbumModel();
                                photoAlbum.Id = item["Id"].ToString();
                                photoAlbum.COMPANY_ID = item["COMPANY_ID"].ToString();
                                photoAlbum.IS_VISIBLE = item["IS_VISIBLE"].ToString();
                                photoAlbum.ALBUM_PHOTO_NAME = item["ALBUM_PHOTO_NAME"].ToString();
                                photoAlbum.ALBUM_PHOTO_PATH = item["ALBUM_PHOTO_PATH"].ToString();
                                photoAlbums.Add(photoAlbum);
                            }

                            businessCompanyModel.photoAlbumList = photoAlbums;
                        }

                        if (Package.Status)
                        {
                            List<CompanyPackages> CPackage = new List<CompanyPackages>();

                            foreach (var item in Package.Data)
                            {
                                CompanyPackages Pack = new CompanyPackages();
                                Pack.Id = item["Id"].ToString();
                                Pack.CALENDAR_CODE = item["CALENDAR_CODE"].ToString();
                                Pack.CALENDAR_NAME = item["CALENDAR_NAME"].ToString();
                                Pack.COMPANY_CODE = item["COMPANY_CODE"].ToString();
                                Pack.PACKAGE_NAME = item["PACKAGE_NAME"].ToString();
                                Pack.PACKAGE_PRICE = item["PACKAGE_PRICE"].ToString();
                                Pack.PRICE_PER_SLOT = item["PRICE_PER_SLOT"].ToString();
                                Pack.PACKAGE_COIN = item["PACKAGE_COIN"].ToString();
                                Pack.PACKAGE_SEQUENCE = item["PACKAGE_SEQUENCE"].ToString();
                                Pack.PACKAGE_DESCRIPTION = item["PACKAGE_DESCRIPTION"].ToString();
                                Pack.IS_ACTIVE = item["IS_ACTIVE"].ToString();
                                Pack.CREDIT_EXPIRE_DATE = item["CREDIT_EXPIRE_DATE"].ToString();
                                Pack.VALIDITY_IN_MONTHS = item["VALIDITY_IN_MONTHS"].ToString();
                                CPackage.Add(Pack);
                            }

                            businessCompanyModel.CompanyPackage = CPackage;
                        }

                        ViewBag.PageId = PId;
                        if (TempData.Any(x => x.Key == "SuccessMessage"))
                        {
                            ViewBag.SuccessMessage = TempData["SuccessMessage"]?.ToString();
                        }

                        if (TempData.Any(x => x.Key == "ErrorMessage"))
                        {
                            ViewBag.ErrorMessage = TempData["ErrorMessage"]?.ToString();
                        }

                        if (TempData.Any(x => x.Key == "ReturnUrl"))
                        {
                            ViewBag.ReturnUrl = TempData["ReturnUrl"]?.ToString();
                        }

                        return View(businessCompanyModel);
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Company is not active!";
                        return RedirectToAction("Dashboard");
                    }


                }
                else
                {
                    return RedirectToAction("Dashboard");
                }
            }
            else
            {
                // Business Website Entry not found

                if (UserIdentity.Role == "SUPERADMIN_USER")
                {
                    return RedirectToAction("CompanyMaster");
                }

                Session.Clear();
                Session.RemoveAll();
                Session.Abandon();
                TempData.Clear();
                if (HttpContext != null)
                {
                    HttpContext.Request.Cookies.Clear();
                }

                HttpContext.GetOwinContext().Authentication.SignOut();
                return RedirectToAction("BusinessLogin", "Account");
            }
        }


        public async Task<ActionResult> CalendarMaster()
        {
            if (TempData.ContainsKey("SuccessMessage"))
            {
                ViewBag.SuccessMessage = TempData["SuccessMessage"]?.ToString();
            }

            if (TempData.ContainsKey("ErrorMessage"))
            {
                ViewBag.ErrorMessage = TempData["ErrorMessage"]?.ToString();
            }

            if (TempData.ContainsKey("ReturnUrl"))
            {
                ViewBag.ReturnUrl = TempData["ReturnUrl"]?.ToString();
            }

            return View();
        }

        public async Task<ActionResult> CompanyMaster()
        {
            return View();
        }

        public async Task<ActionResult> AdminMaster(string CompanyId = null)
        {
            if (string.IsNullOrEmpty(CompanyId))
            {
                return RedirectToAction("Dashboard");
            }

            var result = await businessUserService.GetAllCompaniesByUserId(UserIdentity.UserID);

            if (result.Status)
            {
                if (result.Data != null)
                {
                    List<IDictionary<string, object>> data = result.Data;

                    if (data.Count > 0)
                    {
                        if (data.Any(x => x["ROLE_TYPE"]?.ToString() == "SUPERUSER" && x["Id"]?.ToString() == CompanyId))
                        {
                            return View();
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "Access Denied!";
                            return RedirectToAction("Dashboard");
                        }
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Access Denied!";
                        return RedirectToAction("Dashboard");
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Access Denied!";
                    return RedirectToAction("Dashboard");
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Access Denied!";
                return RedirectToAction("Dashboard");
            }

        }

        public async Task<ActionResult> Notifications(string CompanyId = null)
        {
            if (string.IsNullOrEmpty(CompanyId))
            {
                return RedirectToAction("Dashboard");
            }

            var result = await businessUserService.GetAllCompaniesByUserId(UserIdentity.UserID);

            if (result.Status)
            {
                if (result.Data != null)
                {
                    List<IDictionary<string, object>> data = result.Data;

                    if (data.Count > 0)
                    {
                        if (data.Any(x => x["ROLE_TYPE"]?.ToString() == "SUPERUSER" && x["Id"]?.ToString() == CompanyId))
                        {
                            return View();
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "Access Denied!";
                            return RedirectToAction("Dashboard");
                        }
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Access Denied!";
                        return RedirectToAction("Dashboard");
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Access Denied!";
                    return RedirectToAction("Dashboard");
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Access Denied!";
                return RedirectToAction("Dashboard");
            }

        }

        public async Task<ActionResult> CalendarTemplateMaster()
        {
            return View();
        }

        public async Task<ActionResult> SubscriptionPlan()
        {
            if (TempData["ErrorMessage"] != null)
            {
                ViewBag.ErrorMessage = TempData["ErrorMessage"];
            }

            if (TempData["SuccessMessage"] != null)
            {
                ViewBag.SuccessMessage = TempData["SuccessMessage"];
            }

            if (TempData["ReturnUrl"] != null)
            {
                ViewBag.ReturnUrl = TempData["ReturnUrl"];
            }
            return View();
        }

        public async Task<ActionResult> PaymentHistory()
        {
            return View();
        }

        #endregion

        #region Data Methods

        public async Task<ActionResult> GetBusinessAccountWebsite(string UserId, string CompanyCode)
        {
            try
            {
                var userWebsite = await businessUserService.GetSingleBusinessWebsite(UserId, CompanyCode);

                if (userWebsite.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = userWebsite.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Website Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetSingleUserByUserId()
        {
            try
            {
                var user = await authService.GetUser(User.Identity.Name);

                return Json(new AddUpdateDelete() { Status = true, Data = user.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);

            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetSingleUserByCustomUserId(string UserId)
        {
            try
            {
                var user = await authService.GetUser(UserId);

                return Json(new AddUpdateDelete() { Status = true, Data = user.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);

            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetDefaultCompany()
        {
            try
            {
                var company = await businessUserService.GetDefaultCompanyByUserId(UserIdentity.UserID.ToString());

                if (company.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = company.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    // change the flag to 'N' (in case entry is deleted and flag is still yes)
                    var result = businessUserService.UpdateBusinessCompanyProfileStatusByUserId(User.Identity.Name.ToString(), false);

                    return Json(new AddUpdateDelete() { Status = false, Message = "Company Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetSingleCompanyByCompanyId(string CompanyId)
        {
            try
            {
                var company = await businessUserService.GetSingleCompanyById(CompanyId);

                if (company.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = company.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Company Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        [HttpPost]
        public async Task<ActionResult> GetCompanyPackages(string CompanyId)
        {
            try
            {
                var company = await businessUserService.GetCompanyPackages(CompanyId);

                if (company.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = company.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Package Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }







        public async Task<ActionResult> GetSingleCalendar(string CalendarCode)
        {
            try
            {
                var data = await businessUserService.GetCalendarDetails(CalendarCode, UserIdentity.UserID);

                if (data.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = data.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Calendar Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> UpdateTemplatePalette(BusinessCompanyModel model)
        {
            try
            {
                var data = await businessUserService.UpdateTemplatePalette(model);

                if (data.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = data.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Something went wong" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> UnpublishCompany(BusinessCompanyModel model)
        {
            try
            {
                var data = await businessUserService.UnpublishCompay(model);

                if (data.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = data.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Something went wong" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }


        public async Task<ActionResult> GetAllCompanies()
        {
            try
            {
                var company = await businessUserService.GetAllCompaniesByUserId(UserIdentity.UserID.ToString());

                if (company.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = company.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Company Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetAllAssignedBusinessList()
        {
            try
            {
                var company = await businessUserService.GetAllAssignedBusinessList(UserIdentity.UserID.ToString());

                if (company.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = company.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Company Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetSuperAssignedBusinessList()
        {
            try
            {
                var company = await businessUserService.GetSuperAssignedBusinessList(UserIdentity.UserID.ToString());

                if (company.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = company.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Company Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetAllCalendarTemplatesByCategory(string CalendarCategoryId)
        {
            try
            {
                var templates = (await businessUserService.GetAllCalendarTemplatesByCategory(CalendarCategoryId));

                if (templates.Status)
                {
                    var data = templates.Data as List<IDictionary<string, object>>;
                    return Json(new AddUpdateDelete() { Status = true, Data = data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Templates Not Found" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetAllCompaniesMaster(GenerateDynamicFormData data)
        {
            try
            {
                var transactionData = await businessUserService.GetAllCompaniesMasterByUserId(data, UserIdentity.UserID.ToString());
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetAllBusinessAssignedUsers(GenerateDynamicFormData data, string CompanyId = null)
        {
            try
            {
                var transactionData = await businessUserService.GetAllBusinessAssignedUsers(data, CompanyId);
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetAllRecentInvites(GenerateDynamicFormData data)
        {
            try
            {
                var transactionData = await businessUserService.GetAllRecentInvites(data, UserIdentity.UserID.ToString());
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetSingleBusinessUserMaster(GenerateDynamicFormData data)
        {
            try
            {
                var transactionData = await businessUserService.GetSingleBusinessUserMaster(data, User.Identity.Name.ToString());
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }


        [HttpPost]
        public async Task<ActionResult> SaveCompanyProfileDetails(CompanyProfileViewModel model, bool IsNew = false)
        {
            return Json(await ExecuteCompanyProfileDetails(model, IsNew), JsonRequestBehavior.AllowGet);
        }


        private async Task<AddUpdateDelete> ExecuteCompanyProfileDetails(CompanyProfileViewModel model, bool IsNew = false)
        {
            try
            {
                // 1 series error stay on same page
                // 2 series error redirect to subscription
                // 3 
                if (!ModelState.IsValid)
                {
                    //ViewBag.IsNew = IsNew;
                    return new AddUpdateDelete() { Status = false, Message =Resource.Please_complete_the_form, Code = 1000 }; 
                    //return View("SetupCompanyProfile", model);
                }
                if ((await businessUserService.IsDuplicateCompanyNameEnglish(model.COMPANY_NAME_ENGLISH)))
                {
                    //ViewBag.IsNew = IsNew;
                    //ModelState.AddModelError("COMPANY_NAME_ENGLISH", "Company name english is already exist!");
                    //return View("SetupCompanyProfile", model);
                    return new AddUpdateDelete() { Status = false, Message = Resource.Company_name_english_is_already_exist, Code = 1001 }; 
                }
                if ((await businessUserService.IsDuplicateCompanyNameChines(model.COMPANY_NAME_CHINESE)) && !string.IsNullOrEmpty(model.COMPANY_NAME_CHINESE))
                {
                    //ViewBag.IsNew = IsNew;
                    //ModelState.AddModelError("COMPANY_NAME_CHINESE", "Company name chines is already exist!");
                    //return View("SetupCompanyProfile", model);
                    return new AddUpdateDelete() { Status = false, Message = Resource.Company_name_chinese_is_already_exist, Code = 1002 }; //
                }


                var _checkValidationResult = await businessUserService.GetUserActiveSubscriptionDetails(UserIdentity.UserName);

                if (!_checkValidationResult.Status)
                {
                    _checkValidationResult.Code = 2001;

                    if (_checkValidationResult.Data == null)
                    {
                        Session["FIRST_COMP_CREATE"] = "Y";
                        Session["COMPANY_NAME_ENGLISH"] = model.COMPANY_NAME_ENGLISH;
                        Session["COMPANY_NAME_CHINESE"] = model.COMPANY_NAME_CHINESE;
                    }

                    return _checkValidationResult;

                    //ViewBag.IsNew = IsNew;
                    //ViewBag.ErrorMessage = _checkValidationResult.Message;

                    //if (_checkValidationResult.Data != null)
                    //{
                    //    TempData["ReturnUrl"] = "/BusinessAdmin/SubscriptionPlan";
                    //}
                    //else
                    //{
                    //    // User has never got any subscription

                    //    Session["FIRST_COMP_CREATE"] = "Y";
                    //    Session["COMPANY_NAME_ENGLISH"] = model.COMPANY_NAME_ENGLISH;
                    //    Session["COMPANY_NAME_CHINESE"] = model.COMPANY_NAME_CHINESE;
                    //}

                    //TempData["ErrorMessage"] = _checkValidationResult.Message;
                    //return RedirectToAction("SubscriptionPlan");
                }
                else
                {
                    if (Convert.ToInt32(_checkValidationResult.Data["AVAILABLE_COMPANY"]?.ToString()) <= 0 && Convert.ToInt32(_checkValidationResult.Data["ASSIGNED_COMPANY"]?.ToString()) != -1)
                    {

                        _checkValidationResult.Code = 2002;
                        _checkValidationResult.Message = Resource.Upgrade_your_plan_to_creat_a_new_company; //Upgrade_your_plan_to_creat_ a_new_company
                        return _checkValidationResult;

                        //ViewBag.IsNew = IsNew;
                        //ViewBag.ErrorMessage = "Upgrade your plan to create a new company.";
                        //ViewBag.ReturnUrl = "/BusinessAdmin/SubscriptionPlan";
                        //return View("SetupCompanyProfile");
                    }
                }

                BusinessCompanyModel businessCompanyModel = new BusinessCompanyModel()
                {
                    CREATED_USER_ID = UserIdentity.UserID,
                    COMPANY_NAME_ENGLISH = model.COMPANY_NAME_ENGLISH,
                    COMPANY_NAME_CHINESE = model.COMPANY_NAME_CHINESE,
                    CURRENT_STEP = "CALENDAR",
                    COMPANY_PROFILE_STATUS = "N",
                    COMPANY_CALENDAR_STATUS = "N",
                    Id = model.Id,
                    IS_ACTIVE = "Y",
                    IS_TEMPLATE = (UserIdentity.Role == "SUPERADMIN_USER") ? "Y" : "N"
                };

                var defaultStatus = false;

                if (IsNew)
                {
                    var singleCompany = await businessUserService.GetDefaultCompanyByUserId(UserIdentity.UserID.ToString());

                    if (singleCompany.Status)
                    {
                        defaultStatus = false;
                    }
                    else
                    {
                        defaultStatus = true;
                    }
                }

                var saveDataResult = await businessUserService.AddCompany(businessCompanyModel, User.Identity.Name.ToString(), UserIdentity.UserID, defaultStatus);

                if (saveDataResult.Status)
                {
                    //if (UserIdentity.Role == "SUPERADMIN_USER")
                    //{
                    //    return RedirectToAction("CompanyMaster");
                    //}

                    var website = await businessUserService.GetSingleBusinessWebsite(User.Identity.Name.ToString(), businessCompanyModel.COMPANY_CODE);

                    //if (website.Data["COMPANY_PROFILE_STATUS"].ToString() == "Y")
                    //{
                    //    TempData["SuccessMessage"] = "Company Created Successfully";
                    //    TempData["CompanyId"] = saveDataResult.Data;
                    //    return RedirectToAction("Dashboard");
                    //}
                    //else
                    //{
                    //    TempData["SuccessMessage"] = "Company Created Successfully. Now setup the Calendar.";
                    //    return RedirectToAction("SetupCompanyCalendar", saveDataResult);
                    //}

                    return new AddUpdateDelete() { Status = true, Message = Resource.Company_Created_Successfully_Now_setup_the_Calendar, Code = 3001, Data = saveDataResult.Data };

                }
                else
                {
                    //ViewBag.IsNew = IsNew;
                    //ViewBag.ErrorMessage = "Some error occured!";
                    //return View("SetupCompanyProfile");
                    return new AddUpdateDelete() { Status = false, Message = Resource.Some_error_occurred, Code = 1004 };
                }

            }
            catch (Exception ex)
            {
                //ViewBag.IsNew = IsNew;
                //ViewBag.ErrorMessage = "Some error occured!";
                //return View("SetupCompanyProfile");
                return new AddUpdateDelete() { Status = false, Message = Resource.Some_error_occurred, Code = 1004 };
            }
        }


        public async Task<ActionResult> GetUserActiveSubscriptionPlan()
        {
            try
            {
                var activeSubscription = await businessUserService.GetUserActiveSubscriptionDetails(UserIdentity.UserName);
                if (activeSubscription.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = activeSubscription.Data }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    if (activeSubscription.Data != null)
                    {
                        return Json(new AddUpdateDelete() { Status = false, Message = Resource.You_subscription_plan_is_expired_Renew_yoursubscription_to_continue, Data = activeSubscription.Data }, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        var user = await authService.GetUser(UserIdentity.UserName);

                        if (user.Status)
                        {
                            var userData = user.Data as IDictionary<string, object>;

                            if (userData != null)
                            {
                                if (userData["CURRENT_STEP"]?.ToString() == "COMPLETED")
                                {
                                    return Json(new AddUpdateDelete() { Status = false, Message = Resource.Seems_like_you_dont_have_any_active_subscription_plan }, JsonRequestBehavior.AllowGet);
                                }
                                else
                                {
                                    return Json(new AddUpdateDelete() { Status = true, Message = "" }, JsonRequestBehavior.AllowGet);
                                }
                            }

                        }

                        return Json(new AddUpdateDelete() { Status = true, Message = "" }, JsonRequestBehavior.AllowGet);

                    }

                }

            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.Seems_like_you_dont_have_any_active_subscription_plan }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetCompanyActiveSubscriptionPlan(string CompanyId)
        {
            try
            {
                var company = await businessUserService.GetSingleCompanyById(CompanyId);
                if (company.Status)
                {
                    var activeSubscription = await businessUserService.GetCompanyActiveSubscriptionDetails(company.Data["COMPANY_CODE"]?.ToString(), "");

                    return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = activeSubscription.Data }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = Resource.Invalid_company_Id }, JsonRequestBehavior.AllowGet);
                }

            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> ViewInvitation(string Token)
        {
            var validationResult = await businessUserService.ValidateInvitationTokenAndUser(Token, UserIdentity.UserID);

            BusinessUserInvitationModel model = new BusinessUserInvitationModel();

            if (validationResult.Status)
            {
                model = new BusinessUserInvitationModel()
                {
                    COMPANY_ID = validationResult.Data["COMPANY_NAME_ENGLISH"]?.ToString(),
                    SENT_BY = validationResult.Data["USER_EMAIL"]?.ToString(),
                    REQUEST_TOKEN = Token,
                    Id = validationResult.Data["COMPANY_ID"]?.ToString(),
                };
            }

            return View(model);
        }

        [HttpPost]
        public async Task<ActionResult> ApproveRejectInvite(BusinessUserInvitationModel model)
        {
            try
            {

                var _validation = await businessUserService.GetCompanyActiveSubscriptionDetails(model.Id, User.Identity.Name, true);

                if (!_validation.Status)
                {
                    return Json(new AddUpdateDelete() { Status = false, Message =Resource.Can_not_assign_you_as_admin }, JsonRequestBehavior.AllowGet); //	Can't assign you as admin !	

                }
                else
                {
                    if (Convert.ToInt32(_validation.Data["AVAILABLE_ADMIN"]?.ToString()) <= 0 && Convert.ToInt32(_validation.Data["ASSIGNED_ADMIN"]?.ToString()) != -1)
                    {
                        return Json(new AddUpdateDelete() { Status = false, Message = Resource.Can_not_assign_you_as_admin }, JsonRequestBehavior.AllowGet);
                    }
                }

                var result = await businessUserService.UpdateInvitationStatus(model.REQUEST_TOKEN, model.STATUS, User.Identity.Name);
                if (result.Status)
                {
                    if (model.STATUS.ToUpper() == "ACCEPT")
                    {
                        var result2 = await businessUserService.AddBusinessAssignedUser(new BusinessAssignedUsersModel()
                        {
                            ASSIGNED_USER = UserIdentity.UserID,
                            COMPANY_ID = model.Id,
                            ROLE_TYPE = "ADMIN"
                        });

                        if (result2.Status)
                        {
                            ViewBag.SuccessMessage = Resource.You_are_assigned_a_new_Company; // "You are assigned a new Company!";
                        }

                    }
                }
                else
                {
                    ViewBag.ErrorMessage = result.Message;
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = Resource.Some_error_occurred;// "Some error occured!";
            }

            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<ActionResult> SendEmailInvite(string Email, string BusinessId) // BusinessId is CompanyId
        {
            try
            {

                var invitationHistory = await businessUserService.GetAllRecentInvites(new GenerateDynamicFormData(), UserIdentity.UserID);
                var _validation = await businessUserService.GetCompanyActiveSubscriptionDetails(BusinessId, User.Identity.Name, true);

                if (!_validation.Status)
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = _validation.Message }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    if (Convert.ToInt32(_validation.Data["AVAILABLE_ADMIN"]?.ToString()) <= 0 && Convert.ToInt32(_validation.Data["ASSIGNED_ADMIN"]?.ToString()) != -1)
                    {

                        return Json(new AddUpdateDelete() { Status = false, Message = Resource.Upgrade_you_plan_to_add_more_admin }, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        var _invitationData = invitationHistory.Data as List<IDictionary<string, object>>;
                        if (_invitationData != null)
                        {
                            if (_invitationData.Count > 0)
                            {
                                if (_invitationData.Where(x => x["STATUS"]?.ToString() == "Pending").ToList().Count >= Convert.ToInt32(_validation.Data["AVAILABLE_ADMIN"]?.ToString()) && Convert.ToInt32(_validation.Data["ASSIGNED_ADMIN"]?.ToString()) != -1)
                                {
                                    return Json(new AddUpdateDelete() { Status = false, Message = Resource.You_have_already_invited_maximum_admins_allowed });
                                }
                            }
                        }

                    }

                }

                var targetUser = await authService.GetUserByEmail(Email);

                if (targetUser.Status)
                {
                    if (Email == UserIdentity.UserEmail)
                    {
                        return Json(new AddUpdateDelete() { Status = false, Message = Resource.You_can_t_invite_your_business }, JsonRequestBehavior.AllowGet);
                    }

                    BusinessUserInvitationModel inviteModel = new BusinessUserInvitationModel()
                    {
                        COMPANY_ID = BusinessId,
                        INVITED_EMAIL = Email,
                        REQUEST_TOKEN = Guid.NewGuid().ToString(),
                        SENT_BY = UserIdentity.UserID,
                        STATUS = "Pending"
                    };

                    var result = await businessUserService.SendEmailInvite(inviteModel, targetUser.Data as IDictionary<string, object>);
                    return Json(result, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = Resource.User_not_registered_with_barrway }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> getCompanyDashboardData(string CompanyCode)
        {
            try
            {
                var Data = await businessUserService.getCompanyDashboardData(CompanyCode, UserIdentity.UserID);

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = Data.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// get list of all companies with assigned status used while assigning permissions to user
        /// </summary>
        /// <param name="AssignedId"></param>
        /// <param name="UserId"></param>
        /// <returns></returns>
        public async Task<ActionResult> getAllAssignedCompanies(string AssignedId, string UserId)
        {
            try
            {
                var Data = await businessUserService.getAllAssignedCompanies(UserIdentity.UserID);

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = Data.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> UpdateAdmin(string NewSuperUserId, string OldSuperUserId, string BusinessId)
        {
            try
            {
                var Data = await businessUserService.UpdateAdmin(NewSuperUserId, OldSuperUserId, BusinessId);

                return Json(Data, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> UpdateAssignedCompany(UserAssignedCompanyModel data)
        {
            try
            {
                var Data = await businessUserService.UpdateAssignedCompany(data, UserIdentity.UserID);

                return Json(Data, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> DeleteAdmin(string Id)
        {
            try
            {
                var Data = await businessUserService.DeleteAdmin(Id);

                return Json(Data, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> getCompanyCalendarDashboardData(string CompanyCode, string CalendarCode)
        {
            try
            {
                var Data = await businessUserService.getCompanyCalendarDashboardData(CompanyCode, CalendarCode);

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = Data.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> SaveCompanyServiceDetails(BusinessCompanyViewModel model)
        {
            try
            {
                BusinessCompanyModel companyModel = new BusinessCompanyModel()
                {
                    COMPANY_SERVICE = model.COMPANY_SERVICE.Replace("../UploadCompany/UploadService", "/UploadCompany/UploadService"),
                    Id = model.Id
                };

                var saveDataResult = await businessUserService.UpdateCompanyService(companyModel);

                if (saveDataResult.Status)
                {
                    ViewBag.PageId = 2;
                    TempData["SuccessMessage"] = Resource.Service_Updated_Successfully;  //"Service Updated Successfully!";
                    return RedirectToAction("ManageCompanyWebsite", new { CompanyId = companyModel.Id, PId = 2 });
                }
                else
                {
                    ViewBag.PageId = 2;
                    TempData["ErrorMessage"] = Resource.Service_Not_Updated;//"Service Not Updated!";
                    return RedirectToAction("ManageCompanyWebsite", new { CompanyId = companyModel.Id, PId = 2 });
                }
            }
            catch (Exception ex)
            {
                ViewBag.PageId = 2;
                TempData["ErrorMessage"] = Resource.Remove_single_quote_from_the_contentand_Try_again; //"Remove single quote from the content and Try again!";
                return RedirectToAction("ManageCompanyWebsite", new { CompanyId = model.Id, PId = 2 });
            }
        }

        [HttpPost]
        public ActionResult UploadServiceTinyMCEFile(HttpPostedFileBase file, string companyCode)
        {
            // Check if a file is uploaded
            if (file != null && file.ContentLength > 0)
            {
                try
                {
                    // Define the folder to save the file
                    var uploadPath = Server.MapPath("~/UploadCompany/UploadService/" + companyCode + "/");

                    // Create the folder if it doesn't exist
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    // Create a unique file name
                    var fileName = Path.GetFileName(file.FileName);
                    var uniqueFileName = Guid.NewGuid() + "_" + fileName;

                    // Combine the folder path and file name
                    var filePath = Path.Combine(uploadPath, uniqueFileName);

                    // Save the file to the server
                    file.SaveAs(filePath);

                    string finalPath = $"{Request.Url.Scheme}://{Request.Url.Authority}{Url.Content($"/UploadCompany/UploadService/{companyCode}/{uniqueFileName}")}";

                    // Optionally, you can return the path or a success message
                    return Json(new { success = true, filePath = finalPath });
                }
                catch (Exception ex)
                {
                    // Handle exceptions
                    return Json(new { success = false, message = ex.Message });
                }
            }
            else
            {
                // Return an error message if no file was uploaded
                return Json(new { success = false, message = "No file uploaded." });
            }
        }

        [HttpPost]
        public ActionResult CheckCmpanyUrlExists(string Url, string CompanyCode)
        {
            try
            {
                if (Url != "")
                {
                    string PAGE_URL = string.IsNullOrEmpty(Url) ? Url : Url.Replace(" ", "_");
                    bool IsComanyUrlExists = businessUserService.CheckCmpanyUrlExists(PAGE_URL, CompanyCode);

                    if (!IsComanyUrlExists)
                    {
                        return Json(new { Status = true }, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        return Json(new { Status = false }, JsonRequestBehavior.AllowGet);
                    }
                }
                else
                {
                    return Json(new { Status = false }, JsonRequestBehavior.AllowGet);
                }

            }
            catch (Exception ex)
            {
                return Json(new { Status = false }, JsonRequestBehavior.AllowGet);
            }
        }


        [HttpPost]
        public async Task<ActionResult> SaveCompanyWebsiteDetails(BusinessCompanyViewModel model)
        {
            try
            {

                if (!ModelState.IsValid)
                {
                    return View("ManageCompanyWebsite", model);
                }

                if (string.IsNullOrEmpty(model.PAGE_URL))
                {
                    TempData["CompanyWeurlMessage"] = Resource.Please_enter_page_url; //"Please enter page url !";
                    return View("ManageCompanyWebsite", model);
                }


                if (!string.IsNullOrEmpty(model.PAGE_URL))
                {
                    string PAGE_URL = string.IsNullOrEmpty(model.PAGE_URL) ? model.PAGE_URL : model.PAGE_URL.Replace(" ", "_");
                    bool IsComanyUrlExists = businessUserService.CheckCmpanyUrlExists(PAGE_URL, model.COMPANY_CODE);

                    if (IsComanyUrlExists)
                    {

                        TempData["CompanyWeurlMessage"] = Resource.This_page_url_already_exist;
;
                        return View("ManageCompanyWebsite", model);
                    }

                }



                BusinessCompanyModel companyModel = new BusinessCompanyModel()
                {
                    CITY_ID = model.CITY_ID,
                    COMPANY_ADDRESS = model.COMPANY_ADDRESS,
                    COMPANY_BANNER_NAME = model.COMPANY_BANNER_NAME,
                    //COMPANY_CATEGORY_ID = model.COMPANY_CATEGORY_ID,
                    COMPANY_DESCRIPTION = model.COMPANY_DESCRIPTION,
                    COMPANY_EMAIL = model.COMPANY_EMAIL,
                    COMPANY_LOGO_NAME = model.COMPANY_LOGO_NAME,
                    //COMPANY_BANNER_PATH = path2,
                    //COMPANY_LOGO_PATH = path,
                    COMPANY_NAME_CHINESE = model.COMPANY_NAME_CHINESE,
                    COMPANY_NAME_ENGLISH = model.COMPANY_NAME_ENGLISH,
                    COMPANY_PHONE = model.COMPANY_PHONE,
                    //COMPANY_SUB_CATEGORY_ID = model.COMPANY_SUB_CATEGORY_ID,
                    COUNTRY_ID = model.COUNTRY_ID,
                    DISTRICT_ID = model.DISTRICT_ID,
                    FACEBOOK_URL = model.FACEBOOK_URL,
                    Id = model.Id,
                    IS_ACTIVE = "Y",
                    INSTAGRAM_URL = model.INSTAGRAM_URL,
                    IS_SEARCHABLE_IN_MARKETPLACE = model.IS_SEARCHABLE_IN_MARKETPLACE,
                    // PAGE_URL = model.PAGE_URL.Replace(" ", "_"),
                    PAGE_URL = string.IsNullOrEmpty(model.PAGE_URL) ? model.PAGE_URL : model.PAGE_URL.Replace(" ", "_"),
                    TAGS = model.TAGS,
                    Latitude = model.Latitude,
                    Longitude = model.Longitude,
                    COMPANY_CODE = model.COMPANY_CODE,
                    TWITTER_URL = model.TWITTER_URL,
                    WECHAT_URL = model.WECHAT_URL,
                    COMPANY_POSTAL_CODE = model.COMPANY_POSTAL_CODE
                };

                if (model.COMPANY_LOGO_PATH != null)
                {
                    string folderPath = Server.MapPath("~/UploadCompany/CompanyLogos/" + model.COMPANY_CODE.ToString());
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    else
                    {
                        Directory.Delete(folderPath, true);
                        Directory.CreateDirectory(folderPath);
                    }
                    string path = "";
                    if (model.COMPANY_LOGO_PATH != null)
                    {
                        path = "~/UploadCompany/CompanyLogos/" + model.COMPANY_CODE.ToString() + "/" + model.COMPANY_LOGO_PATH.FileName.ToString();
                    }
                    companyModel.COMPANY_LOGO_NAME = model.COMPANY_LOGO_PATH.FileName.ToString();
                    companyModel.COMPANY_LOGO_PATH = path;
                }

                if (model.COMPANY_BANNER_PATH != null)
                {
                    string folderPath2 = Server.MapPath("~/UploadCompany/CompanyBanners/" + model.COMPANY_CODE.ToString());

                    if (!Directory.Exists(folderPath2))
                    {
                        Directory.CreateDirectory(folderPath2);
                    }
                    else
                    {
                        Directory.Delete(folderPath2, true);
                        Directory.CreateDirectory(folderPath2);
                    }

                    string path2 = "";

                    if (model.COMPANY_BANNER_PATH != null)
                    {
                        path2 = "~/UploadCompany/CompanyBanners/" + model.COMPANY_CODE.ToString() + "/" + model.COMPANY_BANNER_PATH.FileName.ToString();
                    }
                    companyModel.COMPANY_BANNER_NAME = model.COMPANY_BANNER_PATH.FileName.ToString();
                    companyModel.COMPANY_BANNER_PATH = path2;
                }

                var saveDataResult = await businessUserService.AddCompany(companyModel, User.Identity.Name.ToString(), UserIdentity.UserID);

                if (saveDataResult.Status)
                {
                    if (model.COMPANY_LOGO_PATH != null)
                    {
                        model.COMPANY_LOGO_PATH.SaveAs(Server.MapPath("~/UploadCompany/CompanyLogos/" + model.COMPANY_CODE.ToString()) + "/" + model.COMPANY_LOGO_PATH.FileName.ToString());
                    }

                    if (model.COMPANY_BANNER_PATH != null)
                    {
                        model.COMPANY_BANNER_PATH.SaveAs(Server.MapPath("~/UploadCompany/CompanyBanners/" + model.COMPANY_CODE.ToString()) + "/" + model.COMPANY_BANNER_PATH.FileName.ToString());
                    }

                    ViewBag.SuccessMessage = Resource.Website_Details_Saved_Successfully;
;
                    return View("ManageCompanyWebsite", model);
                    //return RedirectToAction("Dashboard");

                }
                else
                {
                    ViewBag.ErrorMessage = Resource.Details_not_saved;//"Details not saved.";
                    return View("ManageCompanyWebsite", model);
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = Resource.Details_not_saved; //"Details not saved.";
                return View("ManageCompanyWebsite", model);
            }
        }

        [HttpGet]
        public async Task<ActionResult> GetCalendarSetupMatrix()
        {
            using (StreamReader sr = new StreamReader(Server.MapPath("~/CalendarSetupMatrix/CalendarSetupMatrix.json")))
            {
                var result = sr.ReadToEnd();
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public async Task<ActionResult> getScheduleTypeJson()
        {
            using (StreamReader sr = new StreamReader(Server.MapPath("~/SchedularTypeMatrix/SchedularTypeJson.json")))
            {
                var result = sr.ReadToEnd();
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> UpdateCalendarType(string CalendarCode, string CalendarType)
        {
            if (!string.IsNullOrEmpty(CalendarCode) && !string.IsNullOrEmpty(CalendarType))
            {
                var result = await businessUserService.UpdateCalendarType(CalendarCode, CalendarType);
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.Kindly_Refresh_and_Try_Again });
            }
        }

        [HttpPost]
        public async Task<ActionResult> PublishCalendar(string CalendarCode)
        {
            var result = await businessUserService.PublishCalendar(CalendarCode, UserIdentity.UserID);
            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public async Task<ActionResult> AddCalendar(BusinessCalendarViewModel model, bool IsPartial)
        {
            model.UNIVERSAL_ERROR = null;
            ViewBag.IsStep2 = 'N';

            if (!ModelState.IsValid)
            {
                ViewBag.IsPartial = IsPartial;
                ViewBag.IsStep2 = 'Y';
                return View("SetupCompanyCalendar", model);
            }
            else
            {
                if (model.CALENDAR_CATEGORY_ID == "1" || model.CALENDAR_CATEGORY_ID == "2" || model.CALENDAR_CATEGORY_ID == "5")
                {
                    if (string.IsNullOrEmpty(model.SLOT_DURATION_IN_MINS))
                    {
                        model.SLOT_DURATION_IN_MINS = "0";
                    }
                    else
                    {
                        try
                        {
                            int duration = Convert.ToInt32(model.SLOT_DURATION_IN_MINS);
                        }
                        catch (Exception ex)
                        {
                            ModelState.AddModelError("SLOT_DURATION_IN_MINS", Resource.Enter_slot_duration_in_minutes_number);
                            ViewBag.IsPartial = IsPartial;
                            ViewBag.IsStep2 = 'Y';
                            return View("SetupCompanyCalendar", model);
                        }
                    }
                }

                var company = await businessUserService.GetSingleCompanyByCompanyCode(model.COMPANY_CODE);

                if (company.Status)
                {
                    var currentPlan = await businessUserService.GetCompanyActiveSubscriptionDetails(model.COMPANY_CODE, User.Identity.Name);

                    if (currentPlan.Status || !IsPartial)
                    {
                        var currentPlanData = currentPlan.Data as IDictionary<string, object>;

                        int calendarLimit = Convert.ToInt32(currentPlanData["AVAILABLE_CALENDARS"]?.ToString());
                        bool UnilimitedCalendars = (Convert.ToInt32(currentPlanData["ASSIGNED_CALENDARS"]?.ToString()) == -1) ? true : false;

                        if (calendarLimit > 0 || !IsPartial || UnilimitedCalendars)
                        {
                            string path = "";
                            string fileName = "";

                            if (model.CALENDAR_PHOTO_PATH == null)
                            {
                                if (IsPartial)
                                {
                                    ModelState.AddModelError("CALENDAR_PHOTO_NAME", Resource.Please_select_a_calendar_photo );

                                    ViewBag.IsPartial = IsPartial;
                                    ViewBag.IsStep2 = 'Y';
                                    return View("SetupCompanyCalendar", model);
                                }
                            }
                            else
                            {
                                string folderPath = Server.MapPath("~/UploadCalendar/CalendarImages/" + model.COMPANY_CODE.ToString());
                                fileName = model.CALENDAR_PHOTO_PATH.FileName.ToString();
                                if (!Directory.Exists(folderPath))
                                {
                                    Directory.CreateDirectory(folderPath);
                                }
                                else
                                {
                                    Directory.Delete(folderPath, true);
                                    Directory.CreateDirectory(folderPath);
                                }

                                path = "~/UploadCalendar/CalendarImages/" + model.COMPANY_CODE.ToString() + "/" + model.CALENDAR_PHOTO_PATH.FileName.ToString();
                            }

                            BusinessCalendarModel calendarModel = new BusinessCalendarModel()
                            {
                                CALENDAR_COMMON_CATEGORY_ID = model.CALENDAR_COMMON_CATEGORY_ID,
                                CALENDAR_CATEGORY_ID = model.CALENDAR_CATEGORY_ID.ToString(),
                                CALENDAR_NAME = model.CALENDAR_NAME.ToString(),
                                //CALENDAR_SUB_CATEGORY_ID = model.CALENDAR_SUB_CATEGORY_ID.ToString(),
                                CALENDAR_SUB_CATEGORY_ID = string.Join(",", model.CALENDAR_SUB_CATEGORY),
                                CALENDAR_PHOTO_NAME = fileName,
                                BOOKING_DEADLINE = model.BOOKING_DEADLINE,
                                CALENDAR_PHOTO_PATH = path,
                                SLOT_DURATION_IN_MINS = model.SLOT_DURATION_IN_MINS,
                                CALENDAR_TEMPLATE_ID = (UserIdentity.Role != "SUPERADMIN_USER") ? ((string.IsNullOrEmpty(model.CALENDAR_TEMPLATE_ID?.ToString())) ? "" : model.CALENDAR_TEMPLATE_ID?.ToString()) : "0",
                                IS_VISIBLE = "Y",
                                DEFAULT_DATE = (!string.IsNullOrEmpty(model.DEFAULT_DATE)) ? Convert.ToDateTime(model.DEFAULT_DATE).ToString("yyyy-MM-dd") : null,
                                STATUS = "DRAFT",
                                ALLOW_OVERLAP = model.ALLOW_OVERLAP,
                                CALENDAR_USE_TYPE = model.CALENDAR_USE_TYPE,
                                Id = model.Id,
                                CALENDAR_FUNCTION_TYPE = (model.CALENDAR_CATEGORY_ID == "6") ? "QUEUE" : "CALENDAR",
                                SCHEDULAR_ID = (string.IsNullOrEmpty(model.SCHEDULAR_ID)) ? "" : model.SCHEDULAR_ID,
                                DISTRICT_ID = model.DISTRICT_ID.ToString(),
                                CITY_ID = model.CITY_ID.ToString(),
                                SERVICE_CHARGE_BY = "CLASS",
                                DISPLAY_MAX_TIME = model.DISPLAY_MAX_TIME,
                                DISPLAY_MIN_TIME = model.DISPLAY_MIN_TIME,
                                DEFAULT_RESOURCE = model.DEFAULT_RESOURCE,
                                NEED_ADDITIONAL_FORM = model.NEED_ADDITIONAL_FORM,
                                DEFAULT_CALENDAR_VIEW = model.DEFAULT_CALENDAR_VIEW,
                                REQUIRED_CALENDAR_VIEWS = string.Join(",", model.REQUIRED_CALENDAR_VIEWS),
                                ADDITIONAL_FORM_ID = "2310",
                                COMPANY_CODE = model.COMPANY_CODE.ToString(),
                                COUNTRY_ID = model.COUNTRY_ID.ToString(),
                                TAGS = ((model.TAGS != null) ? string.Join(", ", model.TAGS) : ""),
                                INTERVAL_TIME = model.INTERVAL_TIME,
                            };

                            var result = await businessUserService.AddCalendar(calendarModel, User.Identity.Name.ToString());

                            if (result.Status)
                            {
                                if (model.CALENDAR_PHOTO_PATH != null)
                                {
                                    model.CALENDAR_PHOTO_PATH.SaveAs(Server.MapPath("~/UploadCalendar/CalendarImages/" + model.COMPANY_CODE.ToString()) + "/" + model.CALENDAR_PHOTO_PATH.FileName.ToString());
                                }

                                if (string.IsNullOrEmpty(model.Id))
                                {
                                    TempData["SuccessMessage"] = Resource.Calendar_Created_Successfully+"\n" + Resource.Let_s_setup_calendar_location;

                                    return RedirectToAction("SetupCalendarEvent", new { CompanyId = company.Data["Id"]?.ToString(), CalendarCode = calendarModel.CALENDAR_CODE, Step = 2 });
                                }
                                else
                                {
                                    TempData["SuccessMessage"] = Resource.Calendar_Settings_Updated_Successfully;

                                    return RedirectToAction("CalendarMaster");
                                }
                            }
                            else
                            {
                                ViewBag.IsPartial = IsPartial;
                                ViewBag.ErrorMessage = result.Message;
                                if (result.Data == "LIMIT")
                                {

                                    ViewBag.ReturnUrl = "/BusinessAdmin/SubscriptionPlan";
                                }
                                ViewBag.IsStep2 = 'Y';
                                return View("SetupCompanyCalendar", model);
                            }
                        }
                        else
                        {
                            ModelState.AddModelError("UNIVERSAL_ERROR", Resource.You_have_already_created_maximum_no_of_calendars_in_your_current_package_Please_upgrade_your_package_to_create_more_calendars);
                            ViewBag.IsPartial = IsPartial;
                            ViewBag.IsStep2 = 'Y';
                            ViewBag.ErrorMessage = Resource.You_have_already_created_maximum_no_of_calendars_in_your_current_package_Please_upgrade_your_package_to_create_more_calendars;

                            ViewBag.ReturnUrl = "/BusinessAdmin/SubscriptionPlan";
                            return View("SetupCompanyCalendar", model);
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("UNIVERSAL_ERROR", Resource.No_active_package_found_for_this_company_Kindly_subscribe_to_a_package_and_try_again);
                        ViewBag.IsPartial = IsPartial;
                        ViewBag.ErrorMessage = Resource.No_active_package_found_for_this_company_Kindly_subscribe_to_a_package_and_try_again;
                        ViewBag.ReturnUrl = "/BusinessAdmin/SubscriptionPlan";
                        ViewBag.IsStep2 = 'Y';
                        return View("SetupCompanyCalendar", model);
                    }
                }
                else
                {
                    ViewBag.IsPartial = IsPartial;
                    ViewBag.ErrorMessage = Resource.Company_not_found_Please_select_or_create_a_company;
                    ViewBag.IsStep2 = 'Y';
                    return RedirectToAction("SetupCompanyProfile", model);
                }
            }
        }

        [HttpPost]
        public async Task<ActionResult> DeleteCalendar(string CalendarCode)
        {
            try
            {
                var Data = await businessUserService.DeleteCalendar(CalendarCode);

                return Json(Data, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> AddCompanyPhotoAlbum()
        {
            if (Request.Files.Count > 0)
            {
                try
                {

                    HttpFileCollectionBase files = Request.Files;
                    string CompanyCode = Request.Form["CompanyCode"].ToString();
                    string CompanyId = Request.Form["CompanyId"].ToString();
                    string fname;

                    // for business id
                    var business = await businessUserService.GetSingleBusinessWebsite(User.Identity.Name.ToString(), CompanyCode);

                    for (int i = 0; i < files.Count; i++)
                    {
                        HttpPostedFileBase file = files[i];

                        // Checking for Internet Explorer  
                        if (Request.Browser.Browser.ToUpper() == "IE" || Request.Browser.Browser.ToUpper() == "INTERNETEXPLORER")
                        {
                            string[] testfiles = file.FileName.Split(new char[] { '\\' });
                            fname = testfiles[testfiles.Length - 1];
                        }
                        else
                        {
                            fname = file.FileName;
                        }

                        string folderPath = Server.MapPath("~/UploadCompanyPhotoAlbum/" + CompanyCode);

                        if (!Directory.Exists(folderPath))
                        {
                            Directory.CreateDirectory(folderPath);
                        }
                        else
                        {
                            var fileName = Path.GetFileName(fname);
                            var fullpath = System.Web.HttpContext.Current.Server.MapPath("~/UploadCompanyPhotoAlbum/" + CompanyCode);

                            //deleting code starts here
                            string[] checkfiles = System.IO.Directory.GetFiles(fullpath, $"{fname}.*");
                            foreach (string f in checkfiles)
                            {
                                System.IO.File.Delete(f);
                            }
                        }

                        string path = "~/UploadCompanyPhotoAlbum/" + CompanyCode + "/" + fname;
                        CompanyPhotoAlbumModel albumModel = new CompanyPhotoAlbumModel()
                        {
                            ALBUM_PHOTO_NAME = fname,
                            ALBUM_PHOTO_PATH = path,
                            COMPANY_ID = CompanyId,
                            IS_VISIBLE = "Y"
                        };

                        var result = await businessUserService.AddCompanyPhotoAlbum(albumModel);

                        if (result.Status)
                        {
                            // Save image in folder
                            file.SaveAs(Server.MapPath("~/UploadCompanyPhotoAlbum/" + CompanyCode + "/" + fname));
                        }

                    }

                    return Json("Success", JsonRequestBehavior.AllowGet);



                }
                catch (Exception ex)
                {
                    return Json("Error occurred. Error details: " + ex.Message, JsonRequestBehavior.AllowGet);
                }
            }
            else
            {
                return Json("No files selected.", JsonRequestBehavior.AllowGet);
            }

        }

        [HttpPost]
        public async Task<ActionResult> DeleteCompanyPhotoAlbum(string Id)
        {
            try
            {
                if (Convert.ToInt32(Id) > 0)
                {
                    // for business id
                    var companies = await businessUserService.GetAllCompaniesByUserId(UserIdentity.UserID.ToString());
                    var photo = await businessUserService.GetSingleCompanyPhotoAlbum(Id);

                    bool ValidCompanyCheck = false;

                    for (int i = 0; i < companies.Data.Count; i++)
                    {
                        if (companies.Data[i]["Id"].ToString() == photo.Data["COMPANY_ID"])
                        {
                            ValidCompanyCheck = true;
                            break;
                        }
                    }

                    if (ValidCompanyCheck)
                    {
                        System.IO.File.Delete(System.Web.HttpContext.Current.Server.MapPath(photo.Data["ALBUM_PHOTO_PATH"]));

                        var result = await businessUserService.DeleteSingleCompanyPhotoAlbum(Id);
                        if (result.Status)
                        {
                            return Json("Success", JsonRequestBehavior.AllowGet);
                        }
                        else
                        {
                            return Json("Failed", JsonRequestBehavior.AllowGet);
                        }
                    }
                    else
                    {
                        return Json("Not Found", JsonRequestBehavior.AllowGet);
                    }

                }
                else
                {
                    return Json("Failed", JsonRequestBehavior.AllowGet);
                }

            }
            catch (Exception ex)
            {
                return Json("Error occurred. Error details: " + ex.Message, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetCompanyPhotoAlbum(string CompanyId)
        {
            try
            {
                var album = await businessUserService.GetCompanyPhotoAlbumByCompanyId(CompanyId);

                if (album.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = album.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetCompanyCalendarByCompanyId(string CompanyId)
        {
            try
            {
                var album = await businessUserService.GetCompanyCalendarByCompanyId(CompanyId);

                if (album.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = album.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetCompanyCalendars(GenerateDynamicFormData data, string CompanyId)
        {
            try
            {
                var transactionData = await businessUserService.GetCompanyCalendars(data, CompanyId);
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> PublishCalander(string Id)
        {
            try
            {
                var data = await businessUserService.PublishCalander(Id);

                if (data.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = data.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = Resource.Something_went_wrong }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> DraftCalander(string Id)
        {
            try
            {
                var data = await businessUserService.DraftCalander(Id);

                if (data.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = data.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = Resource.Something_went_wrong }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }






        public async Task<ActionResult> GetCompanyCalendarTemplates(GenerateDynamicFormData data, string CompanyCode)
        {
            try
            {
                var transactionData = await businessUserService.GetCompanyCalendarTemplates(data, CompanyCode);
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetAllCompanyCalendars(string CompanyId)
        {
            try
            {
                var calendarData = await businessUserService.GetCompanyCalendarByCompanyId(CompanyId);

                return Json(calendarData.Data, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }
        [AllowAnonymous]
        public async Task<ActionResult> GetAllSubscriptionPlansForBusiness()
        {
            try
            {
                var subscriptionPlanData = await businessUserService.GetAllSubscriptionPlansForBusiness(UserIdentity.UserName);

                return Json(new AddUpdateDelete() { Status = true, Message = "Sucess", Data = subscriptionPlanData.Data }, JsonRequestBehavior.AllowGet);

            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public async Task<ActionResult> GetCompanyPaymentMethod(string CompanyId)
        {
            var result = await businessUserService.GetSingleCompanyById(CompanyId);

            if (result.Status)
            {
                var cardDatails = new
                {
                    Company_Id = CompanyId,
                    Card_Number = result.Data["CARD_NUMBER"]?.ToString(),
                    Expiry_Date = result.Data["CARD_EXPIRY_DATE"]?.ToString(),
                    Card_Cvv = result.Data["CARD_CVV"]?.ToString(),
                    Card_Type = result.Data["CARD_TYPE"]?.ToString()
                };

                return Json(new AddUpdateDelete()
                {
                    Status = true,
                    Message = "Success",
                    Data = cardDatails
                });
            }

            return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.SomeInternalError });
        }

        public async Task<ActionResult> GetSubscriptionDashboardData(string CompanyId)
        {
            try
            {
                var subscriptionPlanData = await businessUserService.GetSubscriptionDashboardData(UserIdentity.UserName, CompanyId);

                var userDetails = await publicUserService.GetSinglePublicUserAccount(UserIdentity.UserName);

                var subscriptionDetails = await businessUserService.GetCompanyActiveSubscriptionDetails(CompanyId, User.Identity.Name, true);

                PaymentMethod PaymentMethod = null;
                
                if (userDetails.Status && userDetails.Data != null)
                {
                    if (!string.IsNullOrEmpty(userDetails.Data["STRIPE_DEFAULT_PAYMENT_METHOD_ID"]?.ToString()))
                    {
                        var service = new PaymentMethodService();
                        PaymentMethod = service.Get(userDetails.Data["STRIPE_DEFAULT_PAYMENT_METHOD_ID"]?.ToString());
                    }

                }

                var subscriptionData = subscriptionPlanData.Data as BusinessSubscriptionDashboardViewModel;

                StripePaymentMethodViewModel paymentMethodViewModel = new StripePaymentMethodViewModel();

                if (subscriptionDetails.Data != null)
                {
                    subscriptionData.IS_FREE_PLAN = subscriptionDetails.Data["IS_FREE_PLAN"]?.ToString();
                    subscriptionData.GATEWAY_TYPE = subscriptionDetails.Data["PAYMENT_TYPE"]?.ToString();
                }

                if (PaymentMethod != null)
                {
                    subscriptionData.CARD_EXPIRY_DATE = PaymentMethod.Card.ExpMonth + "/" + PaymentMethod.Card.ExpYear;
                    subscriptionData.CARD_NUMBER = "**** **** **** " + PaymentMethod.Card.Last4?.ToString();
                    subscriptionData.CARD_TYPE = PaymentMethod.Card.Brand?.ToString();
                }

                if (subscriptionData.GATEWAY_TYPE == "STRIPE")
                {
                    if (subscriptionData.IS_FREE_PLAN == "Y")
                    {
                        if (DateTimeUtility.Now() > Convert.ToDateTime(subscriptionDetails.Data["EXPIRY_DATE"]?.ToString()))
                        {
                            subscriptionData.SUBSCRIPTION_STATUS = "Free plan Expired";
                        }
                        else
                        {
                            subscriptionData.SUBSCRIPTION_STATUS = "Free plan Active";
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(userDetails.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString()))
                        {
                            var subscriptionService = new SubscriptionService();
                            try
                            {
                                Subscription subscription = subscriptionService.Get(userDetails.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString());

                                if (subscription.Status == "active" || subscription.Status == "trialing")
                                {
                                    subscriptionData.SUBSCRIPTION_STATUS = "Auto debit Active";
                                }
                                else
                                {
                                    subscriptionData.SUBSCRIPTION_STATUS = "Auto debit Cancelled";
                                }
                            }
                            catch (Exception ex)
                            {
                                subscriptionData.SUBSCRIPTION_STATUS = "Subscription Expired";
                            }
                            

                        }
                    }
                }
                else if (subscriptionData.GATEWAY_TYPE == "PAYPAL")
                {
                    if (subscriptionData.IS_FREE_PLAN == "Y")
                    {
                        if (DateTimeUtility.Now() > Convert.ToDateTime(subscriptionDetails.Data["EXPIRY_DATE"]?.ToString()))
                        {
                            subscriptionData.SUBSCRIPTION_STATUS = "Free plan Expired";
                        }
                        else
                        {
                            subscriptionData.SUBSCRIPTION_STATUS = "Free plan Active";
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(userDetails.Data["PAYPAL_SUBSCRIPTION_ID"]?.ToString()))
                        {
                            var response = await GetAuthorizationRequest();
                            SetToken(response.access_token);
                            dynamic subscription = await GetSubscriptionDetails(userDetails.Data["PAYPAL_SUBSCRIPTION_ID"]?.ToString());

                            if (subscription.status == "ACTIVE")
                            {
                                subscriptionData.SUBSCRIPTION_STATUS = "Auto debit Active";
                            }
                            else
                            {
                                subscriptionData.SUBSCRIPTION_STATUS = "Auto debit Cancelled";
                            }

                        }
                    }
                }
                else if (subscriptionData.GATEWAY_TYPE == "OTHER")
                {
                    if (DateTimeUtility.Now() > Convert.ToDateTime(subscriptionDetails.Data["EXPIRY_DATE"]?.ToString()))
                    {
                        subscriptionData.SUBSCRIPTION_STATUS = "Free plan Expired";
                    }
                    else
                    {
                        subscriptionData.SUBSCRIPTION_STATUS = "Free plan Active";
                    }
                }

                return Json(new AddUpdateDelete() { Status = true, Message = "Sucess", Data = subscriptionPlanData.Data }, JsonRequestBehavior.AllowGet);

            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetCompanyPaymentHistory(GenerateDynamicFormData data, string StartDate, string EndDate)
        {
            try
            {
                DateTime? startDate = null;
                try
                {
                    if (!string.IsNullOrEmpty(StartDate))
                        startDate = Convert.ToDateTime(StartDate);
                }
                catch (Exception ex)
                {

                }

                DateTime? endDate = null;
                try
                {
                    if (!string.IsNullOrEmpty(EndDate))
                        endDate = Convert.ToDateTime(EndDate);
                }
                catch (Exception ex)
                {

                }

                var transactionData = await businessUserService.GetCompanyPaymentHistory(data, UserIdentity.UserName, startDate, endDate);
                var transactionList = transactionData.Data;
                double last_page = 0;
                if (transactionList != null && transactionList.Count > 0)
                {
                    var singData = transactionList[0];
                    var total_records = Convert.ToInt32(singData["total_records"].ToString());
                    var size = Convert.ToInt32(singData["size"].ToString());
                    double paging = (double)total_records / size;
                    last_page = Math.Floor(paging) + 1;
                }

                return Json(new { data = transactionList, last_page }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        #endregion


        #region paypal configuration 

        private void CreateHttpClient()
        {
            _client = new HttpClient();
        }

        private void EnsureHttpClientCreated()
        {
            if (_client == null)
            {
                CreateHttpClient();
            }
        }

        private void SetToken(string token)
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        private async Task<AuthorizationResponseData> GetAuthorizationRequest()
        {
            EnsureHttpClientCreated();

            var byteArray = Encoding.ASCII.GetBytes($"{PaypalConfigHelper.ClientId}:{PaypalConfigHelper.ClientSecret}");
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            var keyValueParis = new List<KeyValuePair<string, string>>
                { new KeyValuePair<string, string>("grant_type", "client_credentials") };

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/oauth2/token", new FormUrlEncodedContent(keyValueParis));

            var responseAsString = await response.Content.ReadAsStringAsync();

            var authorizationResponse = JsonConvert.DeserializeObject<AuthorizationResponseData>(responseAsString);

            return authorizationResponse;
        }

        private async Task<dynamic> GetSubscriptionDetails(string subscriptionId)
        {
            try
            {
                EnsureHttpClientCreated();

                var response = await _client.GetAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/subscriptions/{subscriptionId}");

                var responseAsString = await response.Content.ReadAsStringAsync();

                var result = JsonConvert.DeserializeObject<dynamic>(responseAsString);

                return result;
            }
            catch (Exception ex)
            {
                // Log error and handle it
                Console.WriteLine($"Error retrieving subscription details: {ex.Message}");
            }

            return null;
        }

        #endregion
    }
}