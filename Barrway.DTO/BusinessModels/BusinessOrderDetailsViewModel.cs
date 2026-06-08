using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.BusinessModels
{
    public class BusinessOrderDetailsViewModel
    {
        public BusinessOrderModel Order { get; set; }

        public StripePaymentMethodViewModel DefaultPayment { get; set; }

        public string PromotionCode { get; set; }

        public string PromotionDetails { get; set; }
    }
}
