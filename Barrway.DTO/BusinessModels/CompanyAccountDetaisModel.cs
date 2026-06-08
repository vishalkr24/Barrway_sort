using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.DTO.BusinessModels
{
    public class CompanyAccountDetailsModel
    {
        public string Id { get; set; }
        public string COMPANY_CODE { get; set; } = String.Empty;
        public string BANK_NAME { get; set; } = String.Empty;
        public string BANK_CODE { get; set; } = String.Empty;
        public string ACCOUNT_NUMBER { get; set; } = String.Empty;
        public string ACCOUNT_HOLDER_NAME { get; set; } = String.Empty;
    }

}
