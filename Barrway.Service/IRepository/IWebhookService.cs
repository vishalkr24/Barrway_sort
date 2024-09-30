using Barrway.DTO.Common;
using Barrway.DTO.BusinessModels;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Barrway.DTO.AuthViewModel;
using FormGeneratorDTOs.DTOs;

namespace Barrway.Service.IRepository
{
    public interface IWebhookService
    {
        Task<AddUpdateDelete> PaymentSuccessfull();
        Task<AddUpdateDelete> PaymentFailed();
    }
}
