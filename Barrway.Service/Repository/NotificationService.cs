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


       

        public async Task<FbTocken> GetuserFBtoken(string userId)
        {
            string query = $@"select FB_TOCKEN from PUBLIC_USER_ACCOUNT_1943 where USER_ID='{userId}'";
            var result = (await sqlFunction.ExecuteSqlQuery<FbTocken>(query)).FirstOrDefault();            
            return result;
        }

        public async Task<AddUpdateDelete> UpdateFBtoken(string userId,string token)
        {
            string query = $@"update PUBLIC_USER_ACCOUNT_1943 set  FB_TOCKEN ='{token}'  where USER_ID='{userId}'";

            var result = await sqlFunction.ExecuteSqlCommandQuery(query);

            if (result > 0)
            {
                return new AddUpdateDelete() { Status = true, Message = "success!" };
            }
            else
            {
                return new AddUpdateDelete() { Status = false, Message = "Some thing went wrong!" };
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
