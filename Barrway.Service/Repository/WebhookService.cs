using Dapper;
using Barrway.Service.IRepository;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Barrway.DTO.Common;
using Barrway.DTO.BusinessModels;
using FormGeneratorDTOs.DTOs;
using Barrway.Utility.Common;
using Newtonsoft.Json;
using System.Security.Cryptography;
using Barrway.DTO.MarketplaceModels;
using System.Runtime.InteropServices;
using System.IO;
using System.Web;
using System.ComponentModel;
using NLog.LayoutRenderers.Wrappers;
using Barrway.DTO.FormAPI;
using Barrway.DTO.APIModels.Dashboard;
using System.Reflection;
using Firebase.Auth;
using System.Runtime.InteropServices.WindowsRuntime;
using System.IO.Packaging;

namespace Barrway.Service.Repository
{
    public class WebhookService : IWebhookService
    {
        private readonly string connectionString;
        private readonly ISqlFunction sqlFunction;
        private readonly IFormAPIRepository formAPIRepository;
        private readonly IMasterService masterService;

        public WebhookService(IFormAPIRepository formAPIRepository, ISqlFunction sqlFunction, IMasterService masterService)
        {
            this.connectionString = ConfigurationManager.ConnectionStrings["connectionString"].ConnectionString;
            this.formAPIRepository = formAPIRepository;
            this.sqlFunction = sqlFunction;
            this.masterService = masterService;
        }

        public async Task<AddUpdateDelete> PaymentSuccessfull()
        {
            try
            {
                return new AddUpdateDelete() { Status = true, Message = "Success" };
            }
            catch (Exception ex)
            {
                return new AddUpdateDelete() { Status = false, Message = "Something went wrong!" };
            }
        }

        public async Task<AddUpdateDelete> PaymentFailed()
        {
            try
            {
                return new AddUpdateDelete() { Status = true, Message = "Success" };
            }
            catch (Exception ex)
            {
                return new AddUpdateDelete() { Status = false, Message = "Something went wrong!" };
            }
        }
    }
}
