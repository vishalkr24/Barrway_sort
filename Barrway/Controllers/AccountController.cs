using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using Barrway.Service.IRepository;
using Barrway.Models;
using Barrway.Utility.Common;
using Barrway.DTO.AuthViewModel;
using Barrway.DTO.Common;
using FormGeneratorDTOs.DTOs;
using Barrway.DTO.BusinessModels;
using System.Web.Security;
using Barrway.DTO.PublicModels;
using Barrway.Security;
using NLog;
using DocumentFormat.OpenXml.EMMA;
using System.Web.Http.Results;
using Barrway.Resources;

namespace Barrway.Controllers
{
    public class AccountController : BaseController
    {
        private readonly IAuthService authService;
        private readonly ISqlFunction sqlFunction;
        private readonly ISignupService signupService;
        private readonly IBusinessUserService businessUserService;
        private readonly IPublicUserService publicUserService;
        private readonly IMessageRepository MessageRepository;
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        public AccountController(IAuthService authService, ISqlFunction sqlFunction, ISignupService signupService, IBusinessUserService businessUserService, IPublicUserService publicUserService, IMessageRepository MessageRepository)
        {
            this.authService = authService;
            this.sqlFunction = sqlFunction;
            this.signupService = signupService;
            this.businessUserService = businessUserService;
            this.publicUserService = publicUserService;
            this.MessageRepository = MessageRepository;
        }

        // GET: Account
        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> BusinessLogin(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
            {
                var user = await authService.GetUser(User.Identity.Name, FormRole.GENERAL_USER);
                if (user.Status)
                {
                    //return Redirect("/UserAdmin#/userdashboard");
                    return RedirectToAction("Index", "UserAdmin");
                }
                else
                {
                    LogoutAllSession();
                    return RedirectToAction("BusinessLogin");
                }
            }
            TempData["401ReturnUrl"] = returnUrl;

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult> ForgotPassword()
        {
            ViewBag.ErrorMessage = null;
            if (User.Identity.IsAuthenticated)
            {
                LogoutAllSession();
                return RedirectToAction("ForgotPassword");
            }

            return View();
        }

        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            AddUpdateDelete userData;

            if (User.Identity.IsAuthenticated)
            {
                userData = await authService.GetUser(User.Identity.Name);

            }
            else
            {
                userData = await authService.GetUserByEmail(model.Email);
            }


            if (userData.Status)
            {
                if (User.Identity.IsAuthenticated)
                {
                    if (string.IsNullOrEmpty(userData.Data["USER_EMAIL"]?.ToString()))
                    {
                        //return Json(new AddUpdateDelete() { Status = false, Message = "Email Id not registered to send link." });
                        return Json(new AddUpdateDelete() { Status = false, Message = Resource.Email_Id_not_registered_to_send_link });
                    }

                    model.Email = userData.Data["USER_EMAIL"]?.ToString();
                }

                var linkResult = await authService.SendresetpasswordLink(userData.Data["USER_ID"], model.Email);//USER_EMAILUSER_ID

                if (linkResult.Status)
                {
                    if (User.Identity.IsAuthenticated)
                    {
                        return Json(new AddUpdateDelete() { Status = true, Message = $"{Resource.change_password_email_has_been_sent_to } {model.Email}. {Resource.Please_follow_the_instructions}" });
                    }
                    else
                    {
                        TempData["VERIFICATION"] = "Pending";
                        TempData["VERIFICATION_EMAIL"] = model.Email;

                        TempData["UpdateEmailSussess"] = $"{Resource.A_verification_email_has_been_sent_to} {model.Email}.{Resource.Please_follow_the_instructions}";

                        model.Email = "";
                        ModelState.Clear();
                        return View();
                    }

                }
                else
                {
                    ViewBag.ErrorMessage = linkResult.Message;
                }
            }
            else
            {
                ViewBag.ErrorMessage = Resource.Please_Enter_Valid_Email ;
            }

            if (User.Identity.IsAuthenticated)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ViewBag.ErrorMessage });
            }
            else
            {
                return View(model);
            }

        }


        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult> PhoneForgotPassword()
        {
            ViewBag.ErrorMessage = null;
            if (User.Identity.IsAuthenticated)
            {
                LogoutAllSession();
                return RedirectToAction("PhoneForgotPassword");
            }

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<ActionResult> PhoneForgotPassword(ForgotPasswordPhoneViewModel model)
        {


            if (ModelState.IsValid)
            {
                var userData = await authService.GetUserByPhone(model.USER_PHONE, model.Country_Code);

                if (userData.Status)
                {

                    var Result = MessageRepository.SendOtpSmS("+" + model.Country_Code + model.USER_PHONE);

                    if (Result == true)
                    {
                        Session["ForgetCountryCode"] = model.Country_Code;
                        Session["ForgetMobileNumber"] = model.USER_PHONE;
                        TempData["VERIFICATION"] = "Pending";
                        TempData["VERIFICATION_Phone"] = "+" + model.Country_Code + model.USER_PHONE;
                        TempData["MobileVerificationSuccessMessage"] = Resource.an_Otp_message_has_been_sent_to_your_registered_mobile_number;
                        return RedirectToAction("PhoneOtpVerification", "Account");
                    }
                    else
                    {
                        return View(model);
                    }

                }
                else
                {
                    TempData["ForgotPasswordError"] = Resource.mobile_number_is_not_registered;
                }

            }

            return View(model);


        }



        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> ResendForgetPasswordVerificationOTP()
        {
            try
            {

                string MobileNumber = Session["VERIFICATION_Phone"]?.ToString();
                if (!string.IsNullOrEmpty(MobileNumber))
                {
                    var Result = MessageRepository.SendOtpSmS(MobileNumber);
                    TempData["MobileVerificationSuccessMessage"] = Resource.new_OTP_has_been_sent; //"new OTP has been sent !";
                }
                else
                {
                    TempData["MobileVerificationErroMessage"] = Resource.Session_expired;    //"Session expired!";
                }
                return RedirectToAction("MobileVerification", "Account");
            }
            catch (Exception ex)
            {
                TempData["MobileVerificationErroMessage"] = ex.Message;
            }

            return RedirectToAction("MobileVerification", "Account");

        }





        [AllowAnonymous]

        public async Task<ActionResult> PhoneOtpVerification()
        {
            return View();

        }

        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> PhoneOtpVerification(PhoneOtp model)
        {
            try
            {

                string ContryCode = Session["ForgetCountryCode"]?.ToString();
                string _MobileNumber = Session["ForgetMobileNumber"]?.ToString();

                if (!string.IsNullOrEmpty(ContryCode) && !string.IsNullOrEmpty(_MobileNumber))
                {
                    var Result = MessageRepository.VarifyOtp("+" + ContryCode + _MobileNumber, model.OTP);
                    if (Result.Status == true)
                    {

                        return RedirectToAction("ChangePassword", "Account");
                    }
                    else
                    {
                        TempData["MobileVerificationErroMessage"] = Resource.Invalid_OTP;
                    }
                }




            }
            catch (Exception ex)
            {
                return View(model);
            }
            return View(model);
        }




        [HttpGet]
        public async Task<ActionResult> ChangePassword()
        {


            //var UserDetails = await authService.GetUserByPhone(_MObileNumber);
            return View();

        }

        [HttpPost]
        public async Task<ActionResult> ChangePassword(PhoneResetPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                string ContryCode = Session["ForgetCountryCode"]?.ToString();
                string _MobileNumber = Session["ForgetMobileNumber"]?.ToString();

                if (!string.IsNullOrEmpty(ContryCode) && !string.IsNullOrEmpty(ContryCode))
                {

                    var userData = await authService.GetUserByPhone(_MobileNumber, ContryCode);
                    var result = await authService.ResetPasswordPhone(userData.Data["USER_ID"].ToString(), model.newpassword);
                    if (result.Status)
                    {
                        Session["ForgetCountryCode"] = "";
                        Session["ForgetMobileNumber"] = "";
                        ModelState.Clear();
                        TempData["Resetsuccess"] = Resource.Password_updated_successfully;
                        return View();
                    }
                    else
                    {
                        ModelState.Clear();
                        ModelState.AddModelError("", result.Message);
                        return View(model);
                    }
                }
                else
                {
                    return RedirectToAction("PhoneForgotPassword", "Account");
                }

            }
            else
            {
                return View(model);
            }


        }

        private void LogoutAllSession()
        {
            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
            TempData.Clear();
            if (HttpContext != null)
            {
                HttpContext.Request.Cookies.Clear();
            }

            HttpContext.GetOwinContext().Authentication.SignOut();
        }

        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> BusinessPhoneLogin(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
            {
                var user = await authService.GetUser(User.Identity.Name, FormRole.GENERAL_USER);
                if (user.Status)
                {
                    return Redirect("/UserAdmin#/userdashboard");
                    //return RedirectToAction("Dashboard", "BusinessAdmin");
                }
                else
                {
                    LogoutAllSession();
                    return RedirectToAction("BusinessLogin");
                }
            }
            return View(new PhoneLoginViewModel { ReturnUrl = returnUrl });
        }



        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> SuperAdminLogin()
        {
            if (User.Identity.IsAuthenticated)
            {
                if (UserIdentity.Role == "SUPERADMIN_USER")
                {
                    return RedirectToAction("Index", "SuperAdmin");
                }
                else
                {
                    LogoutAllSession();
                }
            }
            return View(new LoginViewModel { ReturnUrl = "" });
        }

        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> SuperAdminLogin(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            var loginresult = await authService.GetUser(model.USER_EMAIL, model.USER_PASSWORD, (int)FormRole.SUPERADMIN_USER, true);

            if (loginresult.Status)
            {
                var user = loginresult.Data;
                var claims = new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Email, user["USER_EMAIL"].ToString()),
                                                    new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    new Claim(ClaimTypes.Sid, user["Id"].ToString())
                                                    }, CookieAuthenticationDefaults.AuthenticationType);


                HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = model.REMEMBER_ME }, claims);
                return RedirectToAction("Index", "SuperAdmin");
            }
            else
            {
                ModelState.AddModelError("ERROR_MESSAGE", loginresult.Message);
            }

            return View(model);
        }


        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> Login(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
            {
                var user = await authService.GetUser(User.Identity.Name, FormRole.PUBLIC_USER);
                if (user.Status)
                {
                    return Redirect("/UserAdmin#/userdashboard");
                    //return RedirectToAction("Index", "UserAdmin");
                }
                else
                {
                    LogoutAllSession();
                    return RedirectToAction("Login", new { returnUrl });
                }
            }

            ViewBag.ReturnUrl = (string.IsNullOrEmpty(returnUrl)) ? "" : returnUrl;
            return View(new LoginViewModel { ReturnUrl = "" });
        }

        [AllowAnonymous]
        [HttpPost]
        //[ValidateAntiForgeryToken]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> BusinessLogin(LoginViewModel model, string returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var loginresult = await authService.GetUser(model.USER_EMAIL, model.USER_PASSWORD, (int)FormRole.GENERAL_USER, true);

            if (loginresult.Status)
            {
                var user = loginresult.Data;

                //var assignedData = JsonConvert.DeserializeObject<Dictionary<string, object>>(loginresult.Data["AssignedData"].ToString());

                string firstName = "";
                string lastName = "";

                if (!string.IsNullOrEmpty(user["FIRST_NAME"]?.ToString()))
                {
                    firstName = user["FIRST_NAME"]?.ToString();
                }

                if (!string.IsNullOrEmpty(user["LAST_NAME"]?.ToString()))
                {
                    lastName = user["LAST_NAME"]?.ToString();
                }

                var claims = new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Email, user["USER_EMAIL"].ToString()),
                                                    new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    new Claim(ClaimTypes.Sid, user["Id"].ToString()),
                                                    new Claim("FirstName", firstName),
                                                    new Claim("LastName", lastName),
                                                    new Claim("ProfilePhoto",(user["PROFILE_PHOTO_PATH"]?.ToString())??"")
                                                    //new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    }, CookieAuthenticationDefaults.AuthenticationType);


                HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = true }, claims);
                if (!string.IsNullOrEmpty(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                else
                {
                    if (!string.IsNullOrEmpty(Session["401ReturnUrl"]?.ToString()))
                    {
                        string temp = Session["401ReturnUrl"]?.ToString();
                        Session.Clear();
                        return Redirect(temp);
                    }
                }
                //return Redirect("/UserAdmin#/userdashboard");
                return RedirectToAction("Index", "UserAdmin");
            }
            else
            {
                ModelState.AddModelError("ERROR_MESSAGE", loginresult.Message);
                if (loginresult.Code == 5001)
                {
                    ViewBag.ResendVerificationLink = "Y";
                }

            }

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> ResendEmailVerificationLink(EmailSignUpViewModel model)
        {
            if (!string.IsNullOrEmpty(model.USER_EMAIL))
            {
                var userResult = await authService.GetUserByEmail(model.USER_EMAIL);

                if (userResult.Status)
                {
                    var tokenList = await authService.GetTokenListByUserId(userResult.Data["USER_ID"]?.ToString());

                    if (tokenList.Status)
                    {
                        DateTime CurrentTime = DateTimeUtility.Now();
                        DateTime PrevTime = DateTimeUtility.Now().AddHours(-2);

                        List<IDictionary<string, object>> tokenListData = tokenList.Data as List<IDictionary<string, object>>;

                        if (tokenListData.Any(x => Convert.ToDateTime(x["TOKEN_TIME"]?.ToString()) >= PrevTime && Convert.ToDateTime(x["TOKEN_TIME"]?.ToString()) <= CurrentTime))
                        {
                            tokenListData = tokenListData.Where(x => Convert.ToDateTime(x["TOKEN_TIME"]?.ToString()) >= PrevTime && Convert.ToDateTime(x["TOKEN_TIME"]?.ToString()) <= CurrentTime).ToList();

                            if (tokenListData.Count >= 3)
                            {
                                ViewBag.ErrorMessage = Resource.Limit_e_ceeded_for_requesting_verification_mail_Please_try_again_after_2_hours; //"Limit exceeded for requesting verification mail. Please try again after 2 hours.";
                                return View("BusinessLogin", new LoginViewModel() { USER_EMAIL = model.USER_EMAIL, ReturnUrl = "" });
                            }

                        }

                    }

                    var linkResult = await authService.sendActivationLink(userResult.Data["USER_ID"]?.ToString(), model.USER_EMAIL, FormRole.GENERAL_USER);

                    if (linkResult.Status)
                    {
                        TempData["VERIFICATION"] = "Pending";
                        TempData["VERIFICATION_EMAIL"] = model.USER_EMAIL;
                        return RedirectToAction("EmailVerification", "Account");
                    }
                    else
                    {
                        ViewBag.ErrorMessage = Resource.Verification_email_not_sent_Please_try_again_after_some_time; //"Verification email not sent. Please try again after some time.";
                        return View("BusinessLogin", new LoginViewModel() { USER_EMAIL = model.USER_EMAIL, ReturnUrl = "" });
                    }

                }
                else
                {
                    ViewBag.ErrorMessage = Resource.Please_enter_a_registered_email_Id_and_try_again; //"Please enter a registered email Id and try again!"; 
                    return View("BusinessLogin", new LoginViewModel() { USER_EMAIL = model.USER_EMAIL, ReturnUrl = "" });
                }

            }
            else
            {
                ViewBag.ErrorMessage = Resource.Please_refresh_page_and_try_to_login_again;//"Please refresh page and try to login again.";
                return View("BusinessLogin", new LoginViewModel() { USER_EMAIL = model.USER_EMAIL, ReturnUrl = "" });
            }

        }


        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> BusinessPhoneLogin(PhoneLoginViewModel model, string returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            //if (!string.IsNullOrEmpty(model.USER_PHONE)) { model.USER_PHONE = model.USER_PHONE.Trim().Replace(" ",""); }

            var loginresult = await authService.GetUserbyPhone(model.USER_PHONE, model.Country_Code, model.USER_PASSWORD, (int)FormRole.GENERAL_USER, true);

            if (loginresult.Status == false && loginresult.Data !=null && loginresult.Data["IS_PHONE_VERIFIED"].ToString() != "Y")
            { 
                Session["MobileNUmber"] = model.USER_PHONE;
                Session["CountryCode"] = model.Country_Code;

                TempData["LogInErrorMessage"] = Resource.Phone_is_not_verified; //"Phone is not verified";
            }

            if (loginresult.Status)
            {
                var user = loginresult.Data;

                //var assignedData = JsonConvert.DeserializeObject<Dictionary<string, object>>(loginresult.Data["AssignedData"].ToString());

                string firstName = "";
                string lastName = "";
                 
                if (!string.IsNullOrEmpty(user["FIRST_NAME"]?.ToString()))
                {
                    firstName = user["FIRST_NAME"]?.ToString();
                }

                if (!string.IsNullOrEmpty(user["LAST_NAME"]?.ToString()))
                {
                    lastName = user["LAST_NAME"]?.ToString();
                }

                if (string.IsNullOrEmpty(user["USER_EMAIL"]?.ToString()))
                {
                    TempData["USER_ID"] = user["USER_ID"].ToString();
                    return RedirectToAction("Enteryouremailaddress", "Account");
                }


                var claims = new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Email, user["USER_EMAIL"]?.ToString()),
                                                    new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    new Claim(ClaimTypes.Sid, user["Id"].ToString()),
                                                    new Claim("FirstName", firstName),
                                                    new Claim("LastName", lastName),
                                                    //new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    }, CookieAuthenticationDefaults.AuthenticationType);


                HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = model.REMEMBER_ME }, claims);

                //if (string.IsNullOrEmpty(user["USER_EMAIL"]?.ToString()))
                //{
                //    return RedirectToAction("Enteryouremailaddress", "Account");
                //}

                if (!string.IsNullOrEmpty(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return Redirect("/UserAdmin#/userdashboard");
                //return RedirectToAction("Dashboard", "BusinessAdmin");

                //Enteryouremailaddress
            }
            else
            {
                ModelState.AddModelError("ERROR_MESSAGE", loginresult.Message);
            }
            return View(model);
        }



        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> ResendvarificationCode()
        {
            if (User.Identity.IsAuthenticated)
            {
                var user = await authService.GetUser(User.Identity.Name, FormRole.GENERAL_USER);
                if (user.Status)
                {
                    return RedirectToAction("Dashboard", "UserAdmin");
                }
                else
                {
                    Logout();
                }
            }
            else
            {
                var USER_PHONE = Session["MobileNUmber"]?.ToString();
                var Country_Code = Session["CountryCode"]?.ToString();
                var user = await authService.GetOtpTime(USER_PHONE);







                if (user.Status)
                {
                    if ((user.Data["OtpSendTime"].ToString() == "" || user.Data["OtpSendTime"].ToString() ==null ) && (user.Data["OtpAttemptcount"].ToString() =="" && user.Data["OtpAttemptcount"].ToString() == ""))
                    {
                        var Result = MessageRepository.SendOtpSmS("+" + Country_Code + USER_PHONE);
                        if (Result == true)
                        {
                            await authService.SaveOtpTime(USER_PHONE);
                            Session["VarificationMobileNUmber"] = "+" + Country_Code + USER_PHONE;
                            Session["MobileNUmber"] = USER_PHONE;
                            TempData["VERIFICATION"] = "Pending";
                            TempData["VERIFICATION_Phone"] = "+" + Country_Code + USER_PHONE;
                            TempData["MobileVerificationSuccessMessage"] = Resource.an_Otp_message_has_been_sent_to_your_registered_mobile_number; // "an Otp message has been sent to your registered mobile number !";
                            return RedirectToAction("MobileVerification", "Account");
                        }
                    }
                    else
                    {
                        DateTime Otp_time = DateTime.Parse(user.Data["OtpSendTime"].ToString());
                        DateTime CurentDate = Otp_time.AddHours(2);

                        int RequestCount = int.Parse(user.Data["OtpAttemptcount"].ToString());

                        if (RequestCount < 3)
                        {
                            var Result = MessageRepository.SendOtpSmS("+" + Country_Code + USER_PHONE);
                            if (Result == true)
                            {
                                await authService.SaveOtpTime(USER_PHONE);
                                Session["VarificationMobileNUmber"] = "+" + Country_Code + USER_PHONE;
                                Session["MobileNUmber"] = USER_PHONE;
                                TempData["VERIFICATION"] = "Pending";
                                TempData["VERIFICATION_Phone"] = "+" + Country_Code + USER_PHONE;
                                TempData["MobileVerificationSuccessMessage"] = Resource.an_Otp_message_has_been_sent_to_your_registered_mobile_number; //"an Otp message has been sent to your registered mobile number !";
                                return RedirectToAction("MobileVerification", "Account");
                            }


                        }

                        else if (RequestCount >= 3 && CurentDate <= DateTime.Now)
                        {
                            var Result = MessageRepository.SendOtpSmS("+" + Country_Code + USER_PHONE);
                            if (Result == true)
                            {
                                await authService.UpdateOtpTimeAntAttempt(USER_PHONE);
                                Session["VarificationMobileNUmber"] = "+" + Country_Code + USER_PHONE;
                                Session["MobileNUmber"] = USER_PHONE;
                                TempData["VERIFICATION"] = "Pending";
                                TempData["VERIFICATION_Phone"] = "+" + Country_Code + USER_PHONE;
                                TempData["MobileVerificationSuccessMessage"] = Resource.an_Otp_message_has_been_sent_to_your_registered_mobile_number; //"an Otp message has been sent to your registered mobile number !";
                                return RedirectToAction("MobileVerification", "Account");
                            }

                        }
                        else
                        {
                            TempData["MobileVerificationErrorMessage"] = Resource.You_have_reached_maximum_limit_of_verification_SMS_please_try_after_2_Hrs;//"You have reached maximum limit of verification SMS please try after 2 Hrs.";

                            return RedirectToAction("BusinessPhoneLogin", "Account");
                        }

                    }



                    
                   
                    
                }
                else
                {
                    TempData["MobileVerificationErrorMessage"] = Resource.Some_thing_went_wrong_please_try_again_later; //"Some thing went wrong please try again later !";
                    return RedirectToAction("BusinessPhoneLogin", "Account");
                }

               
               
            }
            return View();
        }



        [AllowAnonymous]
        [HttpPost]
        public async Task<ActionResult> CheckPublicUserLogin()
        {
            if (!string.IsNullOrEmpty(User.Identity.Name))
            {
                var loginresult = await authService.GetUser(User.Identity.Name, FormRole.GENERAL_USER);

                if (loginresult.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Message = "Success" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = "Failed" }, JsonRequestBehavior.AllowGet);
                }

            }
            else
            {
                return Json(new AddUpdateDelete() { Status = false, Message = "Failed" }, JsonRequestBehavior.AllowGet);
            }

        }


        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> BusinessSignUp()
        {
            if (User.Identity.IsAuthenticated)
            {
                var user = await authService.GetUser(User.Identity.Name, FormRole.GENERAL_USER);
                if (user.Status)
                {
                    return RedirectToAction("Dashboard", "BusinessAdmin");
                }
                else
                {
                    Logout();
                }
            }

            if (!string.IsNullOrEmpty(TempData.Peek("401ReturnUrl")?.ToString()))
            {
                TempData.Keep("401ReturnUrl");
            }

            return View(new EmailSignUpViewModel() { IS_EXTERNAL_SIGNUP = false });
        }

        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> BusinessSignUp(EmailSignUpViewModel model)
        {
            TempData.Keep();
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!model.TERMS_ACCEPTED)
            {
                ModelState.AddModelError("TERMS_ACCEPTED",  Resource.Please_check_our_terms_and_conditions); //Please check our terms & conditions. //
                return View(model);
            }

            var userByEmail = await authService.GetUserByEmail(model.USER_EMAIL, (int)FormRole.GENERAL_USER);
            var userByID = await authService.GetUser(model.USER_NAME, FormRole.GENERAL_USER);

            string generalRoleId = ((int)FormRole.GENERAL_USER).ToString();

            if (!userByEmail.Status && !userByID.Status)
            {
                // Insert Data in User Master

                string encryptedPassword = Aes256CbcEncrypter.Encrypt(model.USER_PASSWORD);

                UserMaserModel userMaserModel = new UserMaserModel()
                {
                    USER_PHONE = "",
                    IS_ACTIVE = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
                    IS_EMAIL_VERIFIED = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
                    IS_PHONE_VERIFIED = "N",
                    IS_EXTERNAL_SIGNUP = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
                    PROFILE_STATUS = "PENDING",
                    SIGNUP_TYPE = (model.IS_EXTERNAL_SIGNUP) ? "GOOGLE" : "EMAIL",
                    USER_EMAIL = model.USER_EMAIL,
                    USER_PASSWORD = encryptedPassword,
                    USER_ID = model.USER_NAME,
                    ROLE_ID = generalRoleId
                };

                AddUpdateDelete result = await signupService.RegisterUser(userMaserModel.ToDictionary());

                if (!string.IsNullOrEmpty(TempData.Peek("401ReturnUrl")?.ToString()))
                {
                    Session["401ReturnUrl"] = TempData.Peek("401ReturnUrl")?.ToString();
                }


                // Business Account Creation START

                //BusinessAccountWebsiteModel businessModel = new BusinessAccountWebsiteModel()
                //{
                //    USER_ID = model.USER_NAME,
                //    COMPANY_PROFILE_STATUS = "N",
                //    COMPANY_CALENDAR_STATUS = "N",
                //    CURRENT_STEP = (model.IS_EXTERNAL_SIGNUP) ? "COMPANY PROFILE" : "REGISTRATION"
                //};

                PublicAccountModel businessModel = new PublicAccountModel()
                {
                    USER_ID = model.USER_NAME,
                    DATE_OF_BIRTH = null,
                    FIRST_NAME = model.FIRST_NAME,
                    LAST_NAME = model.LAST_NAME,
                    Preferred_language = "Traditional Chinese",
                };

                AddUpdateDelete publicResult = await publicUserService.CreatePublicUserAccount(businessModel);

                // Send Activation Link
                if (!model.IS_EXTERNAL_SIGNUP && publicResult.Status)
                {
                    var linkResult = await authService.sendActivationLink(model.USER_NAME, model.USER_EMAIL, FormRole.GENERAL_USER);

                    if (result.Status)
                    {
                        TempData["VERIFICATION"] = "Pending";
                        TempData["VERIFICATION_EMAIL"] = model.USER_EMAIL;
                        return RedirectToAction("EmailVerification", "Account");

                    }
                    else
                    {
                        ModelState.AddModelError("USER_NAME", result.Message);
                        return View(model);
                    }
                }
                else
                {

                    var result2 = await authService.GetUserByEmail(model.USER_EMAIL, 1);
                    if (result2.Status)
                    {
                        var user = result2.Data;
                        var claims = new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Email, user["USER_EMAIL"].ToString()),
                                                    new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    new Claim(ClaimTypes.Sid, user["Id"].ToString()),
                                                    //new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    }, CookieAuthenticationDefaults.AuthenticationType);

                        HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = false }, claims);

                        return RedirectToAction("Dashboard", "BusinessAdmin");
                    }
                    else
                    {
                        ModelState.AddModelError("USER_NAME", Resource.Unable_to_register_this_user);  //Unable to register this user 
                        return View(model);
                    }
                }


            }
            else
            {
                if (userByEmail.Status)
                {
                    ModelState.AddModelError("USER_EMAIL", Resource.Email_already_registered); //Email already registered
                }

                if (userByID.Status)
                {
                    ModelState.AddModelError("USER_NAME", Resource.User_name_is_already_taken);// User_name_is_already_taken
                }

                return View(model);
            }

        }

        [AllowAnonymous]
        [HttpGet]
        [OutputCache(NoStore = true, Location = System.Web.UI.OutputCacheLocation.None)]
        public async Task<ActionResult> BusinessSignUpPhone()
        {
            if (User.Identity.IsAuthenticated)
            {
                var user = await authService.GetUser(User.Identity.Name, FormRole.GENERAL_USER);
                if (user.Status)
                {
                    return RedirectToAction("Dashboard", "UserAdmin");
                }
                else
                {
                    Logout();
                }


            }
            return View(new PhoenSignUpViewModel() { IS_EXTERNAL_SIGNUP = false });
        }

        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> BusinessSignUpPhone(PhoenSignUpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!model.TERMS_ACCEPTED)
            {
                ModelState.AddModelError("TERMS_ACCEPTED", Resource.Please_check_our_terms_and_conditions);//Please check our terms & conditions.
                return View(model);
            }
            string phone = model.USER_PHONE.Trim().Replace(" ", "");
            var userByPhone = await authService.GetUserByPhone(phone, model.Country_Code, (int)FormRole.GENERAL_USER);
            var userByID = await authService.GetUser(model.USER_NAME, FormRole.GENERAL_USER);

            string generalRoleId = ((int)FormRole.GENERAL_USER).ToString();

            if (!userByPhone.Status && !userByID.Status)
            {
                // Insert Data in User Master

                string encryptedPassword = Aes256CbcEncrypter.Encrypt(model.USER_PASSWORD);

                UserMaserModel userMaserModel = new UserMaserModel()
                {
                    USER_EMAIL = "",
                    IS_ACTIVE = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
                    IS_EMAIL_VERIFIED = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
                    IS_PHONE_VERIFIED = "N",
                    IS_EXTERNAL_SIGNUP = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
                    PROFILE_STATUS = "PENDING",
                    SIGNUP_TYPE = (model.IS_EXTERNAL_SIGNUP) ? "Google" : "Phone",
                    Country_Code = model.Country_Code,
                    USER_PHONE = phone,
                    USER_PASSWORD = encryptedPassword,
                    USER_ID = model.USER_NAME,
                    ROLE_ID = generalRoleId
                };

                AddUpdateDelete result = await signupService.RegisterUser(userMaserModel.ToDictionary());
                if (!result.Status)
                {
                    ModelState.AddModelError("", result.Message);
                    return View(model);
                }


                PublicAccountModel businessModel = new PublicAccountModel()
                {
                    USER_ID = model.USER_NAME,
                    DATE_OF_BIRTH = null,
                    FIRST_NAME = model.FIRST_NAME,
                    LAST_NAME = model.LAST_NAME,
                    Preferred_language= "Traditional Chinese",
                };

                AddUpdateDelete publicResult = await publicUserService.CreatePublicUserAccount(businessModel);
                if (!publicResult.Status)
                {
                    ModelState.AddModelError("", publicResult.Message);
                    return View(model);
                }
                // Send Activation Link
                if (!model.IS_EXTERNAL_SIGNUP)
                {
                    var Result = MessageRepository.SendOtpSmS("+" + model.Country_Code + phone);

                    if (result.Status)
                    {

                        Session["VarificationMobileNUmber"] = "+" + model.Country_Code + phone;
                        Session["MobileNUmber"] = phone;
                        TempData["VERIFICATION"] = "Pending";
                        TempData["VERIFICATION_Phone"] = "+" + model.Country_Code + phone;
                        TempData["MobileVerificationSuccessMessage"] = Resource.an_Otp_message_has_been_sent_to_your_registered_mobile_number;
                        return RedirectToAction("MobileVerification", "Account");

                    }
                    else
                    {
                        ModelState.AddModelError("USER_NAME", result.Message);
                        return View(model);
                    }
                }
                else
                {

                    var result2 = await authService.GetUserByPhone(phone, "+" + model.Country_Code, 1);
                    if (result2.Status)
                    {
                        var user = result2.Data;
                        var claims = new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.MobilePhone, user["USER_PHONE"].ToString()),
                                                    new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    new Claim(ClaimTypes.Sid, user["Id"].ToString()),
                                                    //new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    }, CookieAuthenticationDefaults.AuthenticationType);

                        HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = false }, claims);

                        return RedirectToAction("Dashboard", "BusinessAdmin");
                    }
                    else
                    {
                        ModelState.AddModelError("USER_NAME", Resource.Unable_to_register_this_user); //Unable_to_register_this_user
                        return View(model);
                    }
                }


            }
            else
            {
                if (userByPhone.Status)
                {
                    ModelState.AddModelError("USER_PHONE", Resource.Phone_is_already_registered);//Phone is already registered
                }

                if (userByID.Status)
                {
                    ModelState.AddModelError("USER_PHONE", Resource.User_name_is_already_taken);//User name is already taken
                }

                return View(model);
            }

        }







        [AllowAnonymous]

        public async Task<ActionResult> MobileVerification()
        {
            return View();

        }

        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> MobileVerification(PhoneOtp model)
        {
            try
            {

                string MObileNumber = Session["VarificationMobileNUmber"]?.ToString();
                string _MObileNumber = Session["MobileNUmber"]?.ToString();

                if (!string.IsNullOrEmpty(MObileNumber) && !string.IsNullOrEmpty(_MObileNumber))
                {
                    var Result = MessageRepository.VarifyOtp(MObileNumber, model.OTP);
                    if (Result.Status == true)
                    {

                        ///var UserDetails = await authService.GetUserByPhone(_MObileNumber.Replace(" ", ""));

                        var _result = await authService.ChangePhoneVarificationStatus(_MObileNumber.Replace(" ", ""));


                        TempData["MobileVerificationSuccessMessage"] = Resource.Mobile_verification_completed_successfully;//Mobile verification completed successfully !
                        return RedirectToAction("BusinessPhoneLogin", "Account");
                    }
                    else
                    {
                        TempData["MobileVerificationErroMessage"] = Resource.Invalid_OTP;//invalid OTP !
                    }
                }




            }
            catch (Exception ex)
            {
                return View(model);
            }
            return View(model);
        }



        [AllowAnonymous]
        [HttpPost]
        [RedirectAntiforgeryValidationFailed]
        public async Task<ActionResult> ResendVerificationOTP()
        {
            try
            {

                string MobileNumber = Session["VarificationMobileNUmber"]?.ToString();
                if (!string.IsNullOrEmpty(MobileNumber))
                {
                    var Result = MessageRepository.SendOtpSmS(MobileNumber);
                    TempData["MobileVerificationSuccessMessage"] = Resource.new_OTP_has_been_sent; //"new OTP has been sent !";  
                }
                else
                {
                    TempData["MobileVerificationErroMessage"] = Resource.Session_expired;//"Session expired!";
                }
                return RedirectToAction("MobileVerification", "Account");
            }
            catch (Exception ex)
            {
                TempData["MobileVerificationErroMessage"] = ex.Message;
            }

            return RedirectToAction("MobileVerification", "Account");

        }





        //[AllowAnonymous]
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<ActionResult> SignUp(EmailSignUpViewModel model)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        return View(model);
        //    }

        //    if (!model.TERMS_ACCEPTED)
        //    {
        //        ModelState.AddModelError("TERMS_ACCEPTED", "Please check our terms & conditions.");
        //        return View(model);
        //    }

        //    var userByEmail = await authService.GetUserByEmail(model.USER_EMAIL, (int)FormRole.PUBLIC_USER);
        //    var userByID = await authService.GetUser(model.USER_NAME, FormRole.PUBLIC_USER);

        //    string PublicRoleId = ((int)FormRole.PUBLIC_USER).ToString();

        //    if (!userByEmail.Status && !userByID.Status)
        //    {
        //        // Insert Data in User Master

        //        UserMaserModel userMaserModel = new UserMaserModel()
        //        {
        //            USER_PHONE = "",
        //            IS_ACTIVE = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
        //            IS_EMAIL_VERIFIED = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
        //            IS_PHONE_VERIFIED = "N",
        //            IS_EXTERNAL_SIGNUP = (model.IS_EXTERNAL_SIGNUP) ? "Y" : "N",
        //            PROFILE_STATUS = "PENDING",
        //            SIGNUP_TYPE = (model.IS_EXTERNAL_SIGNUP) ? "GOOGLE" : "EMAIL",
        //            USER_EMAIL = model.USER_EMAIL,
        //            USER_PASSWORD = model.USER_PASSWORD,
        //            USER_ID = model.USER_NAME,
        //            ROLE_ID = PublicRoleId
        //        };

        //        AddUpdateDelete result = await signupService.RegisterUser(userMaserModel.ToDictionary());

        //        // Business Account Creation START
        //        PublicAccountModel businessModel = new PublicAccountModel()
        //        {
        //            USER_ID = model.USER_NAME,
        //            CURRENT_STEP = "PENDING"
        //        };

        //        AddUpdateDelete publicResult = await publicUserService.CreatePublicUserAccount(businessModel);

        //        // Send Activation Link

        //        if (!model.IS_EXTERNAL_SIGNUP)
        //        {
        //            var linkResult = await authService.sendActivationLink(model.USER_NAME, model.USER_EMAIL, FormRole.PUBLIC_USER);

        //            if (result.Status && publicResult.Status)
        //            {
        //                TempData["VERIFICATION"] = "Pending";
        //                TempData["VERIFICATION_EMAIL"] = model.USER_EMAIL;
        //                return RedirectToAction("EmailVerification", "Account", new { RoleId = 2 });

        //            }
        //            else
        //            {
        //                ModelState.AddModelError("USER_NAME", result.Message);
        //                return View(model);
        //            }
        //        }
        //        else
        //        {
        //            var result2 = await authService.GetUserByEmail(model.USER_EMAIL, 2);
        //            if (result2.Status)
        //            {
        //                var user = result2.Data;
        //                var claims = new ClaimsIdentity(new[] {
        //                                            new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
        //                                            new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
        //                                            new Claim(ClaimTypes.Email, user["USER_EMAIL"].ToString()),
        //                                            new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
        //                                            new Claim(ClaimTypes.Sid, user["Id"].ToString()),
        //                                            }, CookieAuthenticationDefaults.AuthenticationType);

        //                HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = false }, claims);

        //                return RedirectToAction("Index", "Useradmin");
        //            }
        //            else
        //            {
        //                ModelState.AddModelError("USER_NAME", "Unable to register this user.");
        //                return View(model);
        //            }
        //        }


        //    }
        //    else
        //    {
        //        if (userByEmail.Status)
        //        {
        //            ModelState.AddModelError("USER_EMAIL", "Email already registered");

        //        }

        //        if (userByID.Status)
        //        {
        //            ModelState.AddModelError("USER_NAME", "User name is already taken");
        //        }

        //        return View(model);
        //    }

        //}

        public async Task<ActionResult> EmailVerification(int RoleId = 4)
        {
            try
            {
                var data = await authService.GetUserByEmail(TempData.Peek("VERIFICATION_EMAIL").ToString(), RoleId);

                if (data.Data["IS_EMAIL_VERIFIED"].ToString() == "Y")
                {
                    if (RoleId == 2)
                    {
                        return RedirectToAction("Login");
                    }
                    return RedirectToAction("BusinessLogin");
                }

                ViewBag.VerificationEmail = TempData.Peek("VERIFICATION_EMAIL").ToString();
            }
            catch (Exception ex)
            {
                ViewBag.VerificationEmail = TempData.Peek("VERIFICATION_EMAIL");
            }

            return View();

        }




        [HttpPost]
        public ActionResult LogoutSuperAdmin()
        {
            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
            TempData.Clear();
            if (HttpContext != null)
            {
                HttpContext.Request.Cookies.Clear();
            }

            HttpContext.GetOwinContext().Authentication.SignOut();
            return RedirectToAction("SuperAdminLogin", new LoginViewModel { ReturnUrl = "" });
        }


        [HttpPost]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
            TempData.Clear();
            if (HttpContext != null)
            {
                HttpContext.Request.Cookies.Clear();
            }

            HttpContext.GetOwinContext().Authentication.SignOut();
            return RedirectToAction("BusinessLogin", new LoginViewModel { ReturnUrl = "" });
        }

        [HttpPost]
        public ActionResult LogoutPublicUser()
        {
            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
            TempData.Clear();
            if (HttpContext != null)
            {
                HttpContext.Request.Cookies.Clear();
            }

            HttpContext.GetOwinContext().Authentication.SignOut();
            return RedirectToAction("BusinessLogin", new LoginViewModel { ReturnUrl = "" });
        }



        public ActionResult AcessDenied()
        {

            return View();
        }


        public ActionResult InvalidUrl()
        {

            return View();
        }

        [HttpGet]
        public async Task<ActionResult> verification(string userName, string token, string role)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["failed"] = Resource.invalid_Request; //"invalid Request";
                return View();
            }

            var result = await authService.GetToken(token, userName);
            if (result.Status && (result.Data as IDictionary<string, object>)["IS_ACTIVE"]?.ToString() == "Y")
            {
                var tokeData = result.Data as IDictionary<string, object>;
                var _createdTime = tokeData["TOKEN_TIME"]?.ToString();

                DateTime createdTime;

                if (DateTime.TryParse(_createdTime, out createdTime))
                {

                    if (DateTimeUtility.Now().Subtract(createdTime).TotalHours > 24)
                    {
                        TempData["failed"] = Resource.Email_Activation_Link_Expired;//Email_Activation_Link_Expired
                        return View();
                    }
                    var verificationResult = await authService.UserVerification(token, userName);
                    if (verificationResult.Status)
                    {
                        TempData["success"] = Resource.Email_verification_successful; //Email_verification_successful
                        if (role == "GENERAL_USER")
                        {
                            int affectedRows = await sqlFunction.ExecuteSqlCommandQuery("update USER_MASTER_1915 set CURRENT_STEP = 'COMPANY PROFILE' where USER_ID = N'" + userName + "'");
                            return View();
                        }

                        return View();
                    }
                    else
                    {
                        TempData["failed"] = verificationResult.Message;
                        return View();
                    }
                }
                else
                {
                    TempData["failed"] = Resource.Invalid_Token; //"Invalid Token";
                    return View();
                }
            }
            else
            {
                TempData["failed"] = Resource.Invalid_activation_link;//"Invalid activation link!";
                return View();
            }
        }

        [HttpGet]
        public async Task<ActionResult> resetpassword(string token)
        {


            ResetPasswordViewModel model = new ResetPasswordViewModel() { token = token };
            if (string.IsNullOrEmpty(token))
            {
                TempData["failed"] = Resource.invalid_Request; //"Invalid Request";
                //return View(model);
                return RedirectToAction("InvalidUrl");
            }
            var result = await authService.GetToken(token);

            if (result.Status == true)
            {
                if (result.Data["IS_ACTIVE"] != "YES")
                {
                    TempData["failed"] = Resource.invalid_Request; //"Invalid Request!";
                    return RedirectToAction("InvalidUrl");
                }

                if (result.Status && (result.Data as IDictionary<string, object>)["IS_ACTIVE"]?.ToString() == "YES")
                {
                    var tokeData = result.Data as IDictionary<string, object>;
                    var _createdTime = tokeData["TOKEN_TIME"]?.ToString();
                    DateTime createdTime;
                    if (DateTime.TryParse(_createdTime, out createdTime))
                    {

                        if (DateTimeUtility.Now().Subtract(createdTime).TotalHours > 24)
                        {
                            //TempData["failed"] = "Reset Password Link Expired!";
                            //return View(model);
                            TempData["failed"] = Resource.invalid_Request;//"Invalid Request!";
                            return RedirectToAction("InvalidUrl");
                        }

                        return View(model);
                    }
                    else
                    {
                        //TempData["failed"] = "Invalid Token!";
                        //return View(model);

                        TempData["failed"] = Resource.invalid_Request; //"Invalid Request!";
                        return RedirectToAction("InvalidUrl");
                    }
                }
                else
                {
                    TempData["failed"] = Resource.invalid_Request;//"Invalid Request !";
                    return RedirectToAction("InvalidUrl");
                }
            }
            else
            {
                TempData["failed"] = Resource.invalid_Request;//"Invalid Request !";
                return RedirectToAction("InvalidUrl");
            }


        }

        [HttpPost]
        public async Task<ActionResult> resetpassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var result = await authService.GetToken(model.token);
            if (result.Data["IS_ACTIVE"] != "YES")
            {
                TempData["failed"] = Resource.Reset_password_link_expired;//"Reset password link expired!";
            }

            if (result.Status && (result.Data as IDictionary<string, object>)["IS_ACTIVE"]?.ToString() == "YES")
            {
                var tokeData = result.Data as IDictionary<string, object>;
                var _createdTime = tokeData["TOKEN_TIME"]?.ToString();
                DateTime createdTime;
                if (DateTime.TryParse(_createdTime, out createdTime))
                {

                    if (DateTimeUtility.Now().Subtract(createdTime).TotalHours > 24)
                    {
                        TempData["failed"] = Resource.Reset_password_link_expired;//"Reset password link expired!";
                    }
                    result = await authService.ResetPassword(model.token, result.Data["USER_ID"].ToString(), model.newpassword);
                    if (result.Status)
                    {
                        ModelState.Clear();
                        TempData["Resetsuccess"] = Resource.Reset_password_link_expired;//"Password updated successfully!";
                    }
                    else
                    {
                        ModelState.Clear();
                        ModelState.AddModelError("", result.Message);
                    }
                }
                else
                {
                    ModelState.Clear();
                    TempData["failed"] = Resource.Reset_password_link_expired; //"Invalid activation link!";
                }
            }
            else
            {
                ModelState.Clear();
                TempData["failed"] = Resource.Invalid_activation_link;//"Invalid activation link!";
            }
            return View(model);
        }


        #region External Login
        [HttpPost]

        public dynamic ExternalSignIn(string returnUrl = "/", string provider = "", string userType = "")
        {

            if (provider == "Google")
            {
                HttpContext.GetOwinContext().Authentication.Challenge(new AuthenticationProperties
                { RedirectUri = Url.Action("GoogleLoginCallback", "Account", new { ReturnUrl = returnUrl, UserType = userType }) }, "Google");

            }
            if (provider == "Facebook")
            {
                HttpContext.GetOwinContext().Authentication.Challenge(new AuthenticationProperties
                { RedirectUri = Url.Action("GoogleLoginCallback", "Account", new { ReturnUrl = returnUrl, UserType = userType }) }, "Facebook");
            }
            return null;

        }

        [AllowAnonymous]
        public async Task<ActionResult> GoogleLoginCallback(string returnUrl, string userType = "")
        {
            var claimsPrincipal = HttpContext.User.Identity as ClaimsIdentity;
            var loginInfo = GoogleLoginViewModel.GetLoginInfo(claimsPrincipal);
            if (loginInfo == null)
            {
                TempData["TmpMsg"] = new AddUpdateDelete() { Status = false, Message = Resource.External_login_failed };
                return RedirectToAction("Login");
            }

            var result = await authService.GetUserByEmail(loginInfo.emailaddress, Convert.ToInt32(userType));
            if (result.Status)
            {
                var user = result.Data;
                var claims = new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Name,user["USER_ID"].ToString()),
                                                    new Claim(ClaimTypes.Email, user["USER_EMAIL"].ToString()),
                                                    new Claim(ClaimTypes.Role, user["ROLE_NAME"].ToString()),
                                                    new Claim(ClaimTypes.Sid, user["Id"].ToString()),
                                                    }, CookieAuthenticationDefaults.AuthenticationType);

                HttpContext.GetOwinContext().Authentication.SignIn(new AuthenticationProperties { IsPersistent = false }, claims);
                if (returnUrl == "/")
                {
                    if (user["ROLE_NAME"].ToString() == "PUBLIC_USER")
                    {
                        return RedirectToAction("Index", "Useradmin");
                    }
                    else
                    {
                        return RedirectToAction("Dashboard", "BusinessAdmin");
                    }
                }
                else
                {
                    if (returnUrl.Contains("$"))
                    {
                        return Redirect(returnUrl.Replace("$", "&"));
                    }
                    else
                    {
                        return Redirect(returnUrl);
                    }

                }

            }
            else
            {
                // register user
                if (userType == "1")
                {
                    return View("BusinessSignUp", new EmailSignUpViewModel() { IS_EXTERNAL_SIGNUP = true, TERMS_ACCEPTED = false, USER_EMAIL = loginInfo.emailaddress, ReturnUrl = returnUrl });
                }
                else
                {
                    return View("SignUp", new EmailSignUpViewModel() { IS_EXTERNAL_SIGNUP = true, TERMS_ACCEPTED = false, USER_EMAIL = loginInfo.emailaddress, ReturnUrl = returnUrl });
                }
            }
        }

        #endregion

        #region Helpers
        // Used for XSRF protection when adding external logins
        private const string XsrfKey = "XsrfId";

        private IAuthenticationManager AuthenticationManager
        {
            get
            {
                return HttpContext.GetOwinContext().Authentication;
            }
        }

        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }


        //[PublicAuthorize(Roles = "PUBLIC_USER,GENERAL_USER")]
        public ActionResult Enteryouremailaddress()
        {
            var username = TempData["USER_ID"] as string;
            TempData.Keep();
            return View(new UpdateUserEmailModel() { UserName = username });
        }

        [HttpPost]
        public async Task<ActionResult> Enteryouremailaddress(UpdateUserEmailModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                string USER_ID = model.UserName;

                var result = await authService.CheckEmailAddressExists(model.Email, USER_ID);


                if (result.Status == true)
                {

                    var linkResult = await authService.sendEmailVarificationLink(USER_ID, model.Email);

                    if (linkResult.Status)
                    {
                        TempData.Clear();
                        TempData["VERIFICATION"] = "Pending";
                        TempData["VERIFICATION_EMAIL"] = model.Email;

                        TempData["UpdateEmailSussess"] = Resource.varification_email_has_been_sent_to+" " + model.Email + " "+ Resource.please_fallow_instructions;

                        model.Email = "";
                        return View(model);
                        //return RedirectToAction("EmailVerification", "Account");

                    }
                    else
                    {
                        ModelState.AddModelError("USER_NAME", linkResult.Message);
                        return View(model);
                    }

                    //TempData["UpdateEmailSussess"] = "Email address updated succesfully !";
                    //return Redirect("/UserAdmin#/userdashboard");
                }
                else
                {
                    TempData["UpdateEmailFailure"] = Resource.Email_already_registered;    //"Email address is already in use !";

                    return View(model);
                }


            }
            catch (Exception ex)
            {
                return View(model);
            }
        }


        [HttpGet]
        public async Task<ActionResult> VerifiyEmailaddress(string userName, string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["failed"] = Resource.invalid_Request; //"Invalid Request";
                return View();
            }

            var result = await authService.GetToken(token, userName);
            if (result.Status && (result.Data as IDictionary<string, object>)["IS_ACTIVE"]?.ToString() == "Y")
            {
                var tokeData = result.Data as IDictionary<string, object>;
                var _createdTime = tokeData["TOKEN_TIME"]?.ToString();
                string Email = tokeData["EMAIL"]?.ToString();

                DateTime createdTime;

                if (DateTime.TryParse(_createdTime, out createdTime))
                {

                    if (DateTimeUtility.Now().Subtract(createdTime).TotalHours > 24)
                    {
                        TempData["failed"] = Resource.Email_Activation_Link_Expired; //"Email Activation Link Expired!";
                        return View();
                    }
                    var verificationResult = await authService.UserVerification(token, userName);
                    if (verificationResult.Status)
                    {
                        TempData["success"] = Resource.Email_verification_successful;//"Email verification successfull.";

                        var Result = await authService.UpdateUserEmailAddress(Email, userName);

                        return View();

                    }
                    else
                    {
                        TempData["failed"] = verificationResult.Message;
                        return View();
                    }
                }
                else
                {
                    TempData["failed"] = Resource.Invalid_Token; //"Invalid Token";
                    return View();
                }
            }
            else
            {
                TempData["failed"] = Resource.Invalid_activation_link; //"Invalid activation link!";
                return View();
            }
        }



        [HttpGet]
        public async Task<ActionResult> sessionerror()
        {
            return View();
        }



        internal class ChallengeResult : HttpUnauthorizedResult
        {
            public ChallengeResult(string provider, string redirectUri)
                : this(provider, redirectUri, null)
            {
            }

            public ChallengeResult(string provider, string redirectUri, string userId)
            {
                LoginProvider = provider;
                RedirectUri = redirectUri;
                UserId = userId;
            }

            public string LoginProvider { get; set; }
            public string RedirectUri { get; set; }
            public string UserId { get; set; }

            public override void ExecuteResult(ControllerContext context)
            {
                var properties = new AuthenticationProperties { RedirectUri = RedirectUri };
                if (UserId != null)
                {
                    properties.Dictionary[XsrfKey] = UserId;
                }
                context.HttpContext.GetOwinContext().Authentication.Challenge(properties, LoginProvider);
            }
        }
        #endregion


        #region identity
        private ClaimsIdentity Getidentity(IDictionary<string, object> login, int Id, IDictionary<string, object> applicationUser, string role, string token, string localId, string IsTutor, string IsTherapist, string picture = "")
        {
            //var auth = new Firebase.Auth.FirebaseAuthProvider(new FirebaseConfig(ApiKey));
            //var ab =  auth.SignInWithEmailAndPasswordAsync(model.Email, model.Password.ToString());
            //string token = ab.FirebaseToken;
            //var loggedInuser = ab.User;




            return new ClaimsIdentity(new[] {
                                                    new Claim(ClaimTypes.NameIdentifier, ""),
                                                    new Claim
                                                      ("http://schemas.microsoft.com/accesscontrolservice/2010/07/claims/identityprovider",
                                                                 "ASP.NET Identity",
                                                                 "http://www.w3.org/2001/XMLSchema#string"),
                                                    new Claim(ClaimTypes.Name,login["username"]?.ToString()),
                                                    new Claim(ClaimTypes.Email, login["email"]?.ToString()),
                                                    new Claim(ClaimTypes.Role, role),
                                                    new Claim(ClaimTypes.UserData,JsonConvert.SerializeObject(applicationUser)),
                                                    new Claim(ClaimTypes.Authentication, token),
                                                    new Claim(ClaimTypes.PrimarySid, localId),
                                                    new Claim(ClaimTypes.Sid, Id.ToString()),
                                                    new Claim
                                                      ("http://schemas.microsoft.com/accesscontrolservice/2010/07/claims/istutor",
                                                                 IsTutor,
                                                                 "http://www.w3.org/2001/XMLSchema#string"),
                                                    new Claim
                                                      ("http://schemas.microsoft.com/accesscontrolservice/2010/07/claims/istherapist",
                                                                 IsTherapist,
                                                                 "http://www.w3.org/2001/XMLSchema#string"),
                                                    new Claim
                                                      ("http://schemas.microsoft.com/accesscontrolservice/2010/07/claims/picture",
                                                                 picture,
                                                                 "http://www.w3.org/2001/XMLSchema#string")
                                               }, CookieAuthenticationDefaults.AuthenticationType);
        }

        #endregion

    }
}