using Barrway.DTO.Common;
using Barrway.DTO.Notification;
using Barrway.Service.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.Repository
{
    public class NotificationService : INotificationService
    {
        private readonly ISqlFunction sqlFunction;

        public NotificationService(ISqlFunction sqlFunction)
        {
            this.sqlFunction = sqlFunction;
        }
        public async Task<FbToken> GetuserFBtoken(string userId)
        {
            string query = $@"select FB_MESSAGE_TOKEN from USER_MASTER_1915 where USER_ID=N'{userId}'";
            var result = (await sqlFunction.ExecuteSqlQuery<FbToken>(query)).FirstOrDefault();            
            return result;
        }

        public async Task<AddUpdateDelete> UpdateFbMessageToken(string userId,string token)
        {
            string query = $@"update USER_MASTER_1915 set  FB_MESSAGE_TOKEN ='{token}'  where USER_ID=N'{userId}'";

            var result = await sqlFunction.ExecuteSqlCommandQuery(query);

            if (result > 0)
            {
                return new AddUpdateDelete() { Status = true, Message =AppMessage.Success };
            }
            else
            {
                return new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound };
            }
        }
        public async Task<List<IDictionary<string, object>>> ParticiepenPerClassORcourse(string CalanderCode)
        {
           
            string sqlString = $@"";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        public async Task<List<IDictionary<string, object>>> ParticiepentPerCalendar(string CalanderCode)
        {

            string sqlString = $@"";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        public async Task<List<IDictionary<string, object>>> ParticiepenPerService( string CalanderCode)
        {
            string sqlString = $@"";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        public async Task<List<IDictionary<string, object>>> ParticiepenPerClassORcourse(string CompanyCode, string CalanderCode)
        {
            string sqlString = $@"";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }


        public void GetNotification()
        {
            try
            {
                
            }
            catch (Exception ex)
            {
                ex.ToString();
            }
        }


        public void SendNotification(string SentTo)
        {
            try
            {
               
            }
            catch (Exception ex)
            {
                ex.ToString();
            }
        }

        
    }
}
