using Barrway.Configuration;
using Barrway.DTO.APIModels.Company;
using Barrway.DTO.APIModels.Dashboard;
using Barrway.DTO.APIModels.SearchAPI;
using Barrway.DTO.Paypal;
using Barrway.Security;
using Barrway.Service.IRepository;
using Microsoft.AspNet.Http;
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

namespace Barrway.Controllers.API.v1
{
    public class PaypalWebhooksController : ApiController
    {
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

                var isValidEvent = await VerifyEvent(json, headersDictionary);
                
                if (isValidEvent)
                {
                    var webhookEvent = JsonConvert.DeserializeObject<WebHookEvent>(json);

                    switch (webhookEvent.event_type)
                    {
                        case "BILLING.SUBSCRIPTION.ACTIVATED":
                            // Activate the subscription -- Use webhookEvent.resource to get event data
                            break;
                        case "BILLING.SUBSCRIPTION.CANCELLED":
                            // Cancel the subscription -- Use webhookEvent.resource to get event data
                            break;
                        case "PAYMENT.SALE.COMPLETED":
                            // Add Recurring Payment -- Use webhookEvent.resource to get event data
                            break;
                    }
                    //https://api.sandbox.paypal.com/v1/payments/sale/94B86548SC282320N/refund
                    //I-TBHAH1F8HLEM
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

            var isValidEvent = await paypalHelper.VerifyEvent(json, headerDictionary);

            return isValidEvent;

        }

        private void HandlePaymentSuccess(Invoice invoice)
        {
            // Update your database with the success status
            // Example: UpdateSubscriptionStatus(invoice.SubscriptionId, "Paid");
        }

        private void HandlePaymentFailure(Invoice invoice)
        {
            // Update your database with the failure status
            // Example: UpdateSubscriptionStatus(invoice.SubscriptionId, "Failed");
        }
    }
}
