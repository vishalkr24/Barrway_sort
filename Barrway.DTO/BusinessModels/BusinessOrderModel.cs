using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.BusinessModels
{
    public class BusinessOrderModel
    {
        public string ORDER_NO { get; set; }
        public string USER_ID { get; set; }
        public string PACKAGE_ID { get; set; }
        public string PLAN_NAME { get; set; }
        public string PLAN_DESCRIPTION { get; set; }
        public string CALENDAR_AVAILABLE { get; set; }
        public string SESSION_MONTH_COMPANY { get; set; }
        public string BOOKING_SESSION_COMPANY { get; set; }
        public double TRANSACTION_FEE { get; set; }                // commented by rohan on 19/07/2024
        public string COMPANY_ID { get; set; }
        public string VALID_TILL { get; set; }
        public int VALIDITY_MONTHS { get; set; }
        public string IS_MONTHLY { get; set; }
        public double ORDER_PRICE { get; set; }
        public string PAYMENT_ID { get; set; }
        public string PAYMENT_STATUS { get; set; }
        //public string PAYMENT_TYPE { get; set; } = "STRIPE";
        public string PAYMENT_TYPE { get; set; }
        public double ORDER_QTY { get; set; }
        public DateTime? PAYMENT_DATE { get; set; }
        public string IS_ACTIVE { get; set; }
        public string COMPANY_AVAILABLE { get; set; }
        public string ADMIN_AVAILABLE { get; set; }
        public string IS_FREE_PLAN { get; set; }
        public double UPGRADE_PACKAGE_ADJUSTMENT { get; set; } = 0;
        public string PROMOTION_CODE { get; set; }
        public string STRIPE_DEFAULT_PAYMENT_METHOD_ID { get; set; }
        public string CHANGE_TYPE { get; set; }
        public string STRIPE_SUBSCRIPTION_ID { get; set; }
        public string PAYPAL_SUBSCRIPTION_ID { get; set; }
    }

    public class StripePaymentMethodViewModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string number { get; set; }
        public string expiry { get; set; }
    }
}
