using Barrway.Configuration;
using Barrway.DTO.APIModels.Company;
using Barrway.DTO.APIModels.Dashboard;
using Barrway.DTO.APIModels.SearchAPI;
using Barrway.DTO.Paypal;
using Barrway.Security;
using Barrway.Service.IRepository;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using PayPal.Api;
using PayPalHttp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Description;
using NLog;
using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.DTO.Paypal.Requests;
using Barrway.Service.Repository;
using Barrway.Utility.Common;
using Stripe;
using System.Web;
using DocumentFormat.OpenXml.Drawing.Charts;

namespace Barrway.Controllers.API.v1
{
    public class PaypalWebhooksController : ApiController
    {
        private readonly IBusinessUserService _businessUserService;
        private readonly IMasterService _masterService;
        private readonly ISqlFunction _sqlFunction;
        private readonly IPublicUserService _publicUserService;
        private readonly PayPalClientApi _paypalClient;

        public PaypalWebhooksController(IBusinessUserService businessUserService, IMasterService masterService, ISqlFunction sqlFunction, IPublicUserService publicUserService)
        {
            _businessUserService = businessUserService;
            _masterService = masterService;
            _sqlFunction = sqlFunction;
            _publicUserService = publicUserService;
            _paypalClient = new PayPalClientApi();
        }

        private async Task<string> ReadRequestBody()
        {
            string requestBody = await Request.Content.ReadAsStringAsync();
            return requestBody;
        }

        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        [HttpPost]
        [Route("api/PaypalWebhooks")]
        [AllowAnonymous]
        public async Task<IHttpActionResult> HandleWebhook()
        {
            try
            {
                var json = await ReadRequestBody();
                var headers = Request.Headers;

                Dictionary<string, string> headersDictionary = Request.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value));

                logger.Info("paypal webhook");

                var isValidEvent = await VerifyEvent(json, headersDictionary);

                if (isValidEvent)
                {
                    var webhookEvent = JsonConvert.DeserializeObject<WebHookEvent>(json);

                    logger.Info("paypal webhook " + webhookEvent.event_type);

                    string webhookId = webhookEvent.id;
                    var result = await _businessUserService.CreateWebhookLog(webhookId, "PROCESSING");

                    if (!result.Status)
                        return Ok();

                    string eventType = webhookEvent.event_type;
                    string subscriptionId = "";

                    if (string.IsNullOrEmpty(subscriptionId) && webhookEvent.resource?.billing_agreement_id != null)
                    {
                        subscriptionId = webhookEvent.resource.billing_agreement_id;
                    }

                    // For Subscription Events like CREATED or CANCELLED, the subscription ID is in resource.id
                    if (string.IsNullOrEmpty(subscriptionId))
                        subscriptionId = webhookEvent.resource?.id;

                    switch (webhookEvent.event_type)
                    {
                        case "PAYMENT.SALE.COMPLETED":
                            // Add Recurring Payment -- Use webhookEvent.resource to get event data
                            // This will be called every month
                            await HandlePaymentSuccess(subscriptionId, webhookEvent);
                            break;
                        case "PAYMENT.SALE.DENIED":
                            // This will also be called every month
                            await HandlePaymentFailure(subscriptionId, webhookEvent);
                            break;
                        case "BILLING.SUBSCRIPTION.ACTIVATED":
                            // Activate the subscription -- Use webhookEvent.resource to get event data
                            // This will be triggered only once
                            await HandleSubscriptionActivated(subscriptionId, webhookEvent);
                            break;
                        case "BILLING.SUBSCRIPTION.CANCELLED":
                            // Cancel the subscription -- Use webhookEvent.resource to get event data
                            // This will be triggered only once
                            await HandleSubscriptionCancelation(subscriptionId, webhookEvent);
                            break;
                        case "BILLING.SUBSCRIPTION.UPDATED":
                            // Cancel the subscription -- Use webhookEvent.resource to get event data
                            // This will be triggered only once
                            await HandleSubscriptionUpdated(subscriptionId, webhookEvent);
                            break;

                    }

                    result = await _businessUserService.UpdateWebhookStatus(webhookId, "COMPLETED");

                    return Ok("Success");
                }

                return BadRequest();
            }
            catch (Exception ex)
            {
                return BadRequest();
            }

        }

        private async Task<bool> VerifyEvent(string json, dynamic headerDictionary)
        {
            var paypalHelper = new PayPalClientApi();
            var response = await paypalHelper.GetAuthorizationRequest();
            paypalHelper.SetToken(response.access_token);
            logger.Info("access token" + response.access_token);
            var isValidEvent = await paypalHelper.VerifyEvent(json, headerDictionary);

            return isValidEvent;
        }

        private async Task<AddUpdateDelete> HandlePaymentSuccess(string SubscriptionId, WebHookEvent webhookEvent)
        {
            string Username = "";
            try
            {
                Resource webhookResource = JsonConvert.DeserializeObject<Resource>(JsonConvert.SerializeObject(webhookEvent.resource));
                double totalPaid = webhookResource.amount.total * 100;

                var subscriptionService = new SubscriptionService();
                bool subscriptionAlreadyActive = true;

                // if order is found means subscription is already activated
                var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;

                if (OrderDetails == null)
                {
                    // if order is found here means subscription is a new plan
                    subscriptionAlreadyActive = false;
                    OrderDetails = (await _businessUserService.GetSingleBusinessOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;
                }

                logger.Log(NLog.LogLevel.Info, OrderDetails);

                if (OrderDetails == null)
                    return new AddUpdateDelete();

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
                                        if ("subscription.Status" == "canceled")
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

                                    var cancelSubscriptionResult = await _paypalClient.CancelSubscription(OldSubscriptionId, new SubscriptionStatusChangeRequest()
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

                if (subscriptionAlreadyActive)
                {
                    // First payment response is already recorded
                    // cancel ReferecenceOrderDetails.ORDER_NO subscription
                    // Need to create a new order with payment history
                    logger.Log(NLog.LogLevel.Info, "Aready active");
                    order = new BusinessOrderModel()
                    {
                        PAYMENT_TYPE = "PAYPAL",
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
                        ORDER_PRICE = Convert.ToDouble(totalPaid) / 100,
                        UPGRADE_PACKAGE_ADJUSTMENT = 0,
                        ORDER_QTY = 1,
                        TRANSACTION_FEE = Convert.ToDouble(OrderDetails["TRANSACTION_FEE"]?.ToString()),
                        USER_ID = Username,
                        PAYMENT_ID = webhookEvent.resource?.id,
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

                    OrderNo = OrderDetails["ORDER_NO"]?.ToString();
                    order = new BusinessOrderModel()
                    {
                        PAYMENT_TYPE = "PAYPAL",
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
                        ORDER_PRICE = Convert.ToDouble(totalPaid) / 100,
                        UPGRADE_PACKAGE_ADJUSTMENT = 0,
                        ORDER_QTY = 1,
                        TRANSACTION_FEE = Convert.ToDouble(OrderDetails["TRANSACTION_FEE"]?.ToString()),
                        USER_ID = Username,
                        PAYMENT_ID = webhookEvent.resource?.id,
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

                }

                string query = $@"update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{OrderNo}' and USER_ID = '{Username}';
                                    update BUSINESS_ORDER_MASTER_1970 set PAYPAL_SUBSCRIPTION_ID = '{SubscriptionId}', PAYMENT_STATUS = 'complete', PAYMENT_ID = '{webhookEvent.resource?.id}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'Y' where ORDER_NO = '{OrderNo}';
                                    update USER_MASTER_1915 set PAYPAL_SUBSCRIPTION_ID = '{SubscriptionId}', STRIPE_SUBSCRIPTION_ID = null where USER_ID = '{Username}';";
                var updateResult = await _sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = OrderNo,
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = JsonConvert.SerializeObject(totalPaid)
                };

                var result2 = await _masterService.CreatePaymentTracker(tracker);

                CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                {
                    PAYMENT_ID = webhookEvent.resource?.id,
                    PLAN_ID = order.PACKAGE_ID,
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
                logger.Error(ex);
            }
            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandlePaymentFailure(string SubscriptionId, WebHookEvent webhookEvent)
        {
            string Username = "";

            string eventType = webhookEvent.event_type;

            bool subscriptionAlreadyActive = true;

            // For Subscription Events like CREATED or CANCELLED, the subscription ID is in resource.id
            Resource webhookResource = JsonConvert.DeserializeObject<Resource>(JsonConvert.SerializeObject(webhookEvent.resource));
            string paymentId = webhookResource.id; 
            double totalPaid = webhookResource.amount.total * 100;


            var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;

            if (OrderDetails == null)
            {
                subscriptionAlreadyActive = false;
                OrderDetails = (await _businessUserService.GetSingleBusinessOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;
            }

            //BusinessOrderModel ReferecenceOrderDetails = JsonConvert.DeserializeObject<BusinessOrderModel>(JsonConvert.SerializeObject(OrderDetails));

            Username = OrderDetails["USER_ID"]?.ToString();

            string OrderNo = "";
            bool isMonthly = (OrderDetails["IS_MONTHLY"]?.ToString() == "Y") ? true : false;
            BusinessOrderModel order = new BusinessOrderModel();

            if (subscriptionAlreadyActive)
            {
                // First payment response is already recorded
                // Need to create a new order with payment history

                order = new BusinessOrderModel()
                {
                    PAYMENT_TYPE = "PAYPAL",
                    PACKAGE_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                    BOOKING_SESSION_COMPANY = OrderDetails["BOOKING_SESSION_COMPANY"]?.ToString(),
                    CALENDAR_AVAILABLE = OrderDetails["CALENDAR_AVAILABLE"]?.ToString(),
                    COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                    IS_MONTHLY = OrderDetails["IS_MONTHLY"]?.ToString(),
                    PLAN_DESCRIPTION = OrderDetails["PLAN_DESCRIPTION"]?.ToString(),
                    PLAN_NAME = OrderDetails["PLAN_NAME"]?.ToString(),
                    SESSION_MONTH_COMPANY = OrderDetails["SESSION_MONTH_COMPANY"]?.ToString(),
                    VALIDITY_MONTHS = (isMonthly) ? 1 : 12,
                    VALID_TILL = (isMonthly) ? DateTimeUtility.Now().AddMonths(1).ToString("yyyy-MM-dd HH:mm") : DateTimeUtility.Now().AddYears(1).ToString("yyyy-MM-dd HH:mm"),
                    ORDER_PRICE = Convert.ToDouble(totalPaid),
                    UPGRADE_PACKAGE_ADJUSTMENT = 0,
                    ORDER_QTY = 1,
                    TRANSACTION_FEE = Convert.ToDouble(OrderDetails["TRANSACTION_FEE"]?.ToString()),
                    USER_ID = Username,
                    PAYMENT_ID = paymentId,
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

            string query = $@"update BUSINESS_ORDER_MASTER_1970 set PAYPAL_SUBSCRIPTION_ID = '{SubscriptionId}', PAYMENT_STATUS = 'complete', PAYMENT_ID = '{paymentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'N' where ORDER_NO = '{OrderNo}';";
            var updateResult = await _sqlFunction.ExecuteSqlCommandQuery(query);

            PaymentTrackerModel tracker = new PaymentTrackerModel()
            {
                ORDER_NO = OrderNo,
                PAYMENT_REQUEST_JSON = "",
                RESPONSE_TIME = DateTimeUtility.Now(),
                PAYMENT_RESPONSE_JSON = JsonConvert.SerializeObject(webhookEvent)
            };

            var result2 = await _masterService.CreatePaymentTracker(tracker);

            string errorCode = webhookEvent.resource?.reason_code;

            CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
            {
                PAYMENT_ID = paymentId,
                PLAN_ID = OrderDetails["PACKAGE_ID"]?.ToString(),
                COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                HKD = Convert.ToDouble(OrderDetails["ORDER_PRICE"]),
                PAYMENT_STATUS = "failed",
                PAYMENT_METHOD = "Card",
                PAYMENT_DESCRIPTION = order.PLAN_NAME + "/" + order.PLAN_DESCRIPTION,
                PAYMENT_DATE = Convert.ToDateTime(order.PAYMENT_DATE),
                ORDER_ID = OrderNo,
                PAYMENT_FAILURE_REASON = errorCode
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

        private async Task<AddUpdateDelete> HandleSubscriptionCancelation(string SubscriptionId, WebHookEvent webhookEvent)
        {
            var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;

            bool isMonthly = (OrderDetails["IS_MONTHLY"]?.ToString() == "Y") ? true : false;
            string Username = OrderDetails["USER_ID"]?.ToString();

            // send email to user

            var userDetails = (await _publicUserService.GetSinglePublicUserAccount(Username)).Data;
            if (userDetails != null)
            {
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
                strBody.Replace("<%PLAN_NAME%>", OrderDetails["PLAN_NAME"]?.ToString() ?? "");
                strBody.Replace("<%PAYMENT_AMOUNT%>", ((isMonthly) ? Convert.ToDouble(OrderDetails["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(OrderDetails["YEARLY_PRICE"]?.ToString())).ToString("N2") ?? "");
                strBody.Replace("<%BASE_URL%>", baseUrl);

                var emailResult = await EmailNotification.SendEmailAsync(userDetails["USER_EMAIL"]?.ToString(), strBody.ToString(), "Barrway - Subscription cancelled");

            }

            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandleSubscriptionActivated(string SubscriptionId, WebHookEvent webhookEvent)
        {
            var OrderDetails = (await _businessUserService.GetUserActiveOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;

            if (OrderDetails == null)
            {
                OrderDetails = (await _businessUserService.GetSingleBusinessOrderBySubscriptionId(SubscriptionId)).Data as IDictionary<string, object>;
            }

            if (OrderDetails == null)
                return new AddUpdateDelete();

            bool isMonthly = (OrderDetails["IS_MONTHLY"]?.ToString() == "Y") ? true : false;
            string Username = OrderDetails["USER_ID"]?.ToString();

            if (OrderDetails["IS_ACTIVE"]?.ToString() == "N")
            {
                var subscriptionService = new SubscriptionService();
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
                                        if ("subscription.Status" == "canceled")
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
                                    var response2 = await _paypalClient.GetAuthorizationRequest();
                                    _paypalClient.SetToken(response2.access_token);

                                    var cancelSubscriptionResult = await _paypalClient.CancelSubscription(OldSubscriptionId, new SubscriptionStatusChangeRequest()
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

                var response = await _paypalClient.GetAuthorizationRequest();
                _paypalClient.SetToken(response.access_token);

                var transactions = await _paypalClient.GetSubscriptionRecentTransactions(SubscriptionId);

                if (transactions.transactions != null)
                {
                    // activated subscription is paid. 
                    // payment webhook will handle this case
                }
                else
                {
                    // activated subscription but trial is active
                    string OrderNo = OrderDetails["ORDER_NO"]?.ToString();

                    string query = $@"update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{OrderNo}' and USER_ID = '{Username}';
                                    update BUSINESS_ORDER_MASTER_1970 set PAYPAL_SUBSCRIPTION_ID = '{SubscriptionId}', PAYMENT_STATUS = 'complete', PAYMENT_ID = '{webhookEvent.resource?.id}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'Y' where ORDER_NO = '{OrderNo}';
                                    update USER_MASTER_1915 set PAYPAL_SUBSCRIPTION_ID = '{SubscriptionId}', STRIPE_SUBSCRIPTION_ID = null where USER_ID = '{Username}';";
                    var updateResult = await _sqlFunction.ExecuteSqlCommandQuery(query);

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = OrderNo,
                        PAYMENT_REQUEST_JSON = "",
                        RESPONSE_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = JsonConvert.SerializeObject(0.00)
                    };

                    var result2 = await _masterService.CreatePaymentTracker(tracker);

                    CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                    {
                        PAYMENT_ID = webhookEvent.resource?.id,
                        PLAN_ID = OrderDetails["PACKAGE_ID"].ToString(),
                        COMPANY_ID = OrderDetails["COMPANY_ID"]?.ToString(),
                        HKD = 0.00,
                        PAYMENT_STATUS = "complete",
                        PAYMENT_METHOD = "Card",
                        PAYMENT_DESCRIPTION = OrderDetails["PLAN_NAME"]?.ToString() + " / " + OrderDetails["PLAN_DESCRIPTION"]?.ToString(),
                        PAYMENT_DATE = DateTimeUtility.Now(),
                        ORDER_ID = OrderNo
                    };

                    var resultPaymentHistory = await _masterService.CreateCompanyPaymentHistory(paymentHistoryModel);
                }



            }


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
                strBody.Replace("<%PLAN_NAME%>", OrderDetails["PLAN_NAME"]?.ToString() ?? "");
                strBody.Replace("<%PAYMENT_AMOUNT%>", ((isMonthly) ? Convert.ToDouble(OrderDetails["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(OrderDetails["YEARLY_PRICE"]?.ToString())).ToString("N2") ?? "");
                strBody.Replace("<%RESET_LINK%>", (baseUrl + "BusinessAdmin/SubscriptionPlan") ?? "");
                strBody.Replace("<%BASE_URL%>", baseUrl);

                var emailResult = await EmailNotification.SendEmailAsync(userDetails["USER_EMAIL"]?.ToString(), strBody.ToString(), "Barrway - Subscription activated");

            }

            return new AddUpdateDelete() { Status = true, Message = "Success" };
        }

        private async Task<AddUpdateDelete> HandleSubscriptionUpdated(string SubscriptionId, WebHookEvent webhookEvent)
        {
            return new AddUpdateDelete();
        }
    }
}
