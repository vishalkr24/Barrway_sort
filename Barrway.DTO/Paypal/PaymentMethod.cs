using FormGeneratorDTOs.DTOs;
using System.Net;
using System.Security.Cryptography;
using System.Security.Policy;

namespace Barrway.DTO.Paypal
{
    public class PaymentMethod
    {
        public string payer_selected { get; set; }
        public string payee_preferred { get; set; }
    }

    public static class ErrorCodeReason
    {
        public const string INSUFFICIENT_FUNDS = "The payer does not have enough funds in their account";
        public const string PAYMENT_DENIED = " The payment was denied by PayPal or the payer's bank.";
        public const string ACCOUNT_RESTRICTED = "The payer’s account has been restricted.";
        public const string TRANSACTION_REFUSED = "The transaction was refused due to risk or compliance reasons.";
        public const string INVALID_SHIPPING_ADDRESS = "The shipping address provided was invalid.";
        public const string EXPIRED_CARD = "The payer's card has expired";
    }
}