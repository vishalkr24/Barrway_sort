using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.Paypal.Requests
{
    public class CreatePlanRequest
    {
        public string product_id { get; set; }
        public string name { get; set; }
        public string description { get; set; }
        public string status { get; set; }
        public List<BillingCycle> billing_cycles { get; set; }
        public PaymentPreferences payment_preferences { get; set; }
        public Taxes taxes { get; set; }
    }


    public class CreateProductRequest
    {
        public string name { get; set; }
        public string description { get; set; }
        public string type { get; set; } = "SERVICE"; // Default to "SERVICE" for subscriptions
        public string category { get; set; } = "SOFTWARE"; // Example category
    }
}