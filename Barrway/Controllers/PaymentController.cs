using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Utility.Common;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Ajax.Utilities;
using Microsoft.AspNet.SignalR.Messaging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PayPal.Api;
using Stripe;
using Stripe.Checkout;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using Barrway.Configuration;
using Barrway.DTO.Paypal.Responses;
using Barrway.DTO.Paypal.Requests;
using Barrway.DTO.Paypal;

namespace Barrway.Controllers
{
    [PublicAuthorize(Roles = "PUBLIC_USER")]
    public class PaymentController : BaseController
    {
        private readonly IMasterService masterService;
        private readonly ISqlFunction sqlFunction;
        private readonly IBusinessUserService businessUserService;
        private readonly IPublicUserService publicUserService;
        private HttpClient _client;
        private PayPal.Api.Payment payment;

        public PaymentController(IMasterService masterService, ISqlFunction sqlFunction, IBusinessUserService businessUserService, IPublicUserService publicUserService)
        {
            this.masterService = masterService;
            this.sqlFunction = sqlFunction;
            this.businessUserService = businessUserService;
            this.publicUserService = publicUserService;

            CreateHttpClient();
        }

        #region paypal integration 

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

        public void SetToken(string token)
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<AuthorizationResponseData> GetAuthorizationRequest()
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

        public async Task<CreateProductResponse> CreateProduct(CreateProductRequest request)
        {
            EnsureHttpClientCreated();

            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/catalogs/products", httpRequestMessage.Content);

            var responseAsString = await response.Content.ReadAsStringAsync();

            var result = JsonConvert.DeserializeObject<CreateProductResponse>(responseAsString);

            return result;
        }

        public async Task<CreatePlanResponse> CreatePlan(CreatePlanRequest request)
        {
            EnsureHttpClientCreated();

            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/plans", httpRequestMessage.Content);

            var responseAsString = await response.Content.ReadAsStringAsync();

            var result = JsonConvert.DeserializeObject<CreatePlanResponse>(responseAsString);

            return result;
        }

        public async Task<CreatePlanResponse> GetPlanDetails(string planId)
        {
            EnsureHttpClientCreated();

            var response = await _client.GetAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/plans/{planId}");

            var responseAsString = await response.Content.ReadAsStringAsync();

            var result = JsonConvert.DeserializeObject<CreatePlanResponse>(responseAsString);

            return result;
        }

        public async Task<CreateSubscriptionResponse> CreateSubscription(CreateSubscriptionRequest request)
        {
            EnsureHttpClientCreated();

            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/subscriptions", httpRequestMessage.Content);

            var responseAsString = await response.Content.ReadAsStringAsync();

            var result = JsonConvert.DeserializeObject<CreateSubscriptionResponse>(responseAsString);

            return result;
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

        public async Task<bool> CancelSubscription(string id, SubscriptionStatusChangeRequest request)
        {
            EnsureHttpClientCreated();

            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/subscriptions/{id}/cancel", httpRequestMessage.Content);

            return response.StatusCode == HttpStatusCode.NoContent;
        }

        #endregion

        // GET: Payment
        public ActionResult Index()
        {
            return View();
        }

        #region Single Slot Purchase

        [HttpPost]
        public async Task<ActionResult> EventOrderDetails(string Id, int EventType, string start, string end)
        {
            AddUpdateDelete EventData;

            if (EventType == 3)
            {
                EventData = await publicUserService.GetSingleServiceDetails(Id);
            }
            else
            {
                EventData = await publicUserService.GetSingleEventDetails(Id);
            }

            OrderModel order = new OrderModel()
            {
                ORDER_COIN = 0,
                CALENDAR_CODE = EventData.Data["CALENDAR_CODE"].ToString(),
                PAYMENT_TYPE = "STRIPE",
                ORDER_PRICE = Convert.ToDouble(EventData.Data["fees_1"]),
                ORDER_QTY = 1,
                SLOT_ID = (EventType == 1 || (EventType == 2)) ? Id : null,
                SERVICE_ID = (EventType == 3) ? Id : null,
                ORDER_TYPE = (EventType == 1) ? "SLOT1" : (EventType == 2) ? "SLOT2" : "COURSE",
                USER_ID = User.Identity.Name,
                PAYMENT_ID = "",
                PAYMENT_STATUS = ""
            };


            var result = await masterService.CreateOrder(order);

            order.ORDER_NO = result.Data;

            if (EventType == 1)
            {
                start = EventData.Data["start"]?.ToString();
                end = EventData.Data["end"]?.ToString();
            }

            OrderDetailsViewModel orderDetailsViewModel;
            if (EventType == 3)
            {
                orderDetailsViewModel = new OrderDetailsViewModel()
                {
                    Order = order,
                    CalendarPackageModel = new CalendarPackageModel()
                    {
                        CALENDAR_CODE = order.CALENDAR_CODE,
                        COMPANY_CODE = EventData.Data["COMPANY_CODE"].ToString(),
                        PACKAGE_COIN = 0,
                        PACKAGE_DESCRIPTION = "Single Course Purchase",
                        PACKAGE_NAME = EventData.Data["ACTIVITY_NAME"].ToString(),
                        PACKAGE_PRICE = Convert.ToDouble(EventData.Data["fees_1"]),
                        PACKAGE_SEQUENCE = 1
                    },
                    start = start,
                    end = end
                };
            }
            else
            {
                orderDetailsViewModel = new OrderDetailsViewModel()
                {
                    Order = order,
                    CalendarPackageModel = new CalendarPackageModel()
                    {
                        CALENDAR_CODE = order.CALENDAR_CODE,
                        COMPANY_CODE = EventData.Data["COMPANY_CODE"].ToString(),
                        PACKAGE_COIN = 0,
                        PACKAGE_DESCRIPTION = "Single Event Purchase",
                        PACKAGE_NAME = "Event : " + Convert.ToDateTime(start).ToString("dd-MM-yyyy HH:mm") + " to " + Convert.ToDateTime(end).ToString("dd-MM-yyyy HH:mm"),
                        PACKAGE_PRICE = Convert.ToDouble(EventData.Data["fees_1"]),
                        PACKAGE_SEQUENCE = 1
                    },
                    start = start,
                    end = end
                };
            }


            if (result.Status)
            {
                return View(orderDetailsViewModel);
                //OrderNo = result.Data;
            }
            else
            {
                return RedirectToAction("OrderFailed");
            }


        }

        [HttpPost]
        public async Task<ActionResult> EventCheckoutSession(OrderDetailsViewModel data)
        {
            OrderModel model = data.Order;
            string UserId = User.Identity.Name;
            string OrderNo = model.ORDER_NO;

            AddUpdateDelete EventData;

            if (data.Order.ORDER_TYPE == "COURSE")
            {
                EventData = await publicUserService.GetSingleServiceDetails(model.SERVICE_ID);
            }
            else
            {
                EventData = await publicUserService.GetSingleEventDetails(model.SLOT_ID);
            }


            EventData.Data.Add("OrderNo", OrderNo);
            EventData.Data.Add("OrderType", model.ORDER_TYPE);
            EventData.Data["start"] = data.start;
            EventData.Data["end"] = data.end;

            var EventDataFinal = new Dictionary<string, object>();

            List<string> KeyList = new List<string>()
            {
                "OrderNo", "COMPANY_CODE", "CALENDAR_CODE", "fees_1", "end", "formGroupKey", "resources", "activities", "Id", "start", "OrderType"
            };

            foreach (var key in EventData.Data.Keys)
            {
                if (KeyList.Contains(key))
                    EventDataFinal.Add(key, EventData.Data[key]);
            }

            try
            {

                if (data.Order.PAYMENT_TYPE == "STRIPE")
                {



                    var temp = JsonConvert.SerializeObject(EventDataFinal);

                    Dictionary<string, string> metaData = new Dictionary<string, string>();

                    metaData.Add("Data", temp.ToString());

                    var options = new SessionCreateOptions
                    {
                        LineItems = new List<SessionLineItemOptions>
                        {
                             new SessionLineItemOptions
                             {
                                   PriceData = new SessionLineItemPriceDataOptions
                                   {
                                      UnitAmount = Convert.ToInt32(EventData.Data["fees_1"])*100,
                                      Currency = "hkd",
                                      ProductData = new SessionLineItemPriceDataProductDataOptions
                                      {
                                          Name = (data.Order.ORDER_TYPE == "COURSE")? "Course Purchase" : "Event Purchase",
                                          Description = (data.Order.ORDER_TYPE == "COURSE")? "Single Course Purchase":"Single Event Purchase"
                                      }

                                   },
                                   Quantity = 1
                             }
                        },
                        Mode = "payment",
                        Metadata = metaData,
                        SuccessUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/EventSuccess?SessionId={CHECKOUT_SESSION_ID}",
                        CancelUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/EventCancel?SessionId={CHECKOUT_SESSION_ID}"
                    };

                    var service = new SessionService();
                    Session session = service.Create(options);

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = OrderNo,
                        PAYMENT_REQUEST_JSON = JsonConvert.SerializeObject(options),
                        REQUEST_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };

                    var resultTracker = await masterService.CreatePaymentTracker(tracker);

                    Response.Headers.Add("Location", session.Url);
                }

                if (data.Order.PAYMENT_TYPE == "PAYPAL")
                {
                    var temp = JsonConvert.SerializeObject(EventDataFinal);

                    Dictionary<string, string> metaData = new Dictionary<string, string>();

                    metaData.Add("Data", temp.ToString());

                    var PaypalSession = new EventCheckout()
                    {
                        Metadata = metaData,
                        Name = (data.Order.ORDER_TYPE == "COURSE") ? "Course Purchase" : "Event Purchase",
                        Description = (data.Order.ORDER_TYPE == "COURSE") ? "Single Course Purchase" : "Single Event Purchase",
                        //UnitAmount = Convert.ToInt32(EventData.Data["fees_1"]) * 100,
                        UnitAmount = Convert.ToInt32(EventData.Data["fees_1"]),
                        Currency = "hkd",
                        Quantity = "1",
                        ORDER_NO = OrderNo,

                    };


                    string query = $@"update ORDER_MASTER_1969 set PAYMENT_TYPE = 'PAYPAL' where ORDER_NO = '{OrderNo}' ";
                    var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);


                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = OrderNo,
                        PAYMENT_REQUEST_JSON = "",
                        REQUEST_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };

                    var resultTracker = await masterService.CreatePaymentTracker(tracker);

                    Session["EventCheckoutSession"] = PaypalSession;
                    return RedirectToAction("EventCheckoutPaypal");

                }

            }
            catch (Exception ex)
            {

            }

            return new HttpStatusCodeResult(303);
        }

        public ActionResult EventCheckoutPaypal(string Cancel = null)
        {

            //getting the apiContext
            APIContext apiContext = PaypalConfiguration.GetAPIContext();
            var plan = Session["EventCheckoutSession"] as EventCheckout;

            try
            {
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);
                //A resource representing a Payer that funds a payment Payment Method as paypal
                //Payer Id will be returned when payment proceeds or click to pay
                string payerId = Request.Params["PayerID"];
                if (string.IsNullOrEmpty(payerId) && string.IsNullOrEmpty(Cancel))
                {

                    string baseURI = ConfigurationManager.AppSettings["baseurl"] + "/Payment/EventCheckoutPaypal?";

                    var guid = Convert.ToString((new Random()).Next(100000));
                    var createdPayment = this.CreateEventPayment(apiContext, baseURI + "guid=" + guid);
                    //get links returned from paypal in response to Create function call
                    var links = createdPayment.links.GetEnumerator();
                    string paypalRedirectUrl = null;
                    while (links.MoveNext())
                    {
                        Links lnk = links.Current;
                        if (lnk.rel.ToLower().Trim().Equals("approval_url"))
                        {
                            //saving the payapalredirect URL to which user will be redirected for payment
                            paypalRedirectUrl = lnk.href;
                        }
                    }
                    // saving the paymentID in the key guid
                    Session.Add(guid, createdPayment.id);

                    JavaScriptSerializer js = new JavaScriptSerializer();
                    var requestJson = js.Serialize(createdPayment);

                    var paymentTracker = new { ORDER_NO = PackageData["OrderNo"], PAYMENT_REQUESTDATA = requestJson, PAYMENT_REQUEST_DATETIME = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
                    //await AddPaymentTracker(paymentTracker);
                    return Redirect(paypalRedirectUrl);
                }

                else if (!string.IsNullOrEmpty(Cancel) && Cancel == "true")
                {

                    //await customServiceRepository.UpdatePaymentStatus(requestPayment.orderno, "cancel");

                    return Redirect("/Payment/PayPalEventCancel");
                }
                else
                {
                    // This function exectues after receving all parameters for the payment
                    var guid = Request.Params["guid"];
                    var executedPayment = ExecutePayment(apiContext, payerId, Session[guid] as string);
                    //If executed payment failed then we will show payment failure message to user
                    if (executedPayment.state.ToLower() != "approved")
                    {
                        return View("paymentfailed");
                        //return Redirect("/Payment/PayPalEventCancel");
                    }
                }
            }
            catch (Exception ex)
            {
                return View("paymentfailed");
            }
            //on successful payment, show success page to user.
            return View("SuccessView");
        }

        private Payment CreateEventPayment(APIContext apiContext, string redirectUrl)
        {


            var plan = Session["EventCheckoutSession"] as EventCheckout;
            var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);


            var itemName = plan.Name;
            string price = plan.UnitAmount.ToString();
            //string price = "1";
            string quantity = "1";
            string description = plan.Description.ToString();
            string tolPrice = (decimal.Parse(price) * int.Parse(quantity)).ToString();
            var payer = new Payer()
            {
                payment_method = "paypal"
            };
            var itemList = new ItemList()
            {
                items = new List<Item>()
            };

            for (int i1 = 0; i1 < int.Parse(quantity); i1++)
            {
                itemList.items.Add(new Item()
                {
                    name = itemName,
                    currency = "HKD",
                    price = price,
                    //price = i.ToString(),
                    //quantity = quantity
                    quantity = "1"
                });
            }
            var amount = new PayPal.Api.Amount()
            {
                currency = "HKD",
                total = price
                //total = tolPrice
            };
            var transactionList = new List<Transaction>();

            transactionList.Add(new Transaction()
            {
                description = description,
                amount = amount,
                item_list = itemList
            });
            var redirUrls = new RedirectUrls()
            {
                cancel_url = redirectUrl + "&Cancel=true",
                return_url = ConfigurationManager.AppSettings["baseurl"] + "Payment/PayPalEventSuccess"
            };
            this.payment = new Payment()
            {
                intent = "sale",
                payer = payer,
                transactions = transactionList,
                redirect_urls = redirUrls
            };
            return this.payment.Create(apiContext);

        }

        public async Task<ActionResult> PayPalEventSuccess()
        {
            var EnentSessionData = Session["EventCheckoutSession"] as EventCheckout;

            if (EnentSessionData != null)
            {
                IDictionary<string, object> EventData;
                EventData = JsonConvert.DeserializeObject<IDictionary<string, object>>(EnentSessionData.Metadata["Data"]);

                dynamic PackageData;
                if (EventData["OrderType"].ToString() == "COURSE")
                {
                    PackageData = (await publicUserService.GetSingleServiceDetails(EventData["Id"]?.ToString())).Data;
                }
                else
                {
                    PackageData = (await publicUserService.GetSingleEventDetails(EventData["Id"]?.ToString())).Data;
                }


                var calendarDetails = await businessUserService.GetCalendarDetails(PackageData["CALENDAR_CODE"].ToString());

                //string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'Complete', PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{eventData["OrderNo"].ToString()}' ";
                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'complete', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{EventData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = EventData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = ""
                };

                var result = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["fees_1"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["fees_1"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Paypal",
                    PAYMENT_ID = EventData["OrderNo"].ToString(),
                    PLAN_ID = "0",
                    STATUS = "complete",
                    CREDIT_EXPIRE_DATE = (EventData["OrderType"].ToString() == "COURSE") ? DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm") : Convert.ToDateTime(EventData["end"].ToString()).ToString("yyyy-MM-dd HH:mm"),
                    USER_ID = User.Identity.Name
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);

                var currentSubscription = await businessUserService.GetUserActiveSubscriptionDetails(UserIdentity.UserName);
                var companySuperUser = await businessUserService.GetCompanySuperUserByCompanyCode(PackageData["COMPANY_CODE"].ToString());
                var barrwayAdminUser = await businessUserService.GetBarrwayAdminAccount();

                // -------- Ledger entries ----------- //
                {
                    LedgerModel ledgerModel;
                    AddUpdateDelete resultLedger;

                    if (currentSubscription.Data != null && companySuperUser.Data != null)
                    {
                        // amount deducted from user entry
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = 0,
                            DEBIT_COIN = Convert.ToDouble(PackageData["fees_1"]),
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = User.Identity.Name,
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "USER"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: transaction fee transferred to barrway admin
                        double transactionFee = 0;
                        if (currentSubscription.Data["TRANSACTION_FEE"]?.ToString() != "")
                        {
                            transactionFee = Convert.ToDouble(currentSubscription.Data["TRANSACTION_FEE"]?.ToString());
                        }


                        double paidAmount = Convert.ToDouble(PackageData["fees_1"]);

                        double feeAmount = (double)((paidAmount * transactionFee) / 100);
                        double balanceAmount = paidAmount - feeAmount;

                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = feeAmount,
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = "BarrwayAdmin",
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "BARRWAY_ADMIN"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: Balance amount transferred to Company Admin
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = balanceAmount,
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = companySuperUser.Data["USER_ID"]?.ToString(),
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "COMPANY_ADMIN"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);
                    }

                    // Coins entry: Coins credited to user entry
                    ledgerModel = new LedgerModel()
                    {
                        CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                        COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                        CREDIT_COIN = Convert.ToDouble(PackageData["fees_1"]),
                        DEBIT_COIN = 0,
                        ORDER_NO = tracker.ORDER_NO,
                        USER_ID = User.Identity.Name,
                        TRANSACTION_TYPE = "Purchase",
                        LEDGER_TYPE = "COIN",
                        REFERENCE_ORDER_NO = tracker.ORDER_NO,
                        TRANSACTION_USER_TYPE = "USER"
                    };

                    resultLedger = await masterService.CreateLedgerEntry(ledgerModel);

                }


                if (EventData["OrderType"].ToString() == "SLOT1")
                {
                    var EnrollResult = await publicUserService.EnrollPublicUserForCalendar(new DTO.UserAdminModels.CalendarEnrollModel()
                    {
                        ACTIVITY_NAME = "",
                        RESOURCE_NAME = "",
                        USER_EMAIL = UserIdentity.UserEmail,
                        FormGroupKey = PackageData["formGroupKey"].ToString(),
                        USER_ID = UserIdentity.UserName,
                        participant = new DTO.PublicModels.CalendarParticipantModel()
                        {
                            DESCRIPTION = ""
                        },
                        transaction = new DTO.PublicModels.TransactionMasterModel()
                        {
                            TRAN_USER_ID = UserIdentity.UserName,
                            SLOT = PackageData["Id"].ToString(),
                            RESOURCE = PackageData["resources"].ToString(),
                            ACTIVITY = PackageData["activities"].ToString(),
                            STUDENT = "",
                            REMARKS = "",
                            FEES = "",
                            ATTENDANCE = "NOT-MARKED",
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString()
                        }
                    }, false, tracker.ORDER_NO);
                }
                else if (EventData["OrderType"].ToString() == "SLOT2")
                {
                    var customFormSplit = PackageData["customForms"].ToString().Split(',');
                    var customTitleSplit = PackageData["customTitle"].ToString().Split(',');
                    var customFormIdSplit = PackageData["customFormIds"].ToString().Split(',');

                    List<int> indexes = new List<int>() { 0, 1, 2 };

                    int resourceIndex = Array.IndexOf(customFormIdSplit, PackageData["resources"].ToString());
                    int activityIndex = Array.IndexOf(customFormIdSplit, PackageData["activities"].ToString());
                    int otherFormIndex = indexes.FirstOrDefault(x => x != resourceIndex && x != activityIndex);

                    var EnrollResult = await publicUserService.BookingServiceEvent(new DTO.MarketplaceModels.RequestEventViewModel()
                    {
                        start = Convert.ToDateTime(EventData["start"].ToString()).ToString("yyyy-MM-dd HH:mm"),
                        end = Convert.ToDateTime(EventData["end"].ToString()).ToString("yyyy-MM-dd HH:mm"),

                        resourceId = Convert.ToInt32(PackageData["resources"].ToString()),
                        resourceFormId = Convert.ToInt32(customFormSplit[resourceIndex]),
                        resourceTitle = customTitleSplit[resourceIndex].ToString(),

                        activityTitle = customTitleSplit[activityIndex].ToString(),
                        activityId = Convert.ToInt32(PackageData["activities"].ToString()),
                        activityFormId = Convert.ToInt32(customFormSplit[activityIndex]),

                        otherActivityformId = Convert.ToInt32(customFormSplit[otherFormIndex]),
                        otherActivityId = Convert.ToInt32(customFormIdSplit[otherFormIndex]),

                        calendarCode = PackageData["CALENDAR_CODE"].ToString(),
                        companyCode = PackageData["COMPANY_CODE"].ToString(),
                        eventId = Convert.ToInt32(PackageData["Id"].ToString()),
                        isSlotBooking = (calendarDetails.Data["CALENDAR_TYPE"]?.ToString() == "1") ? true : false
                    }, User.Identity.Name, tracker.ORDER_NO);
                }
                else if (EventData["OrderType"].ToString() == "COURSE")
                {
                    var EnrollResult = await publicUserService.EnrollCourse(new DTO.UserAdminModels.CalendarEnrollModel()
                    {
                        ACTIVITY_NAME = "",
                        RESOURCE_NAME = "",
                        USER_EMAIL = UserIdentity.UserEmail,
                        FormGroupKey = Guid.NewGuid().ToString(),
                        USER_ID = UserIdentity.UserName,
                        participant = new DTO.PublicModels.CalendarParticipantModel()
                        {
                            DESCRIPTION = ""
                        },
                        transaction = new DTO.PublicModels.TransactionMasterModel()
                        {
                            TRAN_USER_ID = UserIdentity.UserName,
                            SLOT = "",
                            RESOURCE = "",
                            ACTIVITY = PackageData["Id"].ToString(),
                            STUDENT = "",
                            REMARKS = "",
                            FEES = "",
                            ATTENDANCE = "NOT-MARKED",
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString()
                        }
                    }, false, tracker.ORDER_NO);
                }

                ViewBag.PaymentId = EventData["OrderNo"].ToString();
                return View("success");
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }


        }

        public async Task<ActionResult> PayPalEventCancel()
        {
            var EnentSessionData = Session["EventCheckoutSession"] as EventCheckout;
            if (EnentSessionData != null)
            {

                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(EnentSessionData.Metadata["Data"]);

                //string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'open',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'open', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = ""
                };

                var data = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["fees_1"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["fees_1"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Card",
                    PAYMENT_ID = PackageData["OrderNo"].ToString(),
                    PLAN_ID = "0",
                    STATUS = "Open",
                    CREDIT_EXPIRE_DATE = DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm"),
                    USER_ID = User.Identity.Name
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);
                ViewBag.PaymentId = PackageData["OrderNo"].ToString();

                Session["EventCheckoutSession"] = null;
                return View("PayPalEventCancel");
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }


        public class EventCheckout
        {
            [JsonProperty("metadata")]
            public Dictionary<string, string> Metadata { get; set; }
            public int UnitAmount { get; set; }
            public string Currency { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string Quantity { get; set; }
            public string ORDER_NO { get; set; }

        }


        public async Task<ActionResult> EventSuccess(string SessionId)
        {
            if (SessionId != null)
            {
                var service = new SessionService();
                var session = service.Get(SessionId);
                IDictionary<string, object> eventData;

                eventData = JsonConvert.DeserializeObject<IDictionary<string, object>>(session.Metadata["Data"]);

                dynamic PackageData;
                if (eventData["OrderType"].ToString() == "COURSE")
                {
                    PackageData = (await publicUserService.GetSingleServiceDetails(eventData["Id"]?.ToString())).Data;
                }
                else
                {
                    PackageData = (await publicUserService.GetSingleEventDetails(eventData["Id"]?.ToString())).Data;
                }


                var calendarDetails = await businessUserService.GetCalendarDetails(PackageData["CALENDAR_CODE"].ToString());

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}', PAYMENT_ID = '{session.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{eventData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = eventData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = session.StripeResponse.Content
                };

                var result = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["fees_1"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["fees_1"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Card",
                    PAYMENT_ID = eventData["OrderNo"].ToString(),
                    PLAN_ID = "0",
                    STATUS = session.Status,
                    CREDIT_EXPIRE_DATE = (eventData["OrderType"].ToString() == "COURSE") ? DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm") : Convert.ToDateTime(eventData["end"].ToString()).ToString("yyyy-MM-dd HH:mm"),
                    USER_ID = User.Identity.Name
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);

                var currentSubscription = await businessUserService.GetUserActiveSubscriptionDetails(UserIdentity.UserName);
                var companySuperUser = await businessUserService.GetCompanySuperUserByCompanyCode(PackageData["COMPANY_CODE"].ToString());
                var barrwayAdminUser = await businessUserService.GetBarrwayAdminAccount();

                // -------- Ledger entries ----------- //
                {
                    LedgerModel ledgerModel;
                    AddUpdateDelete resultLedger;

                    if (currentSubscription.Data != null && companySuperUser.Data != null)
                    {
                        // amount deducted from user entry
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = 0,
                            DEBIT_COIN = Convert.ToDouble(PackageData["fees_1"]),
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = User.Identity.Name,
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "USER"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: transaction fee transferred to barrway admin

                        double paidAmount = Convert.ToDouble(PackageData["fees_1"]);

                        double transactionFee = 0;
                        // Convert.ToDouble(currentSubscription.Data["TRANSACTION_FEE"]?.ToString())
                        if (double.TryParse(currentSubscription.Data["TRANSACTION_FEE"]?.ToString(), out transactionFee))
                        {

                        }
                        double feeAmount = (double)((paidAmount * transactionFee) / 100);
                        double balanceAmount = paidAmount - feeAmount;

                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = feeAmount,
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = "BarrwayAdmin",
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "BARRWAY_ADMIN"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: Balance amount transferred to Company Admin
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = balanceAmount,
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = companySuperUser.Data["USER_ID"]?.ToString(),
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "COMPANY_ADMIN"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);
                    }

                    // Coins entry: Coins credited to user entry
                    ledgerModel = new LedgerModel()
                    {
                        CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                        COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                        CREDIT_COIN = Convert.ToDouble(PackageData["fees_1"]),
                        DEBIT_COIN = 0,
                        ORDER_NO = tracker.ORDER_NO,
                        USER_ID = User.Identity.Name,
                        TRANSACTION_TYPE = "Purchase",
                        LEDGER_TYPE = "COIN",
                        REFERENCE_ORDER_NO = tracker.ORDER_NO,
                        TRANSACTION_USER_TYPE = "USER"
                    };

                    resultLedger = await masterService.CreateLedgerEntry(ledgerModel);

                }


                if (eventData["OrderType"].ToString() == "SLOT1")
                {
                    var EnrollResult = await publicUserService.EnrollPublicUserForCalendar(new DTO.UserAdminModels.CalendarEnrollModel()
                    {
                        ACTIVITY_NAME = "",
                        RESOURCE_NAME = "",
                        USER_EMAIL = UserIdentity.UserEmail,
                        FormGroupKey = PackageData["formGroupKey"].ToString(),
                        USER_ID = UserIdentity.UserName,
                        participant = new DTO.PublicModels.CalendarParticipantModel()
                        {
                            DESCRIPTION = ""
                        },
                        transaction = new DTO.PublicModels.TransactionMasterModel()
                        {
                            TRAN_USER_ID = UserIdentity.UserName,
                            SLOT = PackageData["Id"].ToString(),
                            RESOURCE = PackageData["resources"].ToString(),
                            ACTIVITY = PackageData["activities"].ToString(),
                            STUDENT = "",
                            REMARKS = "",
                            FEES = "",
                            ATTENDANCE = "NOT-MARKED",
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString()
                        }
                    }, false, tracker.ORDER_NO);
                }
                else if (eventData["OrderType"].ToString() == "SLOT2")
                {
                    var customFormSplit = PackageData["customForms"].ToString().Split(',');
                    var customTitleSplit = PackageData["customTitle"].ToString().Split(',');
                    var customFormIdSplit = PackageData["customFormIds"].ToString().Split(',');

                    List<int> indexes = new List<int>() { 0, 1, 2 };

                    int resourceIndex = Array.IndexOf(customFormIdSplit, PackageData["resources"].ToString());
                    int activityIndex = Array.IndexOf(customFormIdSplit, PackageData["activities"].ToString());
                    int otherFormIndex = indexes.FirstOrDefault(x => x != resourceIndex && x != activityIndex);

                    var EnrollResult = await publicUserService.BookingServiceEvent(new DTO.MarketplaceModels.RequestEventViewModel()
                    {
                        start = Convert.ToDateTime(eventData["start"].ToString()).ToString("yyyy-MM-dd HH:mm"),
                        end = Convert.ToDateTime(eventData["end"].ToString()).ToString("yyyy-MM-dd HH:mm"),

                        resourceId = Convert.ToInt32(PackageData["resources"].ToString()),
                        resourceFormId = Convert.ToInt32(customFormSplit[resourceIndex]),
                        resourceTitle = customTitleSplit[resourceIndex].ToString(),

                        activityTitle = customTitleSplit[activityIndex].ToString(),
                        activityId = Convert.ToInt32(PackageData["activities"].ToString()),
                        activityFormId = Convert.ToInt32(customFormSplit[activityIndex]),

                        otherActivityformId = Convert.ToInt32(customFormSplit[otherFormIndex]),
                        otherActivityId = Convert.ToInt32(customFormIdSplit[otherFormIndex]),

                        calendarCode = PackageData["CALENDAR_CODE"].ToString(),
                        companyCode = PackageData["COMPANY_CODE"].ToString(),
                        eventId = Convert.ToInt32(PackageData["Id"].ToString()),
                        isSlotBooking = (calendarDetails.Data["CALENDAR_TYPE"]?.ToString() == "1") ? true : false
                    }, User.Identity.Name, tracker.ORDER_NO);
                }
                else if (eventData["OrderType"].ToString() == "COURSE")
                {
                    var EnrollResult = await publicUserService.EnrollCourse(new DTO.UserAdminModels.CalendarEnrollModel()
                    {
                        ACTIVITY_NAME = "",
                        RESOURCE_NAME = "",
                        USER_EMAIL = UserIdentity.UserEmail,
                        FormGroupKey = Guid.NewGuid().ToString(),
                        USER_ID = UserIdentity.UserName,
                        participant = new DTO.PublicModels.CalendarParticipantModel()
                        {
                            DESCRIPTION = ""
                        },
                        transaction = new DTO.PublicModels.TransactionMasterModel()
                        {
                            TRAN_USER_ID = UserIdentity.UserName,
                            SLOT = "",
                            RESOURCE = "",
                            ACTIVITY = PackageData["Id"].ToString(),
                            STUDENT = "",
                            REMARKS = "",
                            FEES = "",
                            ATTENDANCE = "NOT-MARKED",
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString()
                        }
                    }, false, tracker.ORDER_NO);
                }

                ViewBag.PaymentId = eventData["OrderNo"].ToString();
                return View("success");
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }

        public async Task<ActionResult> EventCancel(string SessionId)
        {
            if (SessionId != null)
            {
                var service = new SessionService();
                var session = service.Get(SessionId);
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(session.Metadata["Data"]);

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = session.StripeResponse.Content
                };

                var data = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["fees_1"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["fees_1"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Card",
                    PAYMENT_ID = PackageData["OrderNo"].ToString(),
                    PLAN_ID = "0",
                    STATUS = session.Status,
                    CREDIT_EXPIRE_DATE = DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm"),
                    USER_ID = User.Identity.Name
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);
                ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                return View("cancel");
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }

        #endregion

        #region Public User Payment
        [HttpPost]
        public async Task<ActionResult> OrderDetails(string Id)
        {
            var PackageData = await masterService.GetSingleCalendarPackage(Id);

            OrderModel order = new OrderModel()
            {
                ORDER_COIN = Convert.ToDouble(PackageData.Data["PACKAGE_COIN"]),
                CALENDAR_CODE = PackageData.Data["CALENDAR_CODE"].ToString(),
                PAYMENT_TYPE = "STRIPE",
                PACKAGE_ID = Id,
                ORDER_PRICE = Convert.ToDouble(PackageData.Data["PACKAGE_PRICE"]),
                ORDER_QTY = 1,
                ORDER_TYPE = "PACKAGE",
                USER_ID = User.Identity.Name,
                PAYMENT_ID = "",
                PAYMENT_STATUS = ""
            };

            var result = await masterService.CreateOrder(order);

            order.ORDER_NO = result.Data;

            OrderDetailsViewModel orderDetailsViewModel = new OrderDetailsViewModel()
            {
                Order = order,
                CalendarPackageModel = new CalendarPackageModel()
                {
                    CALENDAR_CODE = order.CALENDAR_CODE,
                    COMPANY_CODE = PackageData.Data["COMPANY_CODE"].ToString(),
                    PACKAGE_COIN = Convert.ToDouble(PackageData.Data["PACKAGE_COIN"]),
                    PACKAGE_DESCRIPTION = PackageData.Data["PACKAGE_DESCRIPTION"]?.ToString(),
                    PACKAGE_NAME = PackageData.Data["PACKAGE_NAME"]?.ToString(),
                    PACKAGE_PRICE = Convert.ToDouble(PackageData.Data["PACKAGE_PRICE"]),
                    PACKAGE_SEQUENCE = Convert.ToDouble(PackageData.Data["PACKAGE_SEQUENCE"])
                }
            };

            if (result.Status)
            {
                return View(orderDetailsViewModel);
                //OrderNo = result.Data;
            }
            else
            {
                return RedirectToAction("OrderFailed");
            }
        }


        [HttpPost]
        public async Task<ActionResult> CreateCheckoutSession(OrderModel model)
        {
            string UserId = User.Identity.Name;
            string OrderNo = model.ORDER_NO;

            var PackageData = await masterService.GetSingleCalendarPackage(model.PACKAGE_ID);

            PackageData.Data.Add("OrderNo", OrderNo);
            try
            {
                var temp = JsonConvert.SerializeObject(PackageData.Data);

                Dictionary<string, string> metaData = new Dictionary<string, string>();

                metaData.Add("Data", temp.ToString());

                if (model.PAYMENT_TYPE == "STRIPE")
                {



                    var options = new SessionCreateOptions
                    {
                        LineItems = new List<SessionLineItemOptions>
                    {
                      new SessionLineItemOptions
                      {
                            PriceData = new SessionLineItemPriceDataOptions
                            {
                               UnitAmount = Convert.ToInt32(PackageData.Data["PACKAGE_PRICE"])*100,
                               Currency = "hkd",
                               ProductData = new SessionLineItemPriceDataProductDataOptions
                               {
                                   Name = PackageData.Data["PACKAGE_NAME"]?.ToString(),
                                   Description = PackageData.Data["PACKAGE_DESCRIPTION"]?.ToString()
                               }

                            },
                            Quantity = 1
                      }
                    },
                        Mode = "payment",
                        Metadata = metaData,
                        SuccessUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/success?SessionId={CHECKOUT_SESSION_ID}",
                        CancelUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/cancel?SessionId={CHECKOUT_SESSION_ID}"
                    };

                    var service = new SessionService();
                    Session session = service.Create(options);

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = OrderNo,
                        PAYMENT_REQUEST_JSON = JsonConvert.SerializeObject(options),
                        REQUEST_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };

                    var resultTracker = await masterService.CreatePaymentTracker(tracker);

                    Response.Headers.Add("Location", session.Url);
                }

                if (model.PAYMENT_TYPE == "PAYPAL")
                {




                    var data = new CheckoutSession
                    {
                        Metadata = metaData,
                        UnitAmount = Convert.ToInt32(PackageData.Data["PACKAGE_PRICE"]),
                        Currency = "hkd",
                        Name = PackageData.Data["PACKAGE_NAME"]?.ToString(),
                        Description = PackageData.Data["PACKAGE_DESCRIPTION"]?.ToString(),
                        Quantity = "1",
                        ORDER_NO = OrderNo


                    };



                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = OrderNo,
                        PAYMENT_REQUEST_JSON = "",
                        REQUEST_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };

                    var resultTracker = await masterService.CreatePaymentTracker(tracker);

                    Session["CheckoutSession"] = data;
                    return RedirectToAction("SessionPaypal");



                }



            }
            catch (Exception ex)
            {

            }

            return new HttpStatusCodeResult(303);
        }

        public class CheckoutSession
        {
            [JsonProperty("metadata")]
            public Dictionary<string, string> Metadata { get; set; }
            public int UnitAmount { get; set; }
            public string Currency { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string Quantity { get; set; }
            public string ORDER_NO { get; set; }

        }

        public ActionResult SessionPaypal(string Cancel = null)
        {

            //getting the apiContext
            APIContext apiContext = PaypalConfiguration.GetAPIContext();

            var plan = Session["CheckoutSession"] as CheckoutSession;



            try
            {
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);
                //A resource representing a Payer that funds a payment Payment Method as paypal
                //Payer Id will be returned when payment proceeds or click to pay
                string payerId = Request.Params["PayerID"];
                if (string.IsNullOrEmpty(payerId) && string.IsNullOrEmpty(Cancel))
                {

                    string baseURI = ConfigurationManager.AppSettings["baseurl"] + "/Payment/SessionPaypal?";

                    var guid = Convert.ToString((new Random()).Next(100000));
                    var createdPayment = this.CreateSessionPaypalPayment(apiContext, baseURI + "guid=" + guid);
                    //get links returned from paypal in response to Create function call
                    var links = createdPayment.links.GetEnumerator();
                    string paypalRedirectUrl = null;
                    while (links.MoveNext())
                    {
                        Links lnk = links.Current;
                        if (lnk.rel.ToLower().Trim().Equals("approval_url"))
                        {
                            //saving the payapalredirect URL to which user will be redirected for payment
                            paypalRedirectUrl = lnk.href;
                        }
                    }
                    // saving the paymentID in the key guid
                    Session.Add(guid, createdPayment.id);

                    JavaScriptSerializer js = new JavaScriptSerializer();
                    var requestJson = js.Serialize(createdPayment);

                    var paymentTracker = new { ORDER_NO = PackageData["OrderNo"], PAYMENT_REQUESTDATA = requestJson, PAYMENT_REQUEST_DATETIME = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
                    //await AddPaymentTracker(paymentTracker);
                    return Redirect(paypalRedirectUrl);
                }

                else if (!string.IsNullOrEmpty(Cancel) && Cancel == "true")
                {

                    //await customServiceRepository.UpdatePaymentStatus(requestPayment.orderno, "cancel");

                    return Redirect("/Payment/SessionPaypalcancel");
                }
                else
                {
                    // This function exectues after receving all parameters for the payment
                    var guid = Request.Params["guid"];
                    var executedPayment = ExecutePayment(apiContext, payerId, Session[guid] as string);
                    //If executed payment failed then we will show payment failure message to user
                    if (executedPayment.state.ToLower() != "approved")
                    {
                        return View("paymentfailed");
                    }
                }
            }
            catch (Exception ex)
            {
                return View("paymentfailed");
            }
            //on successful payment, show success page to user.
            return View("SuccessView");
        }


        private Payment CreateSessionPaypalPayment(APIContext apiContext, string redirectUrl)
        {

            var plan = Session["CheckoutSession"] as CheckoutSession;

            var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);


            var itemName = plan.Name;
            string price = plan.UnitAmount.ToString();
            //string price = "1";
            string quantity = "1";
            string description = plan.Description.ToString();
            string tolPrice = (decimal.Parse(price) * int.Parse(quantity)).ToString();
            var payer = new Payer()
            {
                payment_method = "paypal"
            };
            var itemList = new ItemList()
            {
                items = new List<Item>()
            };

            for (int i1 = 0; i1 < int.Parse(quantity); i1++)
            {
                itemList.items.Add(new Item()
                {
                    name = itemName,
                    currency = "HKD",
                    price = price,
                    //price = i.ToString(),
                    //quantity = quantity
                    quantity = "1"
                });
            }
            var amount = new PayPal.Api.Amount()
            {
                currency = "HKD",
                total = price
                //total = tolPrice
            };
            var transactionList = new List<Transaction>();

            transactionList.Add(new Transaction()
            {
                description = description,
                amount = amount,
                item_list = itemList
            });
            var redirUrls = new RedirectUrls()
            {
                cancel_url = redirectUrl + "&Cancel=true",
                return_url = ConfigurationManager.AppSettings["baseurl"] + "Payment/SessionPaypalsuccess"
            };
            this.payment = new Payment()
            {
                intent = "sale",
                payer = payer,
                transactions = transactionList,
                redirect_urls = redirUrls
            };
            return this.payment.Create(apiContext);

        }



        public async Task<ActionResult> SessionPaypalsuccess()
        {

            try
            {


                var plan = Session["CheckoutSession"] as CheckoutSession;

                if (plan != null)
                {

                    var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);


                    //string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'Complete',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                    string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'complete', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                    var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = PackageData["OrderNo"].ToString(),
                        PAYMENT_REQUEST_JSON = "",
                        RESPONSE_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };

                    var result = await masterService.CreatePaymentTracker(tracker);

                    PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                    {
                        B_COIN_PURCHASE = Convert.ToDouble(PackageData["PACKAGE_COIN"]),
                        CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                        COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                        CLIENT_PAID_HKD = Convert.ToDouble(PackageData["PACKAGE_PRICE"]),
                        PAID_DATE = DateTimeUtility.Now(),
                        METHOD = "PayPal",
                        PAYMENT_ID = PackageData["OrderNo"].ToString(),
                        PLAN_ID = (PackageData["Id"]).ToString(),
                        STATUS = "complete",
                        CREDIT_EXPIRE_DATE = DateTimeUtility.Now().AddMonths(Convert.ToInt32(PackageData["VALIDITY_IN_MONTHS"])).ToString("yyyy-MM-dd HH:mm"),
                        USER_ID = User.Identity.Name
                    };

                    var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);

                    var currentSubscription = await businessUserService.GetUserActiveSubscriptionDetails(UserIdentity.UserName);
                    var companySuperUser = await businessUserService.GetCompanySuperUserByCompanyCode(PackageData["COMPANY_CODE"].ToString());
                    var barrwayAdminUser = await businessUserService.GetBarrwayAdminAccount();

                    // -------- Ledger entries ----------- //
                    {
                        LedgerModel ledgerModel;
                        AddUpdateDelete resultLedger;

                        if (currentSubscription.Data != null && companySuperUser.Data != null)
                        {
                            // amount deducted from user entry
                            ledgerModel = new LedgerModel()
                            {
                                CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                                COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                                CREDIT_COIN = 0,
                                DEBIT_COIN = Convert.ToDouble(PackageData["PACKAGE_PRICE"]),
                                ORDER_NO = tracker.ORDER_NO,
                                USER_ID = User.Identity.Name,
                                TRANSACTION_TYPE = "Purchase",
                                LEDGER_TYPE = "PRICE",
                                REFERENCE_ORDER_NO = tracker.ORDER_NO,
                                TRANSACTION_USER_TYPE = "USER"
                            };

                            resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                            // payment adjustment: transaction fee transferred to barrway admin
                            double transactionFee = 0;
                            if (currentSubscription.Data["TRANSACTION_FEE"]?.ToString() != "")
                            {
                                transactionFee = Convert.ToDouble(currentSubscription.Data["TRANSACTION_FEE"]?.ToString());
                            }

                            double paidAmount = Convert.ToDouble(PackageData["PACKAGE_PRICE"]);

                            double feeAmount = (double)((paidAmount * transactionFee) / 100);
                            double balanceAmount = paidAmount - feeAmount;

                            ledgerModel = new LedgerModel()
                            {
                                CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                                COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                                CREDIT_COIN = feeAmount,
                                DEBIT_COIN = 0,
                                ORDER_NO = tracker.ORDER_NO,
                                USER_ID = "BarrwayAdmin",
                                TRANSACTION_TYPE = "Purchase",
                                LEDGER_TYPE = "PRICE",
                                REFERENCE_ORDER_NO = tracker.ORDER_NO,
                                TRANSACTION_USER_TYPE = "BARRWAY_ADMIN"
                            };

                            resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                            // payment adjustment: Balance amount transferred to Company Admin
                            ledgerModel = new LedgerModel()
                            {
                                CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                                COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                                CREDIT_COIN = balanceAmount,
                                DEBIT_COIN = 0,
                                ORDER_NO = tracker.ORDER_NO,
                                USER_ID = companySuperUser.Data["USER_ID"]?.ToString(),
                                TRANSACTION_TYPE = "Purchase",
                                LEDGER_TYPE = "PRICE",
                                REFERENCE_ORDER_NO = tracker.ORDER_NO,
                                TRANSACTION_USER_TYPE = "COMPANY_ADMIN"
                            };

                            resultLedger = await masterService.CreateLedgerEntry(ledgerModel);
                        }

                        // Coins entry: Coins credited to user entry
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = Convert.ToDouble(PackageData["PACKAGE_COIN"]),
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = User.Identity.Name,
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "COIN",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "USER"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);

                    }

                    ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                    Session["CheckoutSession"] = null;
                    return View();
                }
                else
                {
                    return RedirectToAction("Index", "Marketplace");
                }
            }
            catch (Exception ex)
            {
                return RedirectToAction("Index", "Marketplace");
            }


        }

        public async Task<ActionResult> SessionPaypalcancel(string SessionId)
        {
            var plan = Session["CheckoutSession"] as CheckoutSession;

            if (plan != null)
            {

                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);

                //string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'Open',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = 'Open', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = ""
                };

                var data = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["PACKAGE_COIN"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["PACKAGE_PRICE"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Card",
                    PAYMENT_ID = "",
                    PLAN_ID = (PackageData["Id"]).ToString(),
                    CREDIT_EXPIRE_DATE = DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm"),
                    STATUS = "Open"
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);
                ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }




        public async Task<ActionResult> OrderFailed()
        {
            return View();
        }

        public async Task<ActionResult> success(string SessionId)
        {
            if (SessionId != null)
            {
                var service = new SessionService();
                var session = service.Get(SessionId);
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(session.Metadata["Data"]);

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = session.StripeResponse.Content
                };

                var result = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["PACKAGE_COIN"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["PACKAGE_PRICE"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Card",
                    PAYMENT_ID = PackageData["OrderNo"].ToString(),
                    PLAN_ID = (PackageData["Id"]).ToString(),
                    STATUS = session.Status,
                    CREDIT_EXPIRE_DATE = DateTimeUtility.Now().AddMonths(Convert.ToInt32(PackageData["VALIDITY_IN_MONTHS"])).ToString("yyyy-MM-dd HH:mm"),
                    USER_ID = User.Identity.Name
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);

                var currentSubscription = await businessUserService.GetUserActiveSubscriptionDetails(UserIdentity.UserName);
                var companySuperUser = await businessUserService.GetCompanySuperUserByCompanyCode(PackageData["COMPANY_CODE"].ToString());
                var barrwayAdminUser = await businessUserService.GetBarrwayAdminAccount();

                // -------- Ledger entries ----------- //
                {
                    LedgerModel ledgerModel;
                    AddUpdateDelete resultLedger;

                    if (currentSubscription.Data != null && companySuperUser.Data != null)
                    {
                        // amount deducted from user entry
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = 0,
                            DEBIT_COIN = Convert.ToDouble(PackageData["PACKAGE_PRICE"]),
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = User.Identity.Name,
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "USER"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: transaction fee transferred to barrway admin

                        double paidAmount = Convert.ToDouble(PackageData["PACKAGE_PRICE"]);
                        double transactionFee = Convert.ToDouble(currentSubscription.Data["TRANSACTION_FEE"]?.ToString());
                        double feeAmount = (double)((paidAmount * transactionFee) / 100);
                        double balanceAmount = paidAmount - feeAmount;

                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = feeAmount,
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = "BarrwayAdmin",
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "BARRWAY_ADMIN"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: Balance amount transferred to Company Admin
                        ledgerModel = new LedgerModel()
                        {
                            CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                            COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                            CREDIT_COIN = balanceAmount,
                            DEBIT_COIN = 0,
                            ORDER_NO = tracker.ORDER_NO,
                            USER_ID = companySuperUser.Data["USER_ID"]?.ToString(),
                            TRANSACTION_TYPE = "Purchase",
                            LEDGER_TYPE = "PRICE",
                            REFERENCE_ORDER_NO = tracker.ORDER_NO,
                            TRANSACTION_USER_TYPE = "COMPANY_ADMIN"
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);
                    }

                    // Coins entry: Coins credited to user entry
                    ledgerModel = new LedgerModel()
                    {
                        CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                        COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                        CREDIT_COIN = Convert.ToDouble(PackageData["PACKAGE_COIN"]),
                        DEBIT_COIN = 0,
                        ORDER_NO = tracker.ORDER_NO,
                        USER_ID = User.Identity.Name,
                        TRANSACTION_TYPE = "Purchase",
                        LEDGER_TYPE = "COIN",
                        REFERENCE_ORDER_NO = tracker.ORDER_NO,
                        TRANSACTION_USER_TYPE = "USER"
                    };

                    resultLedger = await masterService.CreateLedgerEntry(ledgerModel);

                }

                ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }


        }

        public async Task<ActionResult> cancel(string SessionId)
        {
            if (SessionId != null)
            {
                var service = new SessionService();
                var session = service.Get(SessionId);
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(session.Metadata["Data"]);

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = session.StripeResponse.Content
                };

                var data = await masterService.CreatePaymentTracker(tracker);

                PaymentHistoryModel paymentHistoryModel = new PaymentHistoryModel()
                {
                    B_COIN_PURCHASE = Convert.ToDouble(PackageData["PACKAGE_COIN"]),
                    CALENDAR_CODE = PackageData["CALENDAR_CODE"].ToString(),
                    COMPANY_CODE = PackageData["COMPANY_CODE"].ToString(),
                    CLIENT_PAID_HKD = Convert.ToDouble(PackageData["PACKAGE_PRICE"]),
                    PAID_DATE = DateTimeUtility.Now(),
                    METHOD = "Card",
                    PAYMENT_ID = session.PaymentIntentId,
                    PLAN_ID = (PackageData["Id"]).ToString(),
                    CREDIT_EXPIRE_DATE = DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm"),
                    STATUS = session.Status
                };

                var resultPaymentHistory = await masterService.CreatePaymentHistory(paymentHistoryModel);
                ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }
        #endregion

        #region Business User Payment
        [HttpPost]
        public async Task<ActionResult> BusinessOrderDetails(string Id, bool isMonthly, string companyId)
        {
            var userDetails = await publicUserService.GetSinglePublicUserAccount(UserIdentity.UserName);

            var PackageData = await masterService.GetSingleCompanyPackage(Id);

            Stripe.PaymentMethod PaymentMethod = null;

            if (userDetails.Status && userDetails.Data != null)
            {
                if (!string.IsNullOrEmpty(userDetails.Data["STRIPE_DEFAULT_PAYMENT_METHOD_ID"]?.ToString()))
                {
                    var service = new PaymentMethodService();
                    PaymentMethod = service.Get(userDetails.Data["STRIPE_DEFAULT_PAYMENT_METHOD_ID"]?.ToString());
                }
            }


            StripePaymentMethodViewModel paymentMethodViewModel = new StripePaymentMethodViewModel();

            if (PaymentMethod != null)
            {
                paymentMethodViewModel = new StripePaymentMethodViewModel()
                {
                    Id = PaymentMethod.Id?.ToString(),
                    Name = PaymentMethod.Card.Brand?.ToString(),
                    Type = PaymentMethod.Type?.ToString(),
                    number = "**** **** **** " + PaymentMethod.Card.Last4?.ToString(),
                    expiry = PaymentMethod.Card.ExpMonth + "/" + PaymentMethod.Card.ExpYear
                };
            }

            var checkResult = await businessUserService.CheckValidationsForSubscription(Id, UserIdentity.UserName, UserIdentity.UserID);

            if (!checkResult.Status)
            {
                TempData["ErrorMessage"] = checkResult.Message;
                return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
            }

            if (PackageData.Data["IS_FREE_PLAN"]?.ToString() == "Y")
            {
                isMonthly = true;
            }

            int mandatoryMinimumMonths = 1;

            if (Convert.ToDouble(checkResult.Data) > 0)
            {
                if (isMonthly && Convert.ToDouble(PackageData.Data["PLAN_PRICE"]?.ToString()) < Convert.ToDouble(checkResult.Data))
                {
                    mandatoryMinimumMonths = (int)(Convert.ToDouble(checkResult.Data) / Convert.ToDouble(PackageData.Data["PLAN_PRICE"]?.ToString()));
                }
            }

            ViewBag.mandatoryMinimumMonths = mandatoryMinimumMonths;


            BusinessOrderModel order = new BusinessOrderModel()
            {
                PAYMENT_TYPE = "STRIPE",
                PACKAGE_ID = Id,
                BOOKING_SESSION_COMPANY = PackageData.Data["VALID_BOOKING_SESSION"]?.ToString(),
                CALENDAR_AVAILABLE = PackageData.Data["NUM_OF_AVAIL_CLR"]?.ToString(),
                COMPANY_ID = companyId,
                IS_MONTHLY = (isMonthly) ? "Y" : "N",
                PLAN_DESCRIPTION = PackageData.Data["PLAN_DESC"]?.ToString(),
                PLAN_NAME = PackageData.Data["PLAN_NAME"]?.ToString(),
                SESSION_MONTH_COMPANY = PackageData.Data["VALID_SESSIONS"]?.ToString(),
                VALIDITY_MONTHS = (isMonthly) ? mandatoryMinimumMonths : 12,
                VALID_TILL = (isMonthly) ? DateTimeUtility.Now().AddMonths(mandatoryMinimumMonths).ToString("yyyy-MM-dd HH:mm") : DateTimeUtility.Now().AddYears(1).ToString("yyyy-MM-dd HH:mm"),
                ORDER_PRICE = (isMonthly) ? Convert.ToDouble(PackageData.Data["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(PackageData.Data["YEARA_PRICE"]?.ToString()) * 12,
                UPGRADE_PACKAGE_ADJUSTMENT = Convert.ToDouble(checkResult.Data),
                ORDER_QTY = 1,
                TRANSACTION_FEE = Convert.ToDouble(PackageData.Data["PAYMENT_TRAN_FEE"]?.ToString()),
                USER_ID = User.Identity.Name,
                PAYMENT_ID = "",
                PAYMENT_STATUS = "",
                ADMIN_AVAILABLE = PackageData.Data["COMPANY_ADMIN"]?.ToString(),
                COMPANY_AVAILABLE = PackageData.Data["AVAILABLE_COMPANY"]?.ToString(),
                IS_ACTIVE = (PackageData.Data["IS_FREE_PLAN"]?.ToString() == "Y") ? "Y" : "N",
                IS_FREE_PLAN = PackageData.Data["IS_FREE_PLAN"]?.ToString(),
                CHANGE_TYPE = (await businessUserService.GetPackageChangeType(Id, UserIdentity.UserName)).Data
            };

            if (PackageData.Data["IS_FREE_PLAN"]?.ToString() == "Y")
            {
                order.PAYMENT_DATE = DateTimeUtility.Now();
            }

            var result = await masterService.CreateBusinessOrder(order);
            if (result.Status)
            {
                order.ORDER_NO = result.Data;

                if (order.IS_FREE_PLAN == "Y")
                {
                    TempData["SuccessMessage"] = "Your free plan has been activated successfully!";
                    TempData["ReturnUrl"] = "/BusinessAdmin/Dashboard";

                    return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
                }

                BusinessOrderDetailsViewModel orderDetailsViewModel = new BusinessOrderDetailsViewModel()
                {
                    Order = order,
                    DefaultPayment = paymentMethodViewModel
                };

                Session["BusinessOrder"] = orderDetailsViewModel;

                if (result.Status)
                {
                    return View(orderDetailsViewModel);
                    //OrderNo = result.Data;
                }
                else
                {
                    return RedirectToAction("BusinessOrderFailed");
                }
            }
            else
            {
                return RedirectToAction("BusinessOrderFailed");
            }
        }

        [HttpPost]
        public async Task<ActionResult> CreateBusinessCheckoutSession(BusinessOrderModel model)
        {
            string UserId = UserIdentity.UserName;
            string OrderNo = model.ORDER_NO;

            if (model.PAYMENT_TYPE == null || model.PAYMENT_TYPE == "")
            {
                TempData["WarningMessage"] = "please select Pyment type !";
                return RedirectToAction("BusinessOrderDetails", "Payment");
            }

            if (!string.IsNullOrEmpty(model.PROMOTION_CODE))
            {
                // check if the promotion code is valid or not

                var promotionCodeValidation = await businessUserService.ValidatePromotionCode(model.PROMOTION_CODE, UserIdentity.UserName, model.ORDER_NO);

                if (!promotionCodeValidation.Status)
                {
                    BusinessOrderDetailsViewModel orderDetailsViewModel = Session["BusinessOrder"] as BusinessOrderDetailsViewModel;

                    orderDetailsViewModel.PromotionCode = "";
                    orderDetailsViewModel.Order.PROMOTION_CODE = "";
                    orderDetailsViewModel.PromotionDetails = "";

                    ViewBag.ErrorMessage = promotionCodeValidation.Message;
                    return View("BusinessOrderDetails", model);
                }
            }

            var orderData = await businessUserService.GetSingleBusinessOrder(OrderNo);

            var PackageData = await masterService.GetSingleCompanyPackage(model.PACKAGE_ID);
            PackageData.Data.Add("OrderNo", OrderNo);
            PackageData.Data.Add("CompanyId", model.COMPANY_ID);
            PackageData.Data.Add("PromotionCode", model.PROMOTION_CODE);

            orderData.Data["PAYMENT_TYPE"] = model.PAYMENT_TYPE;

            var promotionCodeData = (await businessUserService.GetSinglePromotionCode(model.PROMOTION_CODE)).Data as IDictionary<string, object>;
            int promotionCodeDays = 0;
            int trialPeriod = 0;

            if (promotionCodeData != null)
            {
                if (!string.IsNullOrEmpty(promotionCodeData["FREE_DURATION_PERIOD"]?.ToString()))
                {
                    TimeSpan ts1 = (DateTime.Now.AddMonths(Convert.ToInt32(promotionCodeData["FREE_DURATION_PERIOD"]?.ToString())).Date - DateTimeUtility.Now().Date);
                    promotionCodeDays = ts1.Days;
                }
            }

            try
            {
                var temp = JsonConvert.SerializeObject(PackageData.Data);

                Dictionary<string, string> metaData = new Dictionary<string, string>();

                metaData.Add("Data", temp.ToString());

                double priceAfterAdjustment = 0, originalOrderPrice = 0;

                if (orderData.Data["IS_MONTHLY"]?.ToString() == "Y")
                {
                    originalOrderPrice = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) * model.VALIDITY_MONTHS);
                    priceAfterAdjustment = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) * model.VALIDITY_MONTHS) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString());
                }
                else
                {
                    originalOrderPrice = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()));
                    priceAfterAdjustment = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString())) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString());
                }

                string query = $@"update BUSINESS_ORDER_MASTER_1970 set VALID_TILL = '{DateTimeUtility.Now().AddMonths(model.VALIDITY_MONTHS).ToString("yyyy-MM-dd HH:mm")}', VALIDITY_MONTHS = {model.VALIDITY_MONTHS},PAYMENT_TYPE='{model.PAYMENT_TYPE}', ORDER_PRICE = '{originalOrderPrice}' where ORDER_NO = '{OrderNo}'";

                var updateOrderResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                if (model.PAYMENT_TYPE == "STRIPE")
                {
                    var sessionSubscriptionDataOption = new SessionSubscriptionDataOptions();
                    string priceId = "";
                    string initialPriceId = "";
                    double setupFee = 0.0;
                    bool isSchedule = false;

                    if (priceAfterAdjustment <= 0)
                    {
                        // case upgrade or downgrade and user don't have to pay anything
                        // package upgrade no need to take payment
                        // case when purchase package price is less than previously paid price
                        // need to give a trial period of x months, min. 1 and subscribe to a new package

                        TimeSpan ts1 = (DateTime.Now.AddMonths(Convert.ToInt32(model.VALIDITY_MONTHS)).Date - DateTimeUtility.Now().Date);
                        trialPeriod = ts1.Days;

                        var priceOptions = new PriceCreateOptions
                        {
                            Currency = "hkd",
                            UnitAmount = (long)((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? Convert.ToDouble(PackageData.Data["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(originalOrderPrice)) * 100,
                            Recurring = new PriceRecurringOptions { Interval = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "month" : "year") },
                            ProductData = new PriceProductDataOptions
                            {
                                Name = PackageData.Data["PLAN_NAME"]?.ToString()
                            },
                        };
                        var priceService = new PriceService();
                        var priceCreation = priceService.Create(priceOptions);
                        priceId = priceCreation.Id;

                    }
                    else
                    {
                        // implement payment module

                        if (Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString()) > 0)
                        {
                            // user is doing a price upgrade
                            // case upgrade or downgrade and user have to pay the balance for first installment and 
                            // in this case first payment will be different and rest of the payments will be different

                            trialPeriod = 0;
                            setupFee = priceAfterAdjustment;

                            var initialPriceOptions = new PriceCreateOptions
                            {
                                Currency = "hkd",
                                UnitAmount = (long)Convert.ToDouble(setupFee) * 100,
                                Recurring = new PriceRecurringOptions { Interval = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "month" : "year") },
                                ProductData = new PriceProductDataOptions
                                {
                                    Name = PackageData.Data["PLAN_NAME"]?.ToString()
                                },
                            };
                            var initialPriceService = new PriceService();
                            var initialPriceCreation = initialPriceService.Create(initialPriceOptions);
                            initialPriceId = initialPriceCreation.Id;

                            var priceOptions = new PriceCreateOptions
                            {
                                Currency = "hkd",
                                UnitAmount = (long)Convert.ToDouble(originalOrderPrice) * 100,
                                Recurring = new PriceRecurringOptions { Interval = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "month" : "year") },
                                ProductData = new PriceProductDataOptions
                                {
                                    Name = PackageData.Data["PLAN_NAME"]?.ToString()
                                },
                            };
                            var priceService = new PriceService();
                            var priceCreation = priceService.Create(priceOptions);
                            priceId = priceCreation.Id;
                        }
                        else
                        {
                            // user has not previous balance need to setup his subscription from scratch and cancel any existing subscription

                            trialPeriod = 0;

                            var priceOptions = new PriceCreateOptions
                            {
                                Currency = "hkd",
                                UnitAmount = (long)Convert.ToDouble(originalOrderPrice) * 100,
                                Recurring = new PriceRecurringOptions { Interval = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "month" : "year") },
                                ProductData = new PriceProductDataOptions
                                {
                                    Name = PackageData.Data["PLAN_NAME"]?.ToString()
                                },
                            };
                            var priceService = new PriceService();
                            var priceCreation = priceService.Create(priceOptions);
                            priceId = priceCreation.Id;
                        }
                    }

                    if (promotionCodeDays > 0 || trialPeriod > 0)
                    {
                        if (setupFee > 0)
                        {
                            // create a schedule
                            // customer id will always be present
                            isSchedule = true;
                            sessionSubscriptionDataOption = new SessionSubscriptionDataOptions()
                            {
                                TrialPeriodDays = (long)(promotionCodeDays + trialPeriod),
                                TrialSettings = new SessionSubscriptionDataTrialSettingsOptions
                                {
                                    EndBehavior = new SessionSubscriptionDataTrialSettingsEndBehaviorOptions
                                    {
                                        MissingPaymentMethod = "cancel",
                                    },
                                },
                            };
                        }
                        else
                        {
                            isSchedule = false;
                            sessionSubscriptionDataOption = new SessionSubscriptionDataOptions()
                            {
                                TrialPeriodDays = (long)(promotionCodeDays + trialPeriod),
                                TrialSettings = new SessionSubscriptionDataTrialSettingsOptions
                                {
                                    EndBehavior = new SessionSubscriptionDataTrialSettingsEndBehaviorOptions
                                    {
                                        MissingPaymentMethod = "cancel",
                                    },
                                },
                            };
                        }

                    }
                    else
                    {
                        if (setupFee > 0)
                        {
                            isSchedule = true;
                        }
                        else
                        {
                            isSchedule = false;
                        }
                    }

                    var options = new SessionCreateOptions();
                    var subscriptionScheduleService = new SubscriptionScheduleService();
                    var companyDetails = await publicUserService.GetSinglePublicUserAccount(UserIdentity.UserName);

                    if (isSchedule)
                    {
                        // trial period will be 0
                        // promotion can be there
                        if (promotionCodeDays > 0)
                        {
                            // schedule type subscriptions
                            var scheduleOptions = new SubscriptionScheduleCreateOptions
                            {
                                Customer = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString(),
                                StartDate = DateTimeUtility.Now(), // Or a specific date
                                Metadata = metaData,
                                Phases = new List<SubscriptionSchedulePhaseOptions>
                                {
                                    // First phase for the trial period free months/days
                                    new SubscriptionSchedulePhaseOptions
                                    {
                                        Items = new List<SubscriptionSchedulePhaseItemOptions>
                                        {
                                            new SubscriptionSchedulePhaseItemOptions
                                            {
                                                Price = null, // Price ID for the first payment
                                            }
                                        },
                                        EndDate = DateTimeUtility.Now().AddDays(promotionCodeDays)
                                    },
                                    // Second phase for the initial payment 1 month/year
                                    new SubscriptionSchedulePhaseOptions
                                    {
                                        Items = new List<SubscriptionSchedulePhaseItemOptions>
                                        {
                                            new SubscriptionSchedulePhaseItemOptions
                                            {
                                                Price = initialPriceId, // Price ID for the first payment
                                            }
                                        },
                                        EndDate = (orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? DateTimeUtility.Now().AddMonths(1) : DateTimeUtility.Now().AddYears(1)
                                    },
                                    // Second phase for the regular recurring payments
                                    new SubscriptionSchedulePhaseOptions
                                    {
                                        Items = new List<SubscriptionSchedulePhaseItemOptions>
                                        {
                                            new SubscriptionSchedulePhaseItemOptions
                                            {
                                                Price = priceId, // Price ID for the regular payments
                                            }
                                        },
                                    },
                                },
                            };

                            var schedule = await subscriptionScheduleService.CreateAsync(scheduleOptions);

                            options = new SessionCreateOptions
                            {
                                LineItems = new List<SessionLineItemOptions>
                                {
                                    new SessionLineItemOptions
                                    {
                                        Price = initialPriceId,
                                        Quantity = 1
                                    }
                                },
                                Mode = "subscription",
                                Metadata = metaData,
                                SubscriptionData = sessionSubscriptionDataOption,
                                Customer = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString(),
                                SuccessUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzSuccess?SessionId={CHECKOUT_SESSION_ID}",
                                CancelUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzCancel?SessionId={CHECKOUT_SESSION_ID}"
                            };

                            var service = new SessionService();
                            Session session = service.Create(options);

                            PaymentTrackerModel tracker = new PaymentTrackerModel()
                            {
                                ORDER_NO = OrderNo,
                                PAYMENT_REQUEST_JSON = JsonConvert.SerializeObject(options),
                                REQUEST_TIME = DateTimeUtility.Now(),
                                PAYMENT_RESPONSE_JSON = ""
                            };

                            var resultTracker = await masterService.CreatePaymentTracker(tracker);

                            Response.Headers.Add("Location", session.Url);
                        }
                        else
                        {
                            // schedule type subscriptions
                            var scheduleOptions = new SubscriptionScheduleCreateOptions
                            {
                                Customer = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString(),
                                StartDate = DateTimeUtility.Now(), // Or a specific date
                                Metadata = metaData,
                                Phases = new List<SubscriptionSchedulePhaseOptions>
                            {
                                // First phase for the initial payment
                                new SubscriptionSchedulePhaseOptions
                                {
                                    Items = new List<SubscriptionSchedulePhaseItemOptions>
                                    {
                                        new SubscriptionSchedulePhaseItemOptions
                                        {
                                            Price = initialPriceId, // Price ID for the first payment
                                        }
                                    },
                                    EndDate = (orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? DateTimeUtility.Now().AddMonths(1) : DateTimeUtility.Now().AddYears(1)
                                },
                                // Second phase for the regular recurring payments
                                new SubscriptionSchedulePhaseOptions
                                {
                                    Items = new List<SubscriptionSchedulePhaseItemOptions>
                                    {
                                        new SubscriptionSchedulePhaseItemOptions
                                        {
                                            Price = priceId, // Price ID for the regular payments
                                        }
                                    },
                                },
                            },
                            };

                            var schedule = await subscriptionScheduleService.CreateAsync(scheduleOptions);

                            options = new SessionCreateOptions
                            {
                                LineItems = new List<SessionLineItemOptions>
                                {
                                    new SessionLineItemOptions
                                    {
                                        Price = initialPriceId,
                                        Quantity = 1
                                    }
                                },
                                Mode = "subscription",
                                Metadata = metaData,
                                SubscriptionData = sessionSubscriptionDataOption,
                                Customer = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString(),
                                SuccessUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzSuccess?SessionId={CHECKOUT_SESSION_ID}",
                                CancelUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzCancel?SessionId={CHECKOUT_SESSION_ID}"
                            };

                            var service = new SessionService();
                            Session session = service.Create(options);

                            PaymentTrackerModel tracker = new PaymentTrackerModel()
                            {
                                ORDER_NO = OrderNo,
                                PAYMENT_REQUEST_JSON = JsonConvert.SerializeObject(options),
                                REQUEST_TIME = DateTimeUtility.Now(),
                                PAYMENT_RESPONSE_JSON = ""
                            };

                            var resultTracker = await masterService.CreatePaymentTracker(tracker);

                            Response.Headers.Add("Location", session.Url);
                        }
                        
                    }
                    else
                    {
                        // normal subscriptions with or without trial period
                        if (!string.IsNullOrEmpty(companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString()))
                        {
                            options = new SessionCreateOptions
                            {
                                LineItems = new List<SessionLineItemOptions>
                                {
                                    new SessionLineItemOptions
                                    {
                                        Price = priceId,
                                        Quantity = 1
                                    }
                                },
                                Mode = "subscription",
                                Metadata = metaData,
                                SubscriptionData = sessionSubscriptionDataOption,
                                Customer = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString(),
                                SuccessUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzSuccess?SessionId={CHECKOUT_SESSION_ID}",
                                CancelUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzCancel?SessionId={CHECKOUT_SESSION_ID}"
                            };
                        }
                        else
                        {
                            options = new SessionCreateOptions
                            {
                                LineItems = new List<SessionLineItemOptions>
                                {
                                    new SessionLineItemOptions
                                    {
                                        Price = priceId,
                                        Quantity = 1
                                    }
                                },
                                Mode = "subscription",
                                Metadata = metaData,
                                SubscriptionData = sessionSubscriptionDataOption,
                                SuccessUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzSuccess?SessionId={CHECKOUT_SESSION_ID}",
                                CancelUrl = ConfigurationManager.AppSettings["baseurl"] + "Payment/BzCancel?SessionId={CHECKOUT_SESSION_ID}"
                            };
                        }


                        var service = new SessionService();
                        Session session = service.Create(options);

                        PaymentTrackerModel tracker = new PaymentTrackerModel()
                        {
                            ORDER_NO = OrderNo,
                            PAYMENT_REQUEST_JSON = JsonConvert.SerializeObject(options),
                            REQUEST_TIME = DateTimeUtility.Now(),
                            PAYMENT_RESPONSE_JSON = ""
                        };

                        var resultTracker = await masterService.CreatePaymentTracker(tracker);

                        Response.Headers.Add("Location", session.Url);
                    }
                }

                if (model.PAYMENT_TYPE == "PAYPAL")
                {
                    //var service = new SessionService();

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = OrderNo,
                        PAYMENT_REQUEST_JSON = JsonConvert.SerializeObject(metaData),
                        REQUEST_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };
                    var resultTracker = await masterService.CreatePaymentTracker(tracker);

                    // request authorization from paypal and set access token
                    var response = await GetAuthorizationRequest();
                    SetToken(response.access_token);

                    var product = new CreateProductRequest()
                    {
                        name = $"Barrway {((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "Monthly" : "Yearly")} Subscription",
                        description = $"{((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "Monthly" : "Yearly")} subscription",
                        type = "SERVICE",
                        category = "SOFTWARE"
                    };

                    // Create the product

                    var createdProduct = await CreateProduct(product);

                    string planId = "";
                    double setupFee = 0.0;
                    int promotionMonths = 0;
                    bool isSchedule = false;

                    if (promotionCodeData != null)
                    {
                        promotionMonths = Convert.ToInt32(promotionCodeData["FREE_DURATION_PERIOD"]?.ToString());
                    }

                    if (priceAfterAdjustment <= 0)
                    {
                        // case upgrade or downgrade and user don't have to pay anything
                        // package upgrade no need to take payment
                        // case when purchase package price is less than previously paid price
                        // need to give a trial period of x months, min. 1 and subscribe to a new package

                        TimeSpan ts1 = (DateTime.Now.AddMonths(Convert.ToInt32(model.VALIDITY_MONTHS)).Date - DateTimeUtility.Now().Date);
                        trialPeriod = ts1.Days;

                        var trialBillingCycle = new BillingCycle()
                        {
                            frequency = new Frequency()
                            {
                                interval_unit = "MONTH",
                                interval_count = 1,
                            },
                            tenure_type = "TRIAL",
                            sequence = 1,
                            total_cycles = (model.VALIDITY_MONTHS + promotionMonths),
                            pricing_scheme = new PricingScheme()
                            {
                                fixed_price = new FixedPrice()
                                {
                                    currency_code = "HKD",
                                    value = "0.00"
                                }
                            }

                        };
                        var regularBillingCycle = new BillingCycle()
                        {

                            frequency = new Frequency()
                            {
                                interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                interval_count = 1,
                            },
                            tenure_type = "REGULAR",
                            sequence = 2,
                            total_cycles = 0,
                            pricing_scheme = new PricingScheme()
                            {
                                fixed_price = new FixedPrice()
                                {
                                    currency_code = "HKD",
                                    value = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? Convert.ToDouble(PackageData.Data["PLAN_PRICE"]?.ToString()).ToString("F2") : Convert.ToDouble(originalOrderPrice).ToString("F2"))
                                }
                            }
                        };

                        var createPlanRequest = new CreatePlanRequest()
                        {
                            product_id = createdProduct.id, //Product Id
                            name = PackageData.Data["PLAN_NAME"]?.ToString(),
                            description = "Barrway subscription",
                            status = "ACTIVE",
                            billing_cycles = new List<BillingCycle>()
                            {
                                trialBillingCycle,
                                regularBillingCycle
                            },
                            payment_preferences = new PaymentPreferences()
                            {
                                auto_bill_outstanding = true,
                                setup_fee = new SetupFee()
                                {
                                    currency_code = "HKD",
                                    value = "0"
                                },
                                setup_fee_failure_action = "CONTINUE",
                                payment_failure_threshold = 3
                            }

                        };

                        var createPlanResponse = await CreatePlan(createPlanRequest);

                        planId = createPlanResponse.id;
                    }
                    else
                    {
                        // implement payment module

                        if (Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString()) > 0)
                        {
                            // user is doing a price upgrade
                            // case upgrade or downgrade and user have to pay the balance for first installment and 
                            // in this case first payment will be different and rest of the payments will be different

                            promotionCodeDays = 0;
                            trialPeriod = 0;
                            setupFee = priceAfterAdjustment;

                            if (promotionMonths > 0)
                            {
                                var trialBillingCycle = new BillingCycle()
                                {
                                    frequency = new Frequency()
                                    {
                                        interval_unit = "MONTH",
                                        interval_count = 1,
                                    },
                                    tenure_type = "TRIAL",
                                    sequence = 1,
                                    total_cycles = promotionMonths,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = "0.00"
                                        }
                                    }

                                };

                                var trialBillingCycle2 = new BillingCycle()
                                {
                                    frequency = new Frequency()
                                    {
                                        interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                        interval_count = 1,
                                    },
                                    tenure_type = "TRIAL",
                                    sequence = 2,
                                    total_cycles = 1,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = setupFee.ToString("F2")
                                        }
                                    }

                                };

                                var regularBillingCycle = new BillingCycle()
                                {

                                    frequency = new Frequency()
                                    {
                                        interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                        interval_count = 1,
                                    },
                                    tenure_type = "REGULAR",
                                    sequence = 3,
                                    total_cycles = 0,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = originalOrderPrice.ToString("F2")
                                        }
                                    }
                                };

                                var createPlanRequest = new CreatePlanRequest()
                                {
                                    product_id = createdProduct.id, //Product Id
                                    name = PackageData.Data["PLAN_NAME"]?.ToString(),
                                    description = "Barrway subscription",
                                    status = "ACTIVE",
                                    billing_cycles = new List<BillingCycle>()
                                    {
                                        trialBillingCycle,
                                        trialBillingCycle2,
                                        regularBillingCycle
                                    },
                                    payment_preferences = new PaymentPreferences()
                                    {
                                        auto_bill_outstanding = true,
                                        setup_fee = new SetupFee()
                                        {
                                            currency_code = "HKD",
                                            value = "0"
                                        },
                                        setup_fee_failure_action = "CONTINUE",
                                        payment_failure_threshold = 3
                                    }

                                };

                                var createPlanResponse = await CreatePlan(createPlanRequest);

                                planId = createPlanResponse.id;
                            }
                            else
                            {
                                var trialBillingCycle = new BillingCycle()
                                {
                                    frequency = new Frequency()
                                    {
                                        interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                        interval_count = 1,
                                    },
                                    tenure_type = "TRIAL",
                                    sequence = 1,
                                    total_cycles = 1,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = setupFee.ToString("F2")
                                        }
                                    }

                                };

                                var regularBillingCycle = new BillingCycle()
                                {

                                    frequency = new Frequency()
                                    {
                                        interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                        interval_count = 1,
                                    },
                                    tenure_type = "REGULAR",
                                    sequence = 2,
                                    total_cycles = 0,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = originalOrderPrice.ToString("F2")
                                        }
                                    }
                                };

                                var createPlanRequest = new CreatePlanRequest()
                                {
                                    product_id = createdProduct.id, //Product Id
                                    name = PackageData.Data["PLAN_NAME"]?.ToString(),
                                    description = "Barrway subscription",
                                    status = "ACTIVE",
                                    billing_cycles = new List<BillingCycle>()
                                {
                                    trialBillingCycle,
                                    regularBillingCycle
                                },
                                    payment_preferences = new PaymentPreferences()
                                    {
                                        auto_bill_outstanding = true,
                                        setup_fee = new SetupFee()
                                        {
                                            currency_code = "HKD",
                                            value = "0"
                                        },
                                        setup_fee_failure_action = "CONTINUE",
                                        payment_failure_threshold = 3
                                    }

                                };

                                var createPlanResponse = await CreatePlan(createPlanRequest);

                                planId = createPlanResponse.id;
                            }


                        }
                        else
                        {
                            // user has no previous balance need to setup his subscription from scratch and cancel any existing subscription

                            trialPeriod = 0;

                            if (promotionMonths > 0)
                            {
                                var trialBillingCycle = new BillingCycle()
                                {
                                    frequency = new Frequency()
                                    {
                                        interval_unit = "MONTH",
                                        interval_count = 1,
                                    },
                                    tenure_type = "TRIAL",
                                    sequence = 1,
                                    total_cycles = promotionMonths,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = "0.00"
                                        }
                                    }

                                };

                                var regularBillingCycle = new BillingCycle()
                                {

                                    frequency = new Frequency()
                                    {
                                        interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                        interval_count = 1,
                                    },
                                    tenure_type = "REGULAR",
                                    sequence = 2,
                                    total_cycles = 0,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = originalOrderPrice.ToString("F2")
                                        }
                                    }
                                };

                                var createPlanRequest = new CreatePlanRequest()
                                {
                                    product_id = createdProduct.id, //Product Id
                                    name = PackageData.Data["PLAN_NAME"]?.ToString(),
                                    description = "Barrway subscription",
                                    status = "ACTIVE",
                                    billing_cycles = new List<BillingCycle>()
                                {
                                        trialBillingCycle,
                                    regularBillingCycle
                                },
                                    payment_preferences = new PaymentPreferences()
                                    {
                                        auto_bill_outstanding = true,
                                        setup_fee = new SetupFee()
                                        {
                                            currency_code = "HKD",
                                            value = "0"
                                        },
                                        setup_fee_failure_action = "CONTINUE",
                                        payment_failure_threshold = 3
                                    }

                                };

                                var createPlanResponse = await CreatePlan(createPlanRequest);

                                planId = createPlanResponse.id;
                            }
                            else
                            {
                                var regularBillingCycle = new BillingCycle()
                                {

                                    frequency = new Frequency()
                                    {
                                        interval_unit = ((orderData.Data["IS_MONTHLY"]?.ToString() == "Y") ? "MONTH" : "YEAR"),
                                        interval_count = 1,
                                    },
                                    tenure_type = "REGULAR",
                                    sequence = 1,
                                    total_cycles = 0,
                                    pricing_scheme = new PricingScheme()
                                    {
                                        fixed_price = new FixedPrice()
                                        {
                                            currency_code = "HKD",
                                            value = originalOrderPrice.ToString("F2")
                                        }
                                    }
                                };

                                var createPlanRequest = new CreatePlanRequest()
                                {
                                    product_id = createdProduct.id, //Product Id
                                    name = PackageData.Data["PLAN_NAME"]?.ToString(),
                                    description = "Barrway subscription",
                                    status = "ACTIVE",
                                    billing_cycles = new List<BillingCycle>()
                                {
                                    regularBillingCycle
                                },
                                    payment_preferences = new PaymentPreferences()
                                    {
                                        auto_bill_outstanding = true,
                                        setup_fee = new SetupFee()
                                        {
                                            currency_code = "HKD",
                                            value = "0"
                                        },
                                        setup_fee_failure_action = "CONTINUE",
                                        payment_failure_threshold = 3
                                    }

                                };

                                var createPlanResponse = await CreatePlan(createPlanRequest);

                                planId = createPlanResponse.id;
                            }


                        }
                    }

                    if (promotionCodeDays > 0 || trialPeriod > 0)
                    {
                        isSchedule = false;
                    }
                    else if (setupFee > 0)
                    {
                        // create a schedule
                        isSchedule = true;
                    }
                    else
                    {
                        // normal subscription
                        isSchedule = false;
                    }


                    // create a subscription

                    var createSubscriptionRequest = new CreateSubscriptionRequest()
                    {
                        plan_id = planId,
                        subscriber = new Subscriber()
                        {
                            email_address = "technicalvoice2013@outlook.com",
                            name = new DTO.Paypal.Name()
                            {
                                full_name = $"Technical Voice",
                                given_name = "Technical",
                                surname = "Voice"
                            },
                            shipping_address = new DTO.Paypal.ShippingAddress()
                            {
                                name = new DTO.Paypal.Name()
                                {
                                    full_name = $"Technical Voice",
                                    given_name = "Technical",
                                    surname = "Voice"
                                },
                                address = new DTO.Paypal.Address()
                                {
                                    address_line_1 = "118-N Block",
                                    country_code = "US",
                                    postal_code = "21045"
                                }
                            }
                        },
                        application_context = new ApplicationContext()
                        {
                            brand_name = "Barrway",
                            locale = "en-US",
                            payment_method = new DTO.Paypal.PaymentMethod()
                            {
                                payee_preferred = "IMMEDIATE_PAYMENT_REQUIRED",
                                payer_selected = "PAYPAL"
                            },
                            shipping_preference = "SET_PROVIDED_ADDRESS",
                            user_action = "SUBSCRIBE_NOW",
                            return_url = ConfigurationManager.AppSettings["baseurl"] + "Payment/PayPalsuccess", // Your app url success case
                            cancel_url = ConfigurationManager.AppSettings["baseurl"] + "Payment/PayPalCancel/" + OrderNo, // Your app url if user cancels
                        }
                    };

                    var createSubscriptionResponse = await CreateSubscription(createSubscriptionRequest);
                    var approvalUrl = createSubscriptionResponse.links.FirstOrDefault(x => x.rel == "approve");

                    var data = new paypalpaymentsessionClass
                    {
                        Metadata = metaData,
                        Name = PackageData.Data["PLAN_NAME"]?.ToString(),
                        Description = PackageData.Data["PLAN_DESC"]?.ToString(),
                        //UnitAmount = decimal.Parse((price * 100).ToString())   //(long)price*100
                        UnitAmount = decimal.Parse((priceAfterAdjustment).ToString()),   //(long)price*100
                        SubscriptionId = createSubscriptionResponse.id
                    };

                    Session["PLAN"] = data;

                    Response.Headers.Add("Location", approvalUrl.href);


                    //return RedirectToAction("PaymentWithPaypal");
                }

            }
            catch (Exception ex)
            {

            }

            return new HttpStatusCodeResult(303);
        }

        //[HttpPost]
        //public async Task<ActionResult> UpdateSubscriptionPackage(BusinessOrderModel model)
        //{
        //    string UserId = User.Identity.Name;
        //    string OrderNo = model.ORDER_NO;

        //    var orderData = await businessUserService.GetSingleBusinessOrder(OrderNo);

        //    try
        //    {
        //        double priceAfterAdjustment = 0, originalOrderPrice = 0;

        //        if (orderData.Data["IS_MONTHLY"]?.ToString() == "Y")
        //        {
        //            originalOrderPrice = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) * model.VALIDITY_MONTHS);
        //            priceAfterAdjustment = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) * model.VALIDITY_MONTHS) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString());
        //        }
        //        else
        //        {
        //            originalOrderPrice = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()));
        //            priceAfterAdjustment = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString())) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString());
        //        }

        //        if (priceAfterAdjustment <= 0)
        //        {
        //            // package upgrade no need to take payment
        //            string query = $@"update BUSINESS_ORDER_MASTER_1970 set VALID_TILL = '{DateTimeUtility.Now().AddMonths(model.VALIDITY_MONTHS).ToString("yyyy-MM-dd HH:mm")}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', VALIDITY_MONTHS = {model.VALIDITY_MONTHS}, ORDER_PRICE = '{originalOrderPrice}', IS_ACTIVE = 'Y', PAYMENT_TYPE = 'OTHER' where ORDER_NO = '{OrderNo}'
        //                              update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{OrderNo}' and USER_ID = '{UserIdentity.UserName}'";

        //            var updateOrderResult = await sqlFunction.ExecuteSqlCommandQuery(query);

        //            if (updateOrderResult > 0)
        //            {
        //                TempData["SuccessMessage"] = "Your package has been changed successfully!";
        //                TempData["ReturnUrl"] = "/BusinessAdmin/Dashboard";

        //                return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
        //            }
        //            else
        //            {
        //                TempData["SuccessMessage"] = "Failed to change your package. Please try after some time!";
        //                TempData["ReturnUrl"] = "/BusinessAdmin/Dashboard";

        //                return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
        //            }

        //        }
        //        else
        //        {
        //            TempData["ErrorMessage"] = "Your package can not be changed for free";
        //            return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["ErrorMessage"] = "Your package can not be changed for free";
        //        return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
        //    }
        //}

        public class paypalpaymentsessionClass
        {
            [JsonProperty("metadata")]
            public Dictionary<string, string> Metadata { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string SubscriptionId { get; set; }
            public decimal UnitAmount { get; set; }
        }

        public async Task<ActionResult> BusinessOrderFailed()
        {
            return View();
        }

        public async Task<ActionResult> BzSuccess(string SessionId)
        {
            if (SessionId != null)
            {
                try
                {
                    var service = new SessionService();
                    var session = service.Get(SessionId);
                    var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(session.Metadata["Data"]);

                    string subscriptionId = session.SubscriptionId;

                    var subscriptionService = new SubscriptionService();
                    var subscription = subscriptionService.Get(subscriptionId);

                    string paymentMethodId = subscription.DefaultPaymentMethodId;
                    string CustomerId = session.CustomerId;

                    var cancelSubscriptionResult = await ExecuteCanceSubscription(PackageData["CompanyId"]?.ToString());

                    string query = $@"update BUSINESS_ORDER_MASTER_1970 set PAYMENT_STATUS = '{session.Status}', PROMOTION_CODE = '{PackageData["PromotionCode"]?.ToString()}', STRIPE_SUBSCRIPTION_ID = '{subscriptionId}' ,PAYMENT_ID = '{session.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'Y' where ORDER_NO = '{PackageData["OrderNo"].ToString()}';
                                      update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{PackageData["OrderNo"].ToString()}' and USER_ID = '{UserIdentity.UserName}';
                                      update USER_MASTER_1915 set set PAYPAL_SUBSCRIPTION_ID = null, STRIPE_SUBSCRIPTION_ID = '{subscriptionId}', STRIPE_DEFAULT_PAYMENT_METHOD_ID = '{paymentMethodId}', STRIPE_CUSTOMER_ID = '{CustomerId}' where USER_ID = '{UserIdentity.UserName}';";
                    var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = PackageData["OrderNo"].ToString(),
                        PAYMENT_REQUEST_JSON = "",
                        RESPONSE_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = session.StripeResponse.Content
                    };

                    var result = await masterService.CreatePaymentTracker(tracker);

                    CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                    {
                        PAYMENT_ID = session.PaymentIntentId,
                        PLAN_ID = (PackageData["Id"]).ToString(),
                        COMPANY_ID = PackageData["CompanyId"]?.ToString(),
                        HKD = (long)session.AmountTotal / 100,
                        PAYMENT_STATUS = session.Status,
                        PAYMENT_METHOD = "Card",
                        PAYMENT_DESCRIPTION = PackageData["PLAN_NAME"]?.ToString() + "/" + PackageData["PLAN_DESC"]?.ToString(),
                        PAYMENT_DATE = DateTimeUtility.Now(),
                        ORDER_ID = PackageData["OrderNo"].ToString()
                    };

                    var resultPaymentHistory = await masterService.CreateCompanyPaymentHistory(paymentHistoryModel);

                    //CompanySubscriptionDetailsModel details = new CompanySubscriptionDetailsModel()
                    //{
                    //    ASSIGNED_BOOKINGS = Convert.ToDouble(PackageData["VALID_BOOKING_SESSION"]?.ToString()),
                    //    ASSIGNED_CALENDARS = Convert.ToDouble(PackageData["NUM_OF_AVAIL_CLR"]?.ToString()),
                    //    ASSIGNED_SESSIONS = Convert.ToDouble(PackageData["VALID_SESSIONS"]?.ToString()),
                    //    COMPANY_ID = PackageData["CompanyId"]?.ToString(),
                    //    IS_ACTIVE = "Y",
                    //    IS_FREE_PLAN = "N",
                    //    PLAN_ID = PackageData["Id"]?.ToString(),
                    //    ORDER_ID = PackageData["OrderNo"]?.ToString(),
                    //};

                    //var result2 = await businessUserService.AddCompanySubscriptionDetails(details);

                    ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                }
                catch (Exception ex)
                {

                }

                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }

        [HttpPost]
        public async Task<ActionResult> CancelCompanySubscription(string CompanyId)
        {
            try
            {
                var cancelResult = await ExecuteCanceSubscription(CompanyId);
                return Json(cancelResult);
            }
            catch (StripeException ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = "Unable to cancel your subscription. Contact customer support for more details." });
            }
        }

        private async Task<AddUpdateDelete> ExecuteCanceSubscription(string CompanyId)
        {
            try
            {
                var companyDetails = await businessUserService.GetAllBusinessAssignedUsers(new FormGeneratorDTOs.DTOs.GenerateDynamicFormData(), CompanyId);

                var assignList = companyDetails.Data as List<IDictionary<string, object>>;

                if (companyDetails.Status)
                {
                    if (assignList.Any(x => x["COMPANY_ID"]?.ToString() == CompanyId && x["ASSIGNED_USER"]?.ToString() == UserIdentity.UserID && x["ROLE_TYPE"]?.ToString() == "SUPERUSER"))
                    {
                        var userResult = await publicUserService.GetSinglePublicUserAccount(UserIdentity.UserName);
                        if (!string.IsNullOrEmpty(userResult.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString()))
                        {
                            string SubscriptionId = userResult.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString();
                            var subscriptionService = new SubscriptionService();
                            var subscription = await subscriptionService.CancelAsync(SubscriptionId);

                            // Check the status of the PaymentIntent
                            if (subscription.Status == "canceled")
                            {
                                return new AddUpdateDelete() { Status = true, Message = "Subscription cancelled successfully!" };
                            }
                            else
                            {
                                return new AddUpdateDelete { Status = false, Message = "Unable to cancel your subscription. Contact customer support for more details." };
                            }
                        }

                        else if (!string.IsNullOrEmpty(userResult.Data["PAYPAL_SUBSCRIPTION_ID"]?.ToString()))
                        {
                            string SubscriptionId = userResult.Data["PAYPAL_SUBSCRIPTION_ID"]?.ToString();

                            var cancelSubscriptionResult = await CancelSubscription(SubscriptionId, new SubscriptionStatusChangeRequest()
                            {
                                reason = "user cancelled subscription"
                            });

                            // Check the status of the PaymentIntent
                            if (cancelSubscriptionResult)
                            {
                                return new AddUpdateDelete() { Status = true, Message = "Subscription cancelled successfully!" };
                            }
                            else
                            {
                                return new AddUpdateDelete { Status = false, Message = "Unable to cancel your subscription. Contact customer support for more details." };
                            }
                        }
                        else
                        {
                            return new AddUpdateDelete() { Status = false, Message = "No active subscriptions found." };
                        }

                    }
                    else
                    {
                        return new AddUpdateDelete() { Status = false, Message = "Action not allowed." };
                    }
                }
                else
                {
                    return new AddUpdateDelete() { Status = false, Message = "Action not allowed." };
                }
            }
            catch (StripeException ex)
            {
                return new AddUpdateDelete() { Status = false, Message = "Unable to cancel your subscription. Contact customer support for more details." };
            }
        }

        public async Task<ActionResult> BzCancel(string SessionId)
        {
            if (SessionId != null)
            {
                var service = new SessionService();
                var session = service.Get(SessionId);
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(session.Metadata["Data"]);

                string query = $@"update ORDER_MASTER_1953 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = session.StripeResponse.Content
                };

                var data = await masterService.CreatePaymentTracker(tracker);

                CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                {
                    PAYMENT_ID = session.PaymentIntentId,
                    PLAN_ID = (PackageData["Id"]).ToString(),
                    COMPANY_ID = PackageData["CompanyId"]?.ToString(),
                    HKD = (long)session.AmountTotal / 100,
                    PAYMENT_STATUS = session.Status,
                    PAYMENT_METHOD = "Card",
                    PAYMENT_DESCRIPTION = PackageData["PLAN_NAME"]?.ToString() + "/" + PackageData["PLAN_DESC"]?.ToString(),
                    PAYMENT_DATE = DateTimeUtility.Now(),
                    ORDER_ID = PackageData["OrderNo"].ToString()
                };

                var resultPaymentHistory = await masterService.CreateCompanyPaymentHistory(paymentHistoryModel);

                ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }
        #endregion

        #region Paypal Integration for non recurring payments
        public static class PaypalConfiguration
        {
            //Variables for storing the clientID and clientSecret key
            public readonly static string ClientId;
            public readonly static string ClientSecret;
            //Constructor
            static PaypalConfiguration()
            {
                var config = GetConfig();
                ClientId = config["clientId"];
                ClientSecret = config["clientSecret"];
            }
            // getting properties from the web.config
            public static Dictionary<string, string> GetConfig()
            {
                return PayPal.Api.ConfigManager.Instance.GetProperties();
            }
            private static string GetAccessToken()
            {
                // getting accesstocken from paypal               
                string accessToken = new OAuthTokenCredential
                        (ClientId, ClientSecret, GetConfig()).GetAccessToken();
                return accessToken;
            }
            public static APIContext GetAPIContext()
            {
                // return apicontext object by invoking it with the accesstoken
                APIContext apiContext = new APIContext(GetAccessToken());
                apiContext.Config = GetConfig();
                return apiContext;
            }
        }

        public ActionResult PaymentWithPaypal(string Cancel = null)
        {

            //getting the apiContext
            APIContext apiContext = PaypalConfiguration.GetAPIContext();

            var plan = Session["PLAN"] as paypalpaymentsessionClass;
            var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);


            try
            {
                //A resource representing a Payer that funds a payment Payment Method as paypal
                //Payer Id will be returned when payment proceeds or click to pay
                string payerId = Request.Params["PayerID"];
                if (string.IsNullOrEmpty(payerId) && string.IsNullOrEmpty(Cancel))
                {

                    string baseURI = ConfigurationManager.AppSettings["baseurl"] + "/Payment/PaymentWithPayPal?";

                    var guid = Convert.ToString((new Random()).Next(100000));
                    var createdPayment = this.CreatePayment(apiContext, baseURI + "guid=" + guid);
                    //get links returned from paypal in response to Create function call
                    var links = createdPayment.links.GetEnumerator();
                    string paypalRedirectUrl = null;
                    while (links.MoveNext())
                    {
                        Links lnk = links.Current;
                        if (lnk.rel.ToLower().Trim().Equals("approval_url"))
                        {
                            //saving the payapalredirect URL to which user will be redirected for payment
                            paypalRedirectUrl = lnk.href;
                        }
                    }
                    // saving the paymentID in the key guid
                    Session.Add(guid, createdPayment.id);

                    JavaScriptSerializer js = new JavaScriptSerializer();
                    var requestJson = js.Serialize(createdPayment);

                    var paymentTracker = new { ORDER_NO = PackageData["OrderNo"], PAYMENT_REQUESTDATA = requestJson, PAYMENT_REQUEST_DATETIME = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
                    //await AddPaymentTracker(paymentTracker);
                    return Redirect(paypalRedirectUrl);
                }
                else if (!string.IsNullOrEmpty(Cancel) && Cancel == "true")
                {

                    //await customServiceRepository.UpdatePaymentStatus(requestPayment.orderno, "cancel");

                    return Redirect("/Payment/PayPalcancel/" + PackageData["OrderNo"]);
                }
                else
                {
                    // This function exectues after receving all parameters for the payment
                    var guid = Request.Params["guid"];
                    var executedPayment = ExecutePayment(apiContext, payerId, Session[guid] as string);
                    //If executed payment failed then we will show payment failure message to user
                    if (executedPayment.state.ToLower() != "approved")
                    {
                        return View("paymentfailed");
                    }
                }
            }
            catch (Exception ex)
            {
                return View("paymentfailed");
            }
            //on successful payment, show success page to user.
            return View("SuccessView");
        }

        private Payment ExecutePayment(APIContext apiContext, string payerId, string paymentId)
        {
            var paymentExecution = new PaymentExecution() { payer_id = payerId };
            this.payment = new Payment() { id = paymentId };
            return this.payment.Execute(apiContext, paymentExecution);
        }

        private Payment CreatePayment(APIContext apiContext, string redirectUrl)
        {

            var plan = Session["PLAN"] as paypalpaymentsessionClass;
            var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);


            var itemName = plan.Name;
            string price = plan.UnitAmount.ToString();
            // string price = "1";
            string quantity = "1";
            string description = plan.Description.ToString();
            string tolPrice = (decimal.Parse(price) * int.Parse(quantity)).ToString();
            var payer = new Payer()
            {
                payment_method = "paypal"
            };
            var itemList = new ItemList()
            {
                items = new List<Item>()
            };

            for (int i1 = 0; i1 < int.Parse(quantity); i1++)
            {
                itemList.items.Add(new Item()
                {
                    name = itemName,
                    currency = "HKD",
                    price = price,
                    //price = i.ToString(),
                    //quantity = quantity
                    quantity = "1"
                });
            }
            var amount = new PayPal.Api.Amount()
            {
                currency = "HKD",
                total = price
                //total = tolPrice
            };
            var transactionList = new List<Transaction>();

            transactionList.Add(new Transaction()
            {
                description = description,
                amount = amount,
                item_list = itemList
            });
            var redirUrls = new RedirectUrls()
            {
                cancel_url = redirectUrl + "&Cancel=true",
                return_url = ConfigurationManager.AppSettings["baseurl"] + "Payment/PayPalsuccess"
            };
            this.payment = new Payment()
            {
                intent = "sale",
                payer = payer,
                transactions = transactionList,
                redirect_urls = redirUrls
            };
            return this.payment.Create(apiContext);

        }

        public ActionResult paymentfailed()
        {
            ViewBag.MessageText = "Patment failsed";
            return View();
        }

        [Route("Payment/PayPalcancel/{OrderNo}")]
        public async Task<ActionResult> PayPalcancel(string OrderNo)
        {
            if (OrderNo != "")
            {
                var plan = Session["PLAN"] as paypalpaymentsessionClass;
                var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);

                string query = $@"update ORDER_MASTER_1953 set PAYMENT_STATUS = 'Open' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                //string query = $@"update ORDER_MASTER_1953 set PAYMENT_STATUS = 'Open',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
                var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                PaymentTrackerModel tracker = new PaymentTrackerModel()
                {
                    ORDER_NO = PackageData["OrderNo"].ToString(),
                    PAYMENT_REQUEST_JSON = "",
                    RESPONSE_TIME = DateTimeUtility.Now(),
                    PAYMENT_RESPONSE_JSON = ""
                };

                var data = await masterService.CreatePaymentTracker(tracker);

                CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                {
                    PAYMENT_ID = "",
                    PLAN_ID = (PackageData["Id"]).ToString(),
                    COMPANY_ID = PackageData["CompanyId"]?.ToString(),
                    // HKD = (long)session.AmountTotal / 100,
                    //HKD = 0,
                    HKD = (long)plan.UnitAmount,
                    PAYMENT_STATUS = "open",
                    PAYMENT_METHOD = "PayPal",
                    PAYMENT_DESCRIPTION = PackageData["PLAN_NAME"]?.ToString() + "/" + PackageData["PLAN_DESC"]?.ToString(),
                    PAYMENT_DATE = DateTimeUtility.Now(),
                    ORDER_ID = PackageData["OrderNo"].ToString()
                };

                var resultPaymentHistory = await masterService.CreateCompanyPaymentHistory(paymentHistoryModel);

                ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                Session["PLAN"] = null;
                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }
        }

        public async Task<ActionResult> PayPalsuccess()
        {
            var plan = Session["PLAN"] as paypalpaymentsessionClass;


            if (plan != null)
            {
                try
                {
                    var response = await GetAuthorizationRequest();
                    SetToken(response.access_token);

                    var PackageData = JsonConvert.DeserializeObject<IDictionary<string, object>>(plan.Metadata["Data"]);

                    var cancelSubscriptionResult = await ExecuteCanceSubscription(PackageData["CompanyId"]?.ToString());

                    string query = $@"  update BUSINESS_ORDER_MASTER_1970 set PAYMENT_STATUS = 'complete', PROMOTION_CODE = '{PackageData["PromotionCode"]?.ToString()}', PAYPAL_SUBSCRIPTION_ID = '{plan.SubscriptionId}' ,PAYMENT_ID = '{plan.SubscriptionId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'Y' where ORDER_NO = '{PackageData["OrderNo"].ToString()}';
                                        update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{PackageData["OrderNo"].ToString()}' and USER_ID = '{UserIdentity.UserName}';
                                        update USER_MASTER_1915 set PAYPAL_SUBSCRIPTION_ID = '{plan.SubscriptionId}', STRIPE_SUBSCRIPTION_ID = null where USER_ID = '{UserIdentity.UserName}';";
                    var updateResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                    PaymentTrackerModel tracker = new PaymentTrackerModel()
                    {
                        ORDER_NO = PackageData["OrderNo"].ToString(),
                        PAYMENT_REQUEST_JSON = "",
                        RESPONSE_TIME = DateTimeUtility.Now(),
                        PAYMENT_RESPONSE_JSON = ""
                    };

                    var subscription = await GetSubscriptionDetails(plan.SubscriptionId);

                    var result = await masterService.CreatePaymentTracker(tracker);

                    CompanyPaymentHistoryModel paymentHistoryModel = new CompanyPaymentHistoryModel()
                    {
                        //PAYMENT_ID = session.PaymentIntentId,
                        PAYMENT_ID = "",
                        PLAN_ID = (PackageData["Id"]).ToString(),
                        COMPANY_ID = PackageData["CompanyId"]?.ToString(),
                        HKD = Convert.ToDouble(plan.UnitAmount.ToString()),
                        PAYMENT_STATUS = "complete",
                        PAYMENT_METHOD = "Card",
                        PAYMENT_DESCRIPTION = PackageData["PLAN_NAME"]?.ToString() + "/" + PackageData["PLAN_DESC"]?.ToString(),
                        PAYMENT_DATE = DateTimeUtility.Now(),
                        ORDER_ID = PackageData["OrderNo"].ToString()
                    };

                    var resultPaymentHistory = await masterService.CreateCompanyPaymentHistory(paymentHistoryModel);

                    //CompanySubscriptionDetailsModel details = new CompanySubscriptionDetailsModel()
                    //{
                    //    ASSIGNED_BOOKINGS = Convert.ToDouble(PackageData["VALID_BOOKING_SESSION"]?.ToString()),
                    //    ASSIGNED_CALENDARS = Convert.ToDouble(PackageData["NUM_OF_AVAIL_CLR"]?.ToString()),
                    //    ASSIGNED_SESSIONS = Convert.ToDouble(PackageData["VALID_SESSIONS"]?.ToString()),
                    //    COMPANY_ID = PackageData["CompanyId"]?.ToString(),
                    //    IS_ACTIVE = "Y",
                    //    IS_FREE_PLAN = "N",
                    //    PLAN_ID = PackageData["Id"]?.ToString(),
                    //    ORDER_ID = PackageData["OrderNo"]?.ToString(),
                    //};

                    //var result2 = await businessUserService.AddCompanySubscriptionDetails(details);

                    ViewBag.PaymentId = PackageData["OrderNo"].ToString();
                    Session["PLAN"] = null;
                }
                catch (Exception ex)
                {

                }

                return View();
            }
            else
            {
                return RedirectToAction("Index", "Marketplace");
            }


        }
        #endregion


        #region Promotion Code & Payment Methods

        [HttpPost]
        public async Task<ActionResult> ValidatePromotionCode(string businessPromotionCode)
        {
            string UserId = User.Identity.Name;

            BusinessOrderDetailsViewModel orderDetailsViewModel = Session["BusinessOrder"] as BusinessOrderDetailsViewModel;

            var _validation = await businessUserService.ValidatePromotionCode(businessPromotionCode, UserId, orderDetailsViewModel.Order.ORDER_NO);

            orderDetailsViewModel.PromotionCode = businessPromotionCode;
            orderDetailsViewModel.Order.PROMOTION_CODE = "";
            orderDetailsViewModel.PromotionDetails = "";

            if (!_validation.Status)
            {
                ViewBag.ErrorMessage = _validation.Message;
                return View("BusinessOrderDetails", orderDetailsViewModel);
            }
            else
            {
                ViewBag.SuccessMessage = "Promotion code has been applied successfully!";
                orderDetailsViewModel.Order.PROMOTION_CODE = _validation.Data["PROMO_CODE"]?.ToString();
                orderDetailsViewModel.PromotionDetails = "Enjoy " + _validation.Data["FREE_DURATION_PERIOD"]?.ToString() + " Months of Free Subscription!";
                return View("BusinessOrderDetails", orderDetailsViewModel);
            }
        }

        [HttpPost]
        public async Task<ActionResult> UpdateCompanyPaymentMethod(string paymentMethodId, string companyId)
        {
            string UserId = User.Identity.Name;

            var service = new PaymentMethodService();
            Stripe.PaymentMethod paymentMethod = service.Get(paymentMethodId);

            if (string.IsNullOrEmpty(paymentMethod.Id))
            {
                return Json(new AddUpdateDelete() { Status = false, Message = "Payment method is not verified!" });
            }

            var updateResult = await businessUserService.UpdateUserPaymentMethod(companyId, paymentMethod.Id);

            if (updateResult.Status)
            {
                var currentOrder = await businessUserService.GetCompanyActiveOrder(companyId);

                if (currentOrder.Status)
                {
                    if (!string.IsNullOrEmpty(currentOrder.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString()))
                    {
                        var subscriptionService = new SubscriptionService();
                        Stripe.Subscription subscription = subscriptionService.Get(currentOrder.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString());

                        if (subscription.Status != "canceled")
                        {
                            subscription = await subscriptionService.GetAsync(currentOrder.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString());

                            // Update the subscription with the new payment method
                            var options = new SubscriptionUpdateOptions
                            {
                                DefaultPaymentMethod = paymentMethodId
                            };

                            var updatedSubscription = await subscriptionService.UpdateAsync(currentOrder.Data["STRIPE_SUBSCRIPTION_ID"]?.ToString(), options);
                        }
                    }
                }

                return Json(new AddUpdateDelete() { Status = true, Message = "Payment method updated successfully!" });
            }
            else
            {
                return Json(new AddUpdateDelete() { Status = false, Message = "Your payment can not be updated!" });
            }
        }

        [HttpPost]
        public async Task<ActionResult> ValidateCardDetails(string paymentMethodId)
        {
            try
            {
                var companyDetails = await publicUserService.GetSinglePublicUserAccount(UserIdentity.UserName);
                string CustomerId = "";

                if (string.IsNullOrEmpty(companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString()))
                {
                    //// Step 2.1: Create a customer
                    //var customerOptions = new CustomerCreateOptions
                    //{
                    //    Name = companyDetails.Data["COMPANY_NAME_ENGLISH"]?.ToString(),
                    //    Email = companyDetails.Data["COMPANY_EMAIL"]?.ToString(),
                    //    Address = new AddressOptions()
                    //    {
                    //        Line1 = companyDetails.Data["COMPANY_ADDRESS"]?.ToString(),
                    //        City = companyDetails.Data["COMPANY_DISTRICT_NAME"]?.ToString(),
                    //        Country = companyDetails.Data["COMPANY_COUNTRY_NAME"]?.ToString(),
                    //        PostalCode = companyDetails.Data["COMPANY_POSTAL_CODE"]?.ToString()
                    //    }
                    //};

                    //var customerService = new CustomerService();
                    //var customer = customerService.Create(customerOptions);

                    //CustomerId = customer.Id;

                    //var updateCustomerResult = await publicUserService.UpdateUserCustomerId(UserIdentity.UserName, customer.Id?.ToString());
                    return Json(new AddUpdateDelete() { Status = false, Message = "Payment method can not be changed" });
                }
                else
                {
                    CustomerId = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString();
                }

                // Attach the payment method to the customer
                var paymentMethodService = new PaymentMethodService();
                paymentMethodService.Attach(paymentMethodId, new PaymentMethodAttachOptions
                {
                    Customer = CustomerId
                });

                // Set the default payment method on the customer
                var customerService2 = new CustomerService();
                customerService2.Update(CustomerId, new CustomerUpdateOptions
                {
                    InvoiceSettings = new CustomerInvoiceSettingsOptions
                    {
                        DefaultPaymentMethod = paymentMethodId
                    },
                });

                // Create a PaymentIntent to validate the card with 1 HKD
                var options = new PaymentIntentCreateOptions
                {
                    Amount = 100, // 1 HKD (Stripe uses the smallest currency unit, i.e., cents)
                    Currency = "hkd",
                    PaymentMethod = paymentMethodId,
                    ConfirmationMethod = "automatic",
                    Confirm = true,
                    Customer = CustomerId,
                    CaptureMethod = "manual", // Manually capture to validate without permanent charge
                    Description = "Verification charge as per Indian export regulations."
                };

                var paymentIntentService = new PaymentIntentService();
                var paymentIntent = paymentIntentService.Create(options);

                // Check the status of the PaymentIntent
                if (paymentIntent.Status == "succeeded" || paymentIntent.Status == "requires_capture")
                {
                    // If the validation is successful, cancel the intent to void the charge
                    paymentIntentService.Cancel(paymentIntent.Id);

                    // Return a success message
                    return Json(new AddUpdateDelete() { Status = true, Message = "Payment method verified successfully!" });
                }
                else
                {
                    // If the intent fails or requires action
                    return Json(new AddUpdateDelete { Status = false, Message = paymentIntent.Status, Data = paymentIntent.ClientSecret });
                }
            }
            catch (StripeException ex)
            {
                // Handle any Stripe errors
                return Json(new { error = ex.StripeError.Message });
            }
        }

        [HttpPost]
        public async Task<ActionResult> ValidatePayPalCardDetails(string CardNumber, string ExpMonth, string ExpYear, string CVV, string CompanyId)
        {
            try
            {
                var creditCard = new CreditCard()
                {
                    number = CardNumber,
                    type = GetCardType(CardNumber),
                    expire_month = int.Parse(ExpMonth),
                    expire_year = int.Parse(ExpYear),
                    cvv2 = CVV
                };

                // Get the PayPal APIContext
                var apiContext = PaypalConfiguration.GetAPIContext();

                // Save (vault) the credit card
                var createdCard = creditCard.Create(apiContext);

                // Return the CreditCard.id which can be saved in your database
                string paymentMethodId = createdCard.id;

                var updateResult = await businessUserService.UpdatePayPalPaymentMethod(CompanyId, paymentMethodId);

                return View();
            }
            catch (Exception ex)
            {
                return View();
            }

        }

        private static string GetCardType(string cardNumber)
        {
            // Simple example to determine card type based on number
            // This logic can be improved with regex to support more cards
            if (cardNumber.StartsWith("4"))
                return "visa";
            if (cardNumber.StartsWith("5"))
                return "mastercard";
            if (cardNumber.StartsWith("3"))
                return "amex";
            if (cardNumber.StartsWith("6"))
                return "discover";

            throw new Exception("Unsupported card type.");
        }

        //public async Task<ActionResult> CreateSubscription(BusinessOrderModel model)
        //{
        //    string UserId = User.Identity.Name;
        //    string OrderNo = model.ORDER_NO;

        //    //if (model.PAYMENT_TYPE == null || model.PAYMENT_TYPE == "")
        //    //{
        //    //    TempData["WarningMessage"] = "please select Pyment type !";
        //    //    return RedirectToAction("BusinessOrderDetails", "Payment");
        //    //}

        //    var orderData = await businessUserService.GetSingleBusinessOrder(OrderNo);

        //    try
        //    {
        //        var priceOptions = new PriceCreateOptions
        //        {
        //            Currency = "hkd",
        //            UnitAmount = (long)(Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString())) * 100,
        //            Recurring = new PriceRecurringOptions { Interval = "month" },
        //            ProductData = new PriceProductDataOptions { Name = "Barrway - " + orderData.Data["PLAN_NAME"]?.ToString() },
        //        };

        //        var priceService = new PriceService();
        //        var price = priceService.Create(priceOptions);
        //        var companyDetails = await businessUserService.GetSingleCompanyById(model.COMPANY_ID);
        //        string CustomerId = "";

        //        CustomerId = companyDetails.Data["STRIPE_CUSTOMER_ID"]?.ToString();

        //        // Step 2.2: Create a subscription
        //        var subscriptionOptions = new SubscriptionCreateOptions
        //        {
        //            Customer = CustomerId,
        //            DefaultPaymentMethod = model.STRIPE_DEFAULT_PAYMENT_METHOD_ID,
        //            Items = new List<SubscriptionItemOptions>
        //            {
        //                new SubscriptionItemOptions
        //                {
        //                    Price = price.Id,
        //                },
        //            },
        //        };

        //        var subscriptionService = new SubscriptionService();
        //        var subscription = subscriptionService.Create(subscriptionOptions);

        //        // Return a success message or redirect as needed
        //        ViewBag.Message = "Subscription created successfully!";
        //        return View("BzSuccess");
        //    }
        //    catch (Exception ex)
        //    {
        //        return View();
        //    }



        //}

        #endregion

    }
}