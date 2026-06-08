using AutoMapper.Configuration;
using Barrway.Configuration;
using Barrway.DTO.APIModels.Company;
using Barrway.DTO.APIModels.Dashboard;
using Barrway.DTO.APIModels.SearchAPI;
using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.DTO.Paypal;
using Barrway.DTO.Paypal.Requests;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Service.Repository;
using Barrway.Utility.Common;
using DocumentFormat.OpenXml.Features;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Packaging;
using Hangfire;
using Microsoft.AspNet.SignalR.Messaging;
using Newtonsoft.Json;
using NLog;
using Stripe;
using Swashbuckle.Swagger;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.PeerToPeer;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.Description;
using static ClosedXML.Excel.XLPredefinedFormat;
using System.Configuration;

namespace Barrway.Controllers.API.v1
{
    [AllowAnonymous]
    public class StripeWebhooksController : ApiController
    {
        private readonly IBusinessUserService _businessUserService;
        private readonly IMasterService _masterService;
        private readonly ISqlFunction _sqlFunction;
        private readonly IPublicUserService _publicUserService;
        private readonly PayPalClientApi _paypalClient;

        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        //private const string endpointSecret = "whsec_c8700430c2e5ac4ae0c7ce7fb542783e8ace603bcc7e78f7158f3eec7af61e4c"; // for local testing
        //private const string endpointSecret = "whsec_3WOVFPpslJUDDwzLGRkCP4ZCrb80Zpxs"; // for live
        private string endpointSecret;

        public StripeWebhooksController(IBusinessUserService businessUserService, IMasterService masterService, ISqlFunction sqlFunction, IPublicUserService publicUserService)
        {
            _businessUserService = businessUserService;
            _masterService = masterService;
            _sqlFunction = sqlFunction;
            _publicUserService = publicUserService;
            endpointSecret = ConfigurationManager.AppSettings["StripeWebhookSecret"]?.ToString();
        }

        private async Task<string> ReadRequestBody()
        {
            string requestBody = await Request.Content.ReadAsStringAsync();
            return requestBody;
        }

        [HttpPost]
        [Route("api/StripeWebhooks")]
        [AllowAnonymous]
        public async Task<IHttpActionResult> Index()
        {
            var json = await ReadRequestBody();
            var headers = Request.Headers;

            Dictionary<string, string> headersDictionary = Request.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value));

            try
            {
                logger.Info("webhook called stripe:" + endpointSecret);

                var stripeEvent = EventUtility.ConstructEvent(json,
                    headersDictionary["Stripe-Signature"], endpointSecret);

                logger.Info(stripeEvent.Type.ToString());

                if (stripeEvent.Type == Events.InvoiceCreated)
                {
                    var invoice = stripeEvent.Data.Object as Invoice;
                    await HandleInvoiceCreated(invoice);
                }
                else if (stripeEvent.Type == Events.InvoicePaid)
                {
                    var invoice = stripeEvent.Data.Object as Invoice;
                    await HandlePaymentSuccess(invoice);
                }
                else if (stripeEvent.Type == Events.InvoicePaymentFailed)
                {
                    var invoice = stripeEvent.Data.Object as Invoice;
                    await HandlePaymentFailure(invoice);
                }
                else if (stripeEvent.Type == Events.CustomerSubscriptionDeleted)
                {
                    var subscription = stripeEvent.Data.Object as Stripe.Subscription;
                    await HandleSubscriptionCancelation(subscription);
                }
                else if (stripeEvent.Type == Events.CustomerSubscriptionCreated)
                {
                    var subscription = stripeEvent.Data.Object as Stripe.Subscription;
                    await HandleSubscriptionCreated(subscription);
                }
            }
            catch (StripeException e)
            {
                return BadRequest(); // Invalid payload or signature
            }
            catch (Exception ex)
            {
                return InternalServerError(); // Handle other errors
            }

            return Ok();
        }

        private async Task<AddUpdateDelete> HandlePaymentSuccess(Invoice invoice)
        {
            string CustomerId = invoice.CustomerId;
            string SubscriptionId = invoice.SubscriptionId;
            string Username = "";

            try
            {
                var subscriptionService = new SubscriptionService();
                var subscription = subscriptionService.Get(SubscriptionId);

                //var AllOrders = (await _businessUserService.GetUserAllOrderBySubscriptionId(SubscriptionId)).Data as List<IDictionary<string, object>>;
                var orderRaw = await _businessUserService.GetUserActiveOrderBySubscriptionId(SubscriptionId);
                var OrderDetails = orderRaw.Data as IDictionary<string, object>;

                if (OrderDetails == null)
                {
                    var metaData = JsonConvert.DeserializeObject<IDictionary<string, object>>(subscription.Metadata["Data"]);
                    orderRaw = await _businessUserService.GetSingleBusinessOrder(metaData["OrderNo"]?.ToString());
                    OrderDetails = orderRaw.Data as IDictionary<string, object>;
                }

                if (OrderDetails == null)
                {
                    return new AddUpdateDelete();
                }

                //BusinessOrderModel ReferecenceOrderDetails = JsonConvert.DeserializeObject<BusinessOrderModel>(JsonConvert.SerializeObject(OrderDetails));

                var paymentHistory = await _businessUserService.GetCompanyPaymentHistoryByOrderId(OrderDetails["ORDER_NO"]?.ToString());

                Username = OrderDetails["USER_ID"]?.ToString();

                string OrderNo = "";
                bool isMonthly = (OrderDetails["IS_MONTHLY"] == "Y") ? true : false;
                BusinessOrderModel order = new BusinessOrderModel();

                // --------------- previous subscription cancellation module ------------------- //

                var ActiveOrder = (await _businessUserService.GetUserActiveOrder(Username)).Data as IDictionary<string, object>;

                if (ActiveOrder != null)
                {
                    string paypalSubscriptionId = "";
                    string stripeSubscriptionId = "";

                    try
                    {
                        if (!string.IsNullOrEmpty(ActiveOrder["PAYPAL_SUBSCRIPTION_ID"]?.ToString()))
                        {
                            paypalSubscriptionId = ActiveOrder["PAYPAL_SUBSCRIPTION_ID"]?.ToString();
                        }

                        if (!string.IsNullOrEmpty(ActiveOrder["STRIPE_SUBSCRIPTION_ID"]?.ToString()))
                        {
                            stripeSubscriptionId = ActiveOrder["STRIPE_SUBSCRIPTION_ID"]?.ToString();
                        }
                    }
                    catch (Exception ex) { };

                    if (paypalSubscriptionId == SubscriptionId || stripeSubscriptionId == SubscriptionId)
                    {
                        // payment is for the current subscription no need to cancel the subscription
                    }
                    else
                    {
                        // payment is for a new subscription, new subscription is activated, need to cancel the subscription
                        try
                        {
                            if (ActiveOrder["PAYMENT_TYPE"]?.ToString() == "STRIPE")
                            {
                                // cancel stripe subscription
                                string OldSubscriptionId = ActiveOrder["STRIPE_SUBSCRIPTION_ID"]?.ToString();

                                if (!string.IsNullOrEmpty(OldSubscriptionId))
                                {
                                    var currentSubscription = subscriptionService.Get(OldSubscriptionId);

                                    if (currentSubscription.Status != SubscriptionStatuses.Canceled)
                                    {
                                        var cancelSubscription = await subscriptionService.CancelAsync(OldSubscriptionId);

                                        // Check the status of the PaymentIntent
                                        if (subscription.Status == "canceled")
                                        {
                                            //subscription cancelled
                                        }
                                        else
                                        {
                                            //subscription not cancelled
                                        }
                                    }


                                }

                            }
                            else
                            {
                                string OldSubscriptionId = ActiveOrder["PAYPAL_SUBSCRIPTION_ID"]?.ToString();

                                if (!string.IsNullOrEmpty(OldSubscriptionId))
                                {
                                    var response = await _paypalClient.GetAuthorizationRequest();
                                    _paypalClient.SetToken(response.access_token);

                                    var cancelSubscriptionResult = await _paypalClient.CancelSubscription(SubscriptionId, new SubscriptionStatusChangeRequest()
                                    {
                                        reason = "New subscription activated."
                                    });

                                    // Check the status of the PaymentIntent
                                    if (cancelSubscriptionResult)
                                    {
                                        //subscription cancelled
                                    }
                                    else
                                    {
                                        //subscription not cancelled
                                    }
                                }

                            }
                        }
                        catch (Exception ex)
                        {

                        }

                    }
                }
                
                // -------------- end subscription cancellation --------------- //

                if (paymentHistory.Status)
                {
                    // First payment response is already recorded
                    // cancel ReferecenceOrderDetails.ORDER_NO subscription
                    // Need to create a new order with payment history

                    order = new BusinessOrderModel()
                    {
                        PAYMENT_TYPE = "STRIPE",
                        PACKAGE_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                        BOOKING_SESSION_COMPANY = OrderDetails["BOOKING_SESSION_COMPANY"]?.ToString(),
                        CALENDAR_AVAILABLE = OrderDetails["CALENDAR_AVAILABLE"]?.ToString(),
                        COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                        IS_MONTHLY = OrderDetails["IS_MONTHLY"]?.ToString(),
                        PLAN_DESCRIPTION = OrderDetails["PLAN_DESCRIPTION"]?.ToString(),
                        PLAN_NAME = OrderDetails["PLAN_NAME"]?.ToString(),
                        SESSION_MONTH_COMPANY = OrderDetails["SESSION_MONTH_COMPANY"]?.ToString(),
                        VALIDITY_MONTHS = (isMonthly) ? 1 : 12,
                        VALID_TILL = (isMonthly) ? System.DateTime.Now.AddMonths(1).ToString("yyyy-MM-dd HH:mm") : System.DateTime.Now.AddYears(1).ToString("yyyy-MM-dd HH:mm"),
                        ORDER_PRICE = Convert.ToDouble(invoice.AmountPaid) / 100,
                        UPGRADE_PACKAGE_ADJUSTMENT = 0,
                        ORDER_QTY = 1,
                        TRANSACTION_FEE = Convert.ToDouble(OrderDetails["TRANSACTION_FEE"]?.ToString()),
                        USER_ID = Username,
                        PAYMENT_ID = invoice.PaymentIntentId,
                        PAYMENT_STATUS = "complete",
                        ADMIN_AVAILABLE = OrderDetails["ADMIN_AVAILABLE"]?.ToString(),
                        COMPANY_AVAILABLE = OrderDetails["COMPANY_AVAILABLE"]?.ToString(),
                        IS_ACTIVE = "Y",
                        IS_FREE_PLAN = "N",
                        CHANGE_TYPE = "RENEW",
                        PAYMENT_DATE = DateTimeUtility.Now(),
                        PAYPAL_SUBSCRIPTION_ID = null,
                        STRIPE_SUBSCRIPTION_ID = SubscriptionId,
                        PROMOTION_CODE = "",
                    };

                    var result = await _masterService.CreateBusinessOrder(order);

                    OrderNo = result.Data;

                }
                else
                {
                    // First payment response is not yet recorded
                    // need to update the existing order and create a new payment history

                    order = new BusinessOrderModel()
                    {
                        PAYMENT_TYPE = "STRIPE",
                        PACKAGE_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                        BOOKING_SESSION_COMPANY = OrderDetails["BOOKING_SESSION_COMPANY"]?.ToString(),
                        CALENDAR_AVAILABLE = OrderDetails["CALENDAR_AVAILABLE"]?.ToString(),
                        COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                        IS_MONTHLY = OrderDetails["IS_MONTHLY"]?.ToString(),
                        PLAN_DESCRIPTION = OrderDetails["PLAN_DESCRIPTION"]?.ToString(),
                        PLAN_NAME = OrderDetails["PLAN_NAME"]?.ToString(),
                        SESSION_MONTH_COMPANY = OrderDetails["SESSION_MONTH_COMPANY"]?.ToString(),
                        VALIDITY_MONTHS = (isMonthly) ? 1 : 12,
                        VALID_TILL = (isMonthly) ? System.DateTime.Now.AddMonths(1).ToString("yyyy-MM-dd HH:mm") : System.DateTime.Now.AddYears(1).ToString("yyyy-MM-dd HH:mm"),
                        ORDER_PRICE = Convert.ToDouble(invoice.AmountPaid) / 100,
                        UPGRADE_PACKAGE_ADJUSTMENT = 0,
                        ORDER_QTY = 1,
                        TRANSACTION_FEE = Convert.ToDouble(OrderDetails["TRANSACTION_FEE"]?.ToString()),
                        USER_ID = Username,
                        PAYMENT_ID = invoice.PaymentIntentId,
                        PAYMENT_STATUS = "complete",
                        ADMIN_AVAILABLE = OrderDetails["ADMIN_AVAILABLE"]?.ToString(),
                        COMPANY_AVAILABLE = OrderDetails["COMPANY_AVAILABLE"]?.ToString(),
                        IS_ACTIVE = "Y",
                        IS_FREE_PLAN = "N",
                        CHANGE_TYPE = "RENEW",
                        PAYMENT_DATE = DateTimeUtility.Now(),
                        PAYPAL_SUBSCRIPTION_ID = null,
                        STRIPE_SUBSCRIPTION_ID = SubscriptionId,
                        PROMOTION_CODE = "",
                    };
                    OrderNo = OrderDetails["ORDER_NO"]?.ToString();

                }

                string query = $@"update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{OrderNo}' and USER_ID = '{Username}';
                                    update BUSINESS_ORDER_MASTER_1970 set STRIPE_SUBSCRIPTION_ID = '{SubscriptionId}', PAYMENT_STATUS = 'complete', PAYMENT_ID = '{invoice.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'Y' where ORDER_NO = '{OrderNo}';
                                    update USER_MASTER_1915 set PAYPAL_SUBSCRIPTION_ID = null, STRIPE_SUBSCRIPTION_ID = '{SubscriptionId}', STRIPE_DEFAULT_PAYMENT_METHOD_ID = '{subscription.DefaultPaymentMethodId}', STRIPE_CUSTOMER_ID = '{CustomerId}' where USER_ID = '{Username}';";
                var updateResult = await _sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = OrderNo,
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = JsonConvert.SerializeObject(invoice)
                };

                var result2 = await _masterService.CreatePaymentTracker(tracker);

                CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                {
                    PAYMENT_ID = invoice.PaymentIntentId,
                    PLAN_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                    COMPANY_ID = order.COMPANY_ID,
                    HKD = order.ORDER_PRICE,
                    PAYMENT_STATUS = "complete",
                    PAYMENT_METHOD = "Card",
                    PAYMENT_DESCRIPTION = order.PLAN_NAME + "/" + order.PLAN_DESCRIPTION,
                    PAYMENT_DATE = Convert.ToDateTime(order.PAYMENT_DATE),
                    ORDER_ID = OrderNo
                };

                var resultPaymentHistory = await _masterService.CreateCompanyPaymentHistory(paymentHistoryModel);
            }
            catch (Exception ex)
            {

            }
            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandlePaymentFailure(Invoice invoice)
        {
            string CustomerId = invoice.CustomerId;
            string SubscriptionId = invoice.SubscriptionId;
            string Username = "";

            var subscriptionService = new SubscriptionService();
            var subscription = await subscriptionService.GetAsync(SubscriptionId);

            //var AllOrders = (await _businessUserService.GetUserAllOrderBySubscriptionId(SubscriptionId)).Data as List<IDictionary<string, object>>;

            var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;

            if (OrderDetails == null)
            {
                var metaData = JsonConvert.DeserializeObject<IDictionary<string, object>>(subscription.Metadata["Data"]);
                OrderDetails = (await _businessUserService.GetSingleBusinessOrder(metaData["OrderNo"]?.ToString())).Data as IDictionary<string, object>;
            }

            //BusinessOrderModel ReferecenceOrderDetails = JsonConvert.DeserializeObject<BusinessOrderModel>(JsonConvert.SerializeObject(OrderDetails));

            var paymentHistory = await _businessUserService.GetCompanyPaymentHistoryByOrderId(OrderDetails["ORDER_NO"]?.ToString());

            Username = OrderDetails["USER_ID"]?.ToString();

            string OrderNo = "";
            bool isMonthly = (OrderDetails["IS_MONTHLY"]?.ToString() == "Y") ? true : false;
            BusinessOrderModel order = new BusinessOrderModel();

            if (paymentHistory.Status)
            {
                // First payment response is already recorded
                // Need to create a new order with payment history

                order = new BusinessOrderModel()
                {
                    PAYMENT_TYPE = "STRIPE",
                    PACKAGE_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                    BOOKING_SESSION_COMPANY = OrderDetails["BOOKING_SESSION_COMPANY"]?.ToString(),
                    CALENDAR_AVAILABLE = OrderDetails["CALENDAR_AVAILABLE"]?.ToString(),
                    COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                    IS_MONTHLY = OrderDetails["IS_MONTHLY"]?.ToString(),
                    PLAN_DESCRIPTION = OrderDetails["PLAN_DESCRIPTION"]?.ToString(),
                    PLAN_NAME = OrderDetails["PLAN_NAME"]?.ToString(),
                    SESSION_MONTH_COMPANY = OrderDetails["SESSION_MONTH_COMPANY"]?.ToString(),
                    VALIDITY_MONTHS = (isMonthly) ? 1 : 12,
                    VALID_TILL = invoice.PeriodEnd.ToString("yyyy-MM-dd HH:mm"),
                    ORDER_PRICE = Convert.ToDouble(invoice.AmountPaid),
                    UPGRADE_PACKAGE_ADJUSTMENT = 0,
                    ORDER_QTY = 1,
                    TRANSACTION_FEE = Convert.ToDouble(OrderDetails["TRANSACTION_FEE"]?.ToString()),
                    USER_ID = Username,
                    PAYMENT_ID = invoice.PaymentIntentId,
                    PAYMENT_STATUS = "complete",
                    ADMIN_AVAILABLE = OrderDetails["ADMIN_AVAILABLE"]?.ToString(),
                    COMPANY_AVAILABLE = OrderDetails["COMPANY_AVAILABLE"]?.ToString(),
                    IS_ACTIVE = "N",
                    IS_FREE_PLAN = "N",
                    CHANGE_TYPE = "RENEW",
                    PAYMENT_DATE = DateTimeUtility.Now(),
                    PAYPAL_SUBSCRIPTION_ID = null,
                    STRIPE_SUBSCRIPTION_ID = SubscriptionId,
                    PROMOTION_CODE = ""
                };

                var result = await _masterService.CreateBusinessOrder(order);

                OrderNo = result.Data;

            }
            else
            {
                // First payment response is not yet recorded
                // need to update the existing order and create a new payment history

                OrderNo = OrderDetails["ORDER_NO"]?.ToString();

            }

            string query = $@"update BUSINESS_ORDER_MASTER_1970 set STRIPE_SUBSCRIPTION_ID = '{SubscriptionId}', PAYMENT_STATUS = 'complete', PAYMENT_ID = '{invoice.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'N' where ORDER_NO = '{OrderNo}';
                                    update USER_MASTER_1915 set PAYPAL_SUBSCRIPTION_ID = null, STRIPE_SUBSCRIPTION_ID = '{SubscriptionId}', STRIPE_DEFAULT_PAYMENT_METHOD_ID = '{subscription.DefaultPaymentMethodId}', STRIPE_CUSTOMER_ID = '{CustomerId}' where USER_ID = '{Username}';";
            var updateResult = await _sqlFunction.ExecuteSqlCommandQuery(query);

            PaymentTrackerModel tracker = new PaymentTrackerModel()
            {
                ORDER_NO = OrderNo,
                PAYMENT_REQUEST_JSON = "",
                RESPONSE_TIME = DateTimeUtility.Now(),
                PAYMENT_RESPONSE_JSON = JsonConvert.SerializeObject(invoice)
            };

            var result2 = await _masterService.CreatePaymentTracker(tracker);

            var paymentIntentService = new PaymentIntentService();
            var paymentIntent = paymentIntentService.Get(invoice.PaymentIntentId);

            CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
            {
                PAYMENT_ID = invoice.PaymentIntentId,
                PLAN_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                HKD = Convert.ToDouble(OrderDetails["ORDER_PRICE"]),
                PAYMENT_STATUS = "failed",
                PAYMENT_METHOD = "Card",
                PAYMENT_DESCRIPTION = order.PLAN_NAME + "/" + order.PLAN_DESCRIPTION,
                PAYMENT_DATE = Convert.ToDateTime(order.PAYMENT_DATE),
                ORDER_ID = OrderNo,
                PAYMENT_FAILURE_REASON = paymentIntent.LastPaymentError.Message
            };

            // send email to user

            var userDetails = (await _publicUserService.GetSinglePublicUserAccount(Username)).Data;
            if (userDetails != null)
            {
                StringBuilder strBody = new StringBuilder();

                var baseUrl = string.Format("{0}://{1}/{2}", HttpContext.Current.Request.Url.Scheme, HttpContext.Current.Request.Url.Authority, $"/");

                string logourl = baseUrl + "assets/marketplace/image/logo.png";

                string emailTemplate = "";

                using (StreamReader sr = new StreamReader(HttpContext.Current.Server.MapPath("~/EmailTemplates/PaymentFailureTemplate.html")))
                {
                    emailTemplate = sr.ReadToEnd();
                }

                strBody.Append(emailTemplate);
                strBody.Replace("<%FIRST_NAME%>", userDetails["FIRST_NAME"]?.ToString() ?? "");
                strBody.Replace("<%USER_ID%>", userDetails["USER_ID"]?.ToString() ?? "");
                strBody.Replace("<%PAYMENT_AMOUNT%>", paymentHistoryModel.HKD.ToString("N2") ?? "");
                strBody.Replace("<%FAILURE_REASON%>", paymentHistoryModel.PAYMENT_FAILURE_REASON ?? "");
                strBody.Replace("<%RESET_LINK%>", (baseUrl + "BusinessAdmin/SubscriptionPlan") ?? "");
                strBody.Replace("<%BASE_URL%>", baseUrl);

                var emailResult = await EmailNotification.SendEmailAsync(userDetails["USER_EMAIL"]?.ToString(), strBody.ToString(), "Barrway - Subscription Payment Failed");
            }

            var resultPaymentHistory = await _masterService.CreateCompanyPaymentHistory(paymentHistoryModel);

            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandleSubscriptionCancelation(Stripe.Subscription subscription)
        {
            var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(subscription.Id)).Data as IDictionary<string, object>;

            var metaData = JsonConvert.DeserializeObject<IDictionary<string, object>>(subscription.Metadata["Data"]);

            //BusinessOrderModel ReferecenceOrderDetails = JsonConvert.DeserializeObject<BusinessOrderModel>(JsonConvert.SerializeObject(OrderDetails));

            var paymentHistory = await _businessUserService.GetCompanyPaymentHistoryByOrderId(OrderDetails["ORDER_NO"]?.ToString());

            bool isMonthly = (OrderDetails["IS_MONTHLY"]?.ToString() == "Y") ? true : false;
            string Username = OrderDetails["USER_ID"]?.ToString();

            // send email to user

            var userDetails = (await _publicUserService.GetSinglePublicUserAccount(Username)).Data;
            if (userDetails != null)
            {
                //"User opted to cancel the subscription immediately.";
                StringBuilder strBody = new StringBuilder();

                var baseUrl = string.Format("{0}://{1}/{2}", HttpContext.Current.Request.Url.Scheme, HttpContext.Current.Request.Url.Authority, $"/");

                string emailTemplate = "";

                using (StreamReader sr = new StreamReader(HttpContext.Current.Server.MapPath("~/EmailTemplates/CancelSubscription.html")))
                {
                    emailTemplate = sr.ReadToEnd();
                }

                strBody.Append(emailTemplate);
                strBody.Replace("<%FIRST_NAME%>", userDetails["FIRST_NAME"]?.ToString() ?? "");
                strBody.Replace("<%USER_ID%>", userDetails["USER_ID"]?.ToString() ?? "");
                strBody.Replace("<%PLAN_NAME%>", metaData["PLAN_NAME"]?.ToString() ?? "");
                strBody.Replace("<%PAYMENT_AMOUNT%>", ((isMonthly) ? Convert.ToDouble(OrderDetails["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(OrderDetails["YEARLY_PRICE"]?.ToString())).ToString("N2") ?? "");
                strBody.Replace("<%BASE_URL%>", baseUrl);

                var emailResult = await EmailNotification.SendEmailAsync(userDetails["USER_EMAIL"]?.ToString(), strBody.ToString(), "Barrway - Subscription cancelled");

            }

            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandleSubscriptionCreated(Stripe.Subscription subscription)
        {
            var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(subscription.Id)).Data as IDictionary<string, object>;

            var metaData = JsonConvert.DeserializeObject<IDictionary<string, object>>(subscription.Metadata["Data"]);

            if (OrderDetails == null)
            {
                OrderDetails = (await _businessUserService.GetSingleBusinessOrder(metaData["OrderNo"]?.ToString())).Data as IDictionary<string, object>;
            }

            bool isMonthly = (OrderDetails["IS_MONTHLY"]?.ToString() == "Y") ? true : false;
            string Username = OrderDetails["USER_ID"]?.ToString();

            // send email to user

            var userDetails = (await _publicUserService.GetSinglePublicUserAccount(Username)).Data;
            if (userDetails != null)
            {
                StringBuilder strBody = new StringBuilder();

                var baseUrl = string.Format("{0}://{1}/{2}", HttpContext.Current.Request.Url.Scheme, HttpContext.Current.Request.Url.Authority, $"/");

                string emailTemplate = "";

                using (StreamReader sr = new StreamReader(HttpContext.Current.Server.MapPath("~/EmailTemplates/ActiveSubscription.html")))
                {
                    emailTemplate = sr.ReadToEnd();
                }

                strBody.Append(emailTemplate);
                strBody.Replace("<%FIRST_NAME%>", userDetails["FIRST_NAME"]?.ToString() ?? "");
                strBody.Replace("<%USER_ID%>", userDetails["USER_ID"]?.ToString() ?? "");
                strBody.Replace("<%PLAN_NAME%>", metaData["PLAN_NAME"]?.ToString() ?? "");
                strBody.Replace("<%PAYMENT_AMOUNT%>", ((isMonthly) ? Convert.ToDouble(OrderDetails["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(OrderDetails["YEARLY_PRICE"]?.ToString())).ToString("N2") ?? "");
                strBody.Replace("<%RESET_LINK%>", (baseUrl + "BusinessAdmin/SubscriptionPlan") ?? "");
                strBody.Replace("<%BASE_URL%>", baseUrl);

                var emailResult = await EmailNotification.SendEmailAsync(userDetails["USER_EMAIL"]?.ToString(), strBody.ToString(), "Barrway - Subscription activated");

            }

            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandleInvoiceCreated(Invoice invoice)
        {
            var invoiceService = new InvoiceService();

            invoiceService.FinalizeInvoice(invoice.Id);
            //invoiceService.Pay(invoice.Id);

            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }
    }
}
