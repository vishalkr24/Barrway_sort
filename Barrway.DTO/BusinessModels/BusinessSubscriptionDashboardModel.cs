using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.BusinessModels
{
    public class BusinessSubscriptionDashboardViewModel
    {
        public int Id { get; set; }
        public string COMPANY_CODE { get; set; } = String.Empty;
        public string COMPANY_NAME_ENGLISH { get; set; } = String.Empty;
        public string COMPANY_NAME_CHINESE { get; set; } = String.Empty;
        public string COMPANY_PHONE { get; set; } = String.Empty;
        public string COMPANY_EMAIL { get; set; } = String.Empty;
        public string COMPANY_ADDRESS { get; set; } = String.Empty;

        public string IS_FREE_PLAN { get; set; } = String.Empty;
        public string GATEWAY_TYPE { get; set; } = String.Empty;

        public string CARD_TYPE { get; set; } = String.Empty;
        public string CARD_NUMBER { get; set; } = String.Empty;
        public string CARD_EXPIRY_DATE { get; set; } = String.Empty;
        public string SUBSCRIPTION_STATUS { get; set; } = String.Empty;

        public string PAYPAL_CARD_TYPE { get; set; } = String.Empty;
        public string PAYPAL_CARD_NUMBER { get; set; } = String.Empty;
        public string PAYPAL_CARD_EXPIRY_DATE { get; set; } = String.Empty;
        public bool PAYPAL_IS_SUBSCRIPTION_ACTIVE { get; set; }


    }

}
