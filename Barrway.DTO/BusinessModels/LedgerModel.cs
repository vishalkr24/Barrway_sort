using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.BusinessModels
{
    public class LedgerModel
    {
        public string ORDER_NO { get; set; }
        public double DEBIT_COIN { get; set; }
        public double CREDIT_COIN { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string COMPANY_CODE { get; set; }
        public string USER_ID { get; set; }
        public string TRANSACTION_TYPE { get; set; }
        public string LEDGER_TYPE { get; set; }
        public string REFERENCE_ORDER_NO { get; set; }
        public string TRANSACTION_USER_TYPE { get; set; } // COMPANY_ADMIN, BARRWAY_ADMIN, USER
    }
}
