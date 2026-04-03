using System.Collections.Generic;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Barrway.DTO.Paypal.Requests;
using Barrway.DTO.Paypal.Responses;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Barrway.Configuration;
using System.Collections;
using Barrway.Utility.Common;
using NLog;

namespace Barrway.Configuration
{
    public class PayPalClientApi
    {
        private HttpClient _client;
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        public PayPalClientApi()
        {
            CreateHttpClient();
        }

        public void CreateHttpClient()
        {
            _client = new HttpClient();
        }

        public async Task<AuthorizationResponseData> GetAuthorizationRequest()
        {
            EnsureHttpClientCreated();

            var byteArray = Encoding.ASCII.GetBytes($"{PaypalConfigHelper.ClientId}:{PaypalConfigHelper.ClientSecret}");
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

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

        public async Task<dynamic> GetSubscriptionDetails(string subscriptionId)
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

        public async Task<dynamic> GetSubscriptionRecentTransactions(string subscriptionId)
        {
            try
            {
                EnsureHttpClientCreated();

                var response = await _client.GetAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/subscriptions/{subscriptionId}/transactions?start_time={DateTimeUtility.Now().AddMonths(-1).ToString("yyyy-MM-ddTHH:mm:ss")}Z&end_time={DateTimeUtility.Now().ToString("yyyy-MM-ddTHH:mm:ss")}Z");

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

        public async Task<bool> ActiveSubscription(string id, SubscriptionStatusChangeRequest request)
        {
            EnsureHttpClientCreated();


            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/subscriptions/{id}/activate", httpRequestMessage.Content);

            return response.StatusCode == HttpStatusCode.NoContent;
        }
        public async Task<bool> SuspendSubscription(string id, SubscriptionStatusChangeRequest request)
        {
            EnsureHttpClientCreated();

            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/billing/subscriptions/{id}/suspend", httpRequestMessage.Content);

            return response.StatusCode == HttpStatusCode.NoContent;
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

        public async Task<bool> RefundSubscriptionAmount(string refundUrl, RefundRequest request)
        {
            EnsureHttpClientCreated();

            var requestContent = JsonConvert.SerializeObject(request);

            var httpRequestMessage = new HttpRequestMessage
            {
                Content = new StringContent(requestContent, Encoding.UTF8, "application/json")
            };

            httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client.PostAsync(refundUrl, httpRequestMessage.Content);

            return response.StatusCode == HttpStatusCode.NoContent;
        }

        public async Task<bool> VerifyEvent(string json, dynamic headerDictionary)
        {
            // !!IMPORTANT!!
            // Without this direct JSON serialization, PayPal WILL ALWAYS return verification_status = "FAILURE".
            // This is probably because the order of the fields are different and PayPal does not sort them. 
            try
            {
                // for local
                //var paypalVerifyRequestJsonString = $@"{{
                //""transmission_id"": ""{headerDictionary["Paypal-Transmission-Id"]}"",
                //""transmission_time"": ""{headerDictionary["Paypal-Transmission-Time"]}"",
                //""cert_url"": ""{headerDictionary["Paypal-Cert-Url"]}"",
                //""auth_algo"": ""{headerDictionary["Paypal-Auth-Algo"]}"",
                //""transmission_sig"": ""{headerDictionary["Paypal-Transmission-Sig"]}"",
                //""webhook_id"": ""04945232Y69665826"",
                //""webhook_event"": {json}
                //}}";


                // for live
                var paypalVerifyRequestJsonString = $@"{{
				""transmission_id"": ""{headerDictionary["PAYPAL-TRANSMISSION-ID"]}"",
				""transmission_time"": ""{headerDictionary["PAYPAL-TRANSMISSION-TIME"]}"",
				""cert_url"": ""{headerDictionary["PAYPAL-CERT-URL"]}"",
				""auth_algo"": ""{headerDictionary["PAYPAL-AUTH-ALGO"]}"",
				""transmission_sig"": ""{headerDictionary["PAYPAL-TRANSMISSION-SIG"]}"",
				""webhook_id"": ""04945232Y69665826"",
				""webhook_event"": {json}
				}}";


                var content = new StringContent(paypalVerifyRequestJsonString, Encoding.UTF8, "application/json");

                var resultResponse = await _client.PostAsync($"{PaypalConfigHelper.BaseUrl}/v1/notifications/verify-webhook-signature", content);

                var responseBody = await resultResponse.Content.ReadAsStringAsync();

                var verifyWebhookResponse = JsonConvert.DeserializeObject<WebHookVerificationResponse>(responseBody);

                if (verifyWebhookResponse.verification_status != "SUCCESS")
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.Info(ex);
                return false;
            }
            
        }

        public void SetToken(string token)
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public void EnsureHttpClientCreated()
        {
            if (_client == null)
            {
                CreateHttpClient();
            }
        }

    }
}