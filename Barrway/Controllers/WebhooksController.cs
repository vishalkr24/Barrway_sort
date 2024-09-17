using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Stripe;
using System.IO;

public class WebhooksController : Controller
{
    private const string webhookSecret = "whsec_c8700430c2e5ac4ae0c7ce7fb542783e8ace603bcc7e78f7158f3eec7af61e4c"; // Replace with your actual webhook secret

    [HttpPost]
    [Route("stripewebhook")]
    public ActionResult StripeWebhook()
    {
        var json = new StreamReader(Request.InputStream).ReadToEnd();
        Event stripeEvent;

        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"], webhookSecret);
        }
        catch (StripeException e)
        {
            return new HttpStatusCodeResult(400, e.Message);
        }

        // Handle the webhook event types
        switch (stripeEvent.Type)
        {
            case "invoice.payment_succeeded":
                var invoice = stripeEvent.Data.Object as Invoice;
                HandlePaymentSuccess(invoice);
                break;
            case "invoice.payment_failed":
                var failedInvoice = stripeEvent.Data.Object as Invoice;
                HandlePaymentFailure(failedInvoice);
                break;
        }

        return new HttpStatusCodeResult(200);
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
