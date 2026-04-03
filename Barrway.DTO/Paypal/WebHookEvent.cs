using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.Paypal
{
    public class WebHookEvent
    {
        public string id { get; set; }
        public DateTime create_time { get; set; }
        public string resource_type { get; set; }
        public string event_type { get; set; }
        public string summary { get; set; }

        //public Resource resource { get; set; }
        public dynamic resource { get; set; }
    }

    // 🔹 Resource (Main Payment Object)
    public class Resource
    {
        public string id { get; set; }
        public string state { get; set; }
        public string invoice_number { get; set; }
        public string billing_agreement_id { get; set; }

        public Amount amount { get; set; }
        public TransactionFee transaction_fee { get; set; }

        public string payment_mode { get; set; }
        public string protection_eligibility { get; set; }
        public string protection_eligibility_type { get; set; }

        public DateTime create_time { get; set; }
        public DateTime update_time { get; set; }

        public List<Link> links { get; set; }
    }

    // 🔹 Amount Details
    public class Amount
    {
        public double total { get; set; }
        public string currency { get; set; }
        public AmountDetails details { get; set; }
    }

    public class AmountDetails
    {
        public string subtotal { get; set; }
    }

    // 🔹 Transaction Fee
    public class TransactionFee
    {
        public string currency { get; set; }
        public string value { get; set; }
    }

    // 🔹 Transmission Info
    public class Transmission
    {
        public string webhook_url { get; set; }
        public string transmission_id { get; set; }
        public string status { get; set; }
    }
}
