using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.Security;
using Barrway.Service.IRepository;
using Barrway.Utility.Common;
using Newtonsoft.Json;
using PayPal.Api;
using Stripe;
using Stripe.Checkout;
using Stripe.Infrastructure;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace Barrway.Controllers
{
    [PublicAuthorize(Roles = "PUBLIC_USER")]
    public class PaymentController : BaseController
    {
        private readonly IMasterService masterService;
        private readonly ISqlFunction sqlFunction;
        private readonly IBusinessUserService businessUserService;
        private readonly IPublicUserService publicUserService;

        public PaymentController(IMasterService masterService, ISqlFunction sqlFunction, IBusinessUserService businessUserService, IPublicUserService publicUserService)
        {
            this.masterService = masterService;
            this.sqlFunction = sqlFunction;
            this.businessUserService = businessUserService;
            this.publicUserService = publicUserService;
        }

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
                SLOT_ID = (EventType == 1 || (EventType == 1)) ? Id : null,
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
            catch (Exception ex)
            {

            }

            return new HttpStatusCodeResult(303);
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

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}', PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{eventData["OrderNo"].ToString()}' ";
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
                            REFERENCE_ORDER_NO = tracker.ORDER_NO
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: transaction fee transferred to barrway admin

                        double paidAmount = Convert.ToDouble(PackageData["fees_1"]);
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
                            REFERENCE_ORDER_NO = tracker.ORDER_NO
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
                            REFERENCE_ORDER_NO = tracker.ORDER_NO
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
                        REFERENCE_ORDER_NO = tracker.ORDER_NO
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
                            COMPANY_CODE = paymentHistoryModel.COMPANY_CODE,
                            CALENDAR_CODE = paymentHistoryModel.CALENDAR_CODE,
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
                            COMPANY_CODE = paymentHistoryModel.COMPANY_CODE,
                            CALENDAR_CODE = paymentHistoryModel.CALENDAR_CODE,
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

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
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
            catch (Exception ex)
            {

            }

            return new HttpStatusCodeResult(303);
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

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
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
                            REFERENCE_ORDER_NO = tracker.ORDER_NO
                        };

                        resultLedger = await masterService.CreateLedgerEntry(ledgerModel);


                        // payment adjustment: transaction fee transferred to barrway admin

                        double paidAmount = Convert.ToDouble(PackageData["PACKAGE_PRICE"]);
                        double transactionFee = Convert.ToDouble(currentSubscription.Data["TRANSACTION_FEE"]?.ToString());
                        double feeAmount = (double)((paidAmount * transactionFee)/100);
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
                            REFERENCE_ORDER_NO = tracker.ORDER_NO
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
                            REFERENCE_ORDER_NO = tracker.ORDER_NO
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
                        REFERENCE_ORDER_NO = tracker.ORDER_NO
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

                string query = $@"update ORDER_MASTER_1969 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}' where ORDER_NO = '{PackageData["OrderNo"].ToString()}' ";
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
            var PackageData = await masterService.GetSingleCompanyPackage(Id);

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
                VALIDITY_MONTHS = (isMonthly) ? 1 : 12,
                VALID_TILL = (isMonthly) ? DateTimeUtility.Now().AddMonths(1).ToString("yyyy-MM-dd HH:mm") : DateTimeUtility.Now().AddYears(1).ToString("yyyy-MM-dd HH:mm"),
                ORDER_PRICE = (isMonthly) ? Convert.ToDouble(PackageData.Data["PLAN_PRICE"]?.ToString()) : Convert.ToDouble(PackageData.Data["YEARA_PRICE"]?.ToString()) * 12,
                UPGRADE_PACKAGE_ADJUSTMENT = ((Convert.ToDouble(checkResult.Data) < 0) ? Convert.ToDouble(checkResult.Data) * -1 : Convert.ToDouble(checkResult.Data)),
                ORDER_QTY = 1,
                USER_ID = User.Identity.Name,
                PAYMENT_ID = "",
                PAYMENT_STATUS = "",
                ADMIN_AVAILABLE = PackageData.Data["COMPANY_ADMIN"]?.ToString(),
                COMPANY_AVAILABLE = PackageData.Data["AVAILABLE_COMPANY"]?.ToString(),
                IS_ACTIVE = (PackageData.Data["IS_FREE_PLAN"]?.ToString() == "Y") ? "Y" : "N",
                IS_FREE_PLAN = PackageData.Data["IS_FREE_PLAN"]?.ToString()
            };

            var result = await masterService.CreateBusinessOrder(order);
            if (result.Status)
            {
                order.ORDER_NO = result.Data;

                if (order.IS_FREE_PLAN == "Y")
                {
                    TempData["SuccessMessage"] = "Your free plan has been activated successfully!";
                    return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
                }

                BusinessOrderDetailsViewModel orderDetailsViewModel = new BusinessOrderDetailsViewModel()
                {
                    Order = order,
                };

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
            string UserId = User.Identity.Name;
            string OrderNo = model.ORDER_NO;

            var orderData = await businessUserService.GetSingleBusinessOrder(OrderNo);

            var PackageData = await masterService.GetSingleCompanyPackage(model.PACKAGE_ID);
            PackageData.Data.Add("OrderNo", OrderNo);
            PackageData.Data.Add("CompanyId", model.COMPANY_ID);

            try
            {
                var temp = JsonConvert.SerializeObject(PackageData.Data);

                Dictionary<string, string> metaData = new Dictionary<string, string>();

                metaData.Add("Data", temp.ToString());

                double price = 0;
                if (orderData.Data["IS_MONTHLY"]?.ToString() == "Y")
                {
                    price = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) * model.VALIDITY_MONTHS) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString());
                }
                else
                {
                    price = (Convert.ToDouble(orderData.Data["ORDER_PRICE"]?.ToString()) * 12) - Convert.ToDouble(orderData.Data["UPGRADE_PACKAGE_ADJUSTMENT"]?.ToString());
                }

                if (price <= 0)
                {
                    // package upgrade no need to take payment
                    string query = $@"update BUSINESS_ORDER_MASTER_1970 set VALID_TILL = '{DateTimeUtility.Now().AddMonths(model.VALIDITY_MONTHS).ToString("yyyy-MM-dd HH:mm")}', VALIDITY_MONTHS = {model.VALIDITY_MONTHS}, ORDER_PRICE = '{((price < 0) ? 0 : price)}', IS_ACTIVE = 'Y' where ORDER_NO = '{OrderNo}'
                                      update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{OrderNo}' and USER_ID = '{UserIdentity.UserName}'";

                    var updateOrderResult = await sqlFunction.ExecuteSqlCommandQuery(query);

                    if (updateOrderResult > 0)
                    {
                        TempData["SuccessMessage"] = "Your package has been upgraded successfully!";
                        return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
                    }
                    else
                    {
                        TempData["SuccessMessage"] = "Failed to upgrade your package. Please try after some time!";
                        return RedirectToAction("SubscriptionPlan", "BusinessAdmin");
                    }

                }
                else
                {
                    // implement payment module
                    string query = $@"update BUSINESS_ORDER_MASTER_1970 set VALID_TILL = '{DateTimeUtility.Now().AddMonths(model.VALIDITY_MONTHS).ToString("yyyy-MM-dd HH:mm")}', VALIDITY_MONTHS = {model.VALIDITY_MONTHS}, ORDER_PRICE = '{price}' where ORDER_NO = '{OrderNo}'";

                    var updateOrderResult = await sqlFunction.ExecuteSqlCommandQuery(query);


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
                               UnitAmount = (long)price*100,
                               Currency = "hkd",
                               ProductData = new SessionLineItemPriceDataProductDataOptions
                               {
                                   Name = PackageData.Data["PLAN_NAME"]?.ToString(),
                                   Description = PackageData.Data["PLAN_DESC"]?.ToString()
                               }

                            },
                            Quantity = 1
                        }
                    },
                            Mode = "payment",
                            Metadata = metaData,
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

                    if (model.PAYMENT_TYPE == "PAYPAL")
                    {



                        
                    }
                }



            }
            catch (Exception ex)
            {

            }

            return new HttpStatusCodeResult(303);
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

                    string query = $@"update BUSINESS_ORDER_MASTER_1970 set PAYMENT_STATUS = '{session.Status}',PAYMENT_ID = '{session.PaymentIntentId}', PAYMENT_DATE = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}', IS_ACTIVE = 'Y' where ORDER_NO = '{PackageData["OrderNo"].ToString()}';
                                        update BUSINESS_ORDER_MASTER_1970 set IS_ACTIVE = 'N' where ORDER_NO != '{PackageData["OrderNo"].ToString()}' and USER_ID = '{UserIdentity.UserName}'";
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
            try
            {
                //A resource representing a Payer that funds a payment Payment Method as paypal
                //Payer Id will be returned when payment proceeds or click to pay
                string payerId = Request.Params["PayerID"];
                if (string.IsNullOrEmpty(payerId))
                {
                    //this section will be executed first because PayerID doesn't exist
                    //it is returned by the create function call of the payment class
                    // Creating a payment
                    // baseURL is the url on which paypal sendsback the data.
                    //string baseURI = Request.Url.Scheme + "://" + Request.Url.Authority + "/Payment/PaymentWithPayPal?";
                    string baseURI = ConfigurationManager.AppSettings["baseurl"] + "/Payment/PaymentWithPayPal?";
                    //here we are generating guid for storing the paymentID received in session
                    //which will be used in the payment execution
                    var guid = Convert.ToString((new Random()).Next(100000));
                    //CreatePayment function gives us the payment approval url
                    //on which payer is redirected for paypal account payment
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
                    return Redirect(paypalRedirectUrl);
                }
                else
                {
                    // This function exectues after receving all parameters for the payment
                    var guid = Request.Params["guid"];
                    var executedPayment = ExecutePayment(apiContext, payerId, Session[guid] as string);
                    //If executed payment failed then we will show payment failure message to user
                    if (executedPayment.state.ToLower() != "approved")
                    {
                        return View("FailureView");
                    }
                }
            }
            catch (Exception ex)
            {
                return View("FailureView");
            }
            //on successful payment, show success page to user.
            return View("SuccessView");
        }
        private PayPal.Api.Payment payment;
        private Payment ExecutePayment(APIContext apiContext, string payerId, string paymentId)
        {
            var paymentExecution = new PaymentExecution() { payer_id = payerId };
            this.payment = new Payment() { id = paymentId };
            return this.payment.Execute(apiContext, paymentExecution);
        }
        private Payment CreatePayment(APIContext apiContext, string redirectUrl)
        {
            //create itemlist and add item objects to it
            var itemList = new ItemList() { items = new List<Item>() };
            //Adding Item Details like name, currency, price etc
            itemList.items.Add(new Item()
            {
                name = "Item Name comes here",
                currency = "hkd",
                price = "1",
                quantity = "1",
                sku = "sku"
            });
            var payer = new Payer() { payment_method = "paypal" };
            // Configure Redirect Urls here with RedirectUrls object
            var redirUrls = new RedirectUrls()
            {
                cancel_url = redirectUrl + "&Cancel=true",
                return_url = redirectUrl
            };
            // Adding Tax, shipping and Subtotal details
            var details = new Details()
            {
                tax = "1",
                shipping = "1",
                subtotal = "1"
            };
            //Final amount with details
            var amount = new Amount()
            {
                currency = "USD",
                total = "3", // Total must be equal to sum of tax, shipping and subtotal.
                details = details
            };
            var transactionList = new List<Transaction>();
            // Adding description about the transaction
            transactionList.Add(new Transaction()
            {
                description = "Transaction description",
                invoice_number = "your generated invoice number", //Generate an Invoice No
                amount = amount,
                item_list = itemList
            });
            this.payment = new Payment()
            {
                intent = "sale",
                payer = payer,
                transactions = transactionList,
                redirect_urls = redirUrls
            };
            // Create a payment using a APIContext
            return this.payment.Create(apiContext);
        }

    }
}