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
            string query = $@"select FB_TOKEN from PUBLIC_USER_ACCOUNT_1943 where USER_ID='{userId}'";
            var result = (await sqlFunction.ExecuteSqlQuery<FbToken>(query)).FirstOrDefault();
            return result;
        }

        public async Task<AddUpdateDelete> UpdateFBtoken(string userId, string token)
        {
            string query = $@"update PUBLIC_USER_ACCOUNT_1943 set  FB_TOKEN ='{token}'  where USER_ID='{userId}'";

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



        public async Task<List<IDictionary<string, object>>> GetCalendarList(string userId)
        {            

            string sqlString = $@"select DISTINCT BCL.Id,BCL.COMPANY_CODE,BCL.CALENDAR_CODE,BCL.CALENDAR_NAME from BUSINESS_CALENDAR_MASTER_1925 BCL 
                                inner join  BUSINESS_COMPANY_MASTER_1924 BCM  on BCM.COMPANY_CODE=BCL.COMPANY_CODE
                                where BCM.CREATED_USER_ID=(select Id from USER_MASTER_1915 where USER_ID='{userId}')";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }


        public async Task<List<IDictionary<string, object>>> GetServiceList(string userId)
        {
                      
            string sqlString = $@"SELECT DISTINCT Sr.Id,Sr.CALENDAR_CODE,Sr.ACTIVITY_CODE,Sr.ACTIVITY_NAME FROM SERVICE_MASTER_1933 Sr
                             inner join  BUSINESS_CALENDAR_MASTER_1925 BCL  on BCL.COMPANY_CODE=sr.COMPANY_CODE
		                     inner join  BUSINESS_COMPANY_MASTER_1924 BCM  on BCM.COMPANY_CODE=BCL.COMPANY_CODE
		                     inner join BUSINESS_ASSIGNED_USERS_1964 BAU   on BAU.COMPANY_ID=BCM.Id
			                    where BAU.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }


        public async Task<List<IDictionary<string, object>>> GetSessionList(string userId)
        {
            ////need to write
            string sqlString = $@"SELECT DISTINCT Sr.Id,Sr.CALENDAR_CODE,Sr.ACTIVITY_CODE,Sr.ACTIVITY_NAME FROM SERVICE_MASTER_1933 Sr
                             inner join  BUSINESS_CALENDAR_MASTER_1925 BCL  on BCL.COMPANY_CODE=sr.COMPANY_CODE
		                     inner join  BUSINESS_COMPANY_MASTER_1924 BCM  on BCM.COMPANY_CODE=BCL.COMPANY_CODE
		                     inner join BUSINESS_ASSIGNED_USERS_1964 BAU   on BAU.COMPANY_ID=BCM.Id
			                    where BAU.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        
        public async Task<List<IDictionary<string, object>>> GetClientList(string userId)
        {
            ////need to write
            string sqlString = $@"SELECT DISTINCT Sr.Id,Sr.CALENDAR_CODE,Sr.ACTIVITY_CODE,Sr.ACTIVITY_NAME FROM SERVICE_MASTER_1933 Sr
                             inner join  BUSINESS_CALENDAR_MASTER_1925 BCL  on BCL.COMPANY_CODE=sr.COMPANY_CODE
		                     inner join  BUSINESS_COMPANY_MASTER_1924 BCM  on BCM.COMPANY_CODE=BCL.COMPANY_CODE
		                     inner join BUSINESS_ASSIGNED_USERS_1964 BAU   on BAU.COMPANY_ID=BCM.Id
			                    where BAU.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }






        public async Task<List<IDictionary<string, object>>> ParticiepentPerCalendar(string CalanderCode)
        {

            //string sqlString = $@"SELECT DISTINCT um.USER_ID,um.USER_EMAIL,um.FB_MESSAGE_TOKEN  FROM USER_MASTER_1915  um
            //                inner join PARTICIPANT_MASTER_1940 PM on PM.STUDENT_ID=um.USER_ID 
            //                inner join TRANSACTION_MASTER_1942 tm ON TM.STUDENT=PM.Id
            //                where tm.CALENDAR_CODE='{CalanderCode}'";

            string sqlString = $@"SELECT um.USER_ID, 
                           MAX(um.USER_EMAIL) AS USER_EMAIL, 
                           MAX(um.FB_MESSAGE_TOKEN) AS FB_MESSAGE_TOKEN
                    FROM USER_MASTER_1915 um
                    INNER JOIN PARTICIPANT_MASTER_1940 PM ON PM.STUDENT_ID = um.USER_ID
                    INNER JOIN TRANSACTION_MASTER_1942 tm ON tm.STUDENT = PM.Id
                    WHERE tm.CALENDAR_CODE = '{CalanderCode}'
                    GROUP BY um.USER_ID";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }





        public async Task<List<IDictionary<string, object>>> ParticiepentPerService(string ActivityId)
        {
            string sqlString = $@"select DISTINCT pm.STUDENT_ID,um.FB_MESSAGE_TOKEN from CALENDAR_FORM_1935 CM
                     inner join TRANSACTION_MASTER_1942 TM on TM.SLOT=CM.Id
                     join PARTICIPANT_MASTER_1940 PM on TM.STUDENT=Pm.Id 
                     inner join USER_MASTER_1915 um on um.USER_ID=PM.STUDENT_ID
                     where CM.activities='{ActivityId}' ";//129

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        public async Task<List<IDictionary<string, object>>> ParticiepenPerClassORcourse(string EventID)
        {

            string sqlString = $@"select DISTINCT pm.STUDENT_ID,CM.Id,um.FB_MESSAGE_TOKEN from CALENDAR_FORM_1935 CM
                                 inner join TRANSACTION_MASTER_1942 TM on TM.SLOT=CM.Id
                                 inner join PARTICIPANT_MASTER_1940 PM on TM.STUDENT=Pm.Id 
                                 inner join USER_MASTER_1915 um on um.USER_ID=PM.STUDENT_ID
                                 where CM.Id='{EventID}'";//2845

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
