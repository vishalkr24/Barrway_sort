using Barrway.DTO.APIModels.Dashboard;
using Barrway.DTO.Common;
using Barrway.DTO.FormAPI;
using Barrway.DTO.Notification;
using Barrway.Service.IRepository;
using Barrway.Utility.Common;

using FormGeneratorDTOs.DTOs;
using NLog.Filters;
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


        public async Task<AddUpdateDelete> GetNotificationList(GenerateDynamicFormData data, string userId)
        {
            Dictionary<string, string> filters = new Dictionary<string, string>() {
                    { "NOTIFICATION_ENGLISH","noti.NOTIFICATION_ENGLISH"},
                    { "NOTIFICATION_CHINESE","noti.NOTIFICATION_CHINESE"},                    
                    { "SEND_TO","noti.SEND_TO"},                    
                    { "STATUS","noti.STATUS"},                    
                    { "SEND_DATE_TIME","noti.SEND_DATE_TIME"},
                    { "created_at","noti.created_at"},
                    { "updated_at","noti.updated_at"},
                    { "CALENDAR_NAME","clr.CALENDAR_NAME"},
                    { "COMPANY_NAME_ENGLISH","cmp.COMPANY_NAME_ENGLISH"},
            };

            string column = "", dir = "";
            if (data.sorters != null && data.sorters.Count() > 0)
            {
                column = data.sorters.FirstOrDefault().field;
                dir = data.sorters.FirstOrDefault().dir;
            }
            else
            {
                column = "created_at";
                dir = "desc";
            }

            List<string> applyFilter = new List<string>();
            if (data.filters != null && data.filters.Count() > 0)
            {
                foreach (var item in data.filters)
                {
                    if (filters.Any(x => x.Key == item.field) && !string.IsNullOrEmpty(item.value))
                    {
                        if (item.field == "created_at" || item.field == "updated_at" || item.field== "SEND_DATE_TIME")
                        {
                            string filter = await sqlFunction.GetDateFilter(item, "noti");
                            applyFilter.Add(filter);
                        }
                        else
                        {
                            string filter = filters[item.field] + " like N'%" + item.value + "%'";
                            applyFilter.Add(filter);
                        }

                    }
                }
            }

            string applyFilterQuery = string.Join(" and ", applyFilter);
            applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());

            int PageSize = data.size > 0 ? data.size : 20;
            int PageNumber = data.page > 0 ? data.page : 1;

         

            string sqlQuery = $@"declare @PageSize int={PageSize} ,  @PageNumber int={PageNumber} ; with formdata as (
                                    select  noti.*,cmp.COMPANY_NAME_ENGLISH,clr.CALENDAR_NAME from Push_Notification_1987 noti
									left join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.COMPANY_CODE=noti.COMPANY_CODE
									left join BUSINESS_ASSIGNED_USERS_1964 bau on cmp.Id = bau.COMPANY_ID
									left join BUSINESS_CALENDAR_MASTER_1925 clr on clr.CALENDAR_CODE=noti.CALENDAR_CODE
									where (bau.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}') OR (noti.CREATE_USER='{userId}' and noti.COMPANY_CODE='All'))
                                    {(!string.IsNullOrEmpty(applyFilterQuery) ? (" and " + applyFilterQuery) : "")}
                                    )
                                    Select COUNT(*) OVER() total_records,@PageSize size, @PageNumber as 'page',* from formdata  ORDER BY {column} {dir} OFFSET @PageSize * (@PageNumber - 1) ROWS   FETCH NEXT @PageSize ROWS ONLY OPTION(RECOMPILE);";




            var result = await sqlFunction.ExecuteSqlQuery(sqlQuery);

            if (result.Count > 0)
            {
                return new AddUpdateDelete() { Status = true, Message = DTO.Common.AppMessage.Success, Data = result };
            }
            else
            {
                return new AddUpdateDelete() { Status = false, Message = DTO.Common.AppMessage.NotFound };
            }
        }


        public async Task<AddUpdateDelete> SeveNotificationDetails(CreateNotification model)
        {
            try
            {
                string query = $@"INSERT INTO [dbo].[Push_Notification_1987] (
                                [formGroupKey],
                                [formID],
                                [userID],
                                [Current_Status],
                                [cycle],
                                [MasterFormID],
                                [MasterFormRow],
                                [formRecordOrder],
                                [formRecordStatus],
                                [ApprovalStatus],
                                [SEND_TO],
                                [SERVICE_ID],
                                [SESSION_ID],
                                [CLIENT_USER_ID],
                                [SEND_DATE_TIME],
                                [NOTIFICATION_ENGLISH],
                                [NOTIFICATION_CHINESE],
                                [STATUS],
                                [created_at],
                                [updated_at],
                                [updated_by],
                                [CALENDAR_CODE],
                                [COMPANY_CODE],
                                [CREATE_USER]
                            ) VALUES (
                                N'84886a398384',  
                                2357,                  
                                30314,                  
                                N'0',     
                                0,                   
                                0,                   
                                N'0',   
                                1,
                                0,
                                null,
                                N'{model.SendTo}',
                                {SQLUtility.DefaultNull(model.ServiceId)},    
                                {SQLUtility.DefaultNull(model.SessionId)},    
                                {SQLUtility.DefaultNull(model.ClientUserId)}, 
                                GETDATE(), 
                                N'{model.NotificationEnglish}', 
                                N'{model.NotificationChinese}', 
                                N'{model.Status}',       
                                GETDATE(),              
                                GETDATE(),                   
                                NULL,                  
                                {SQLUtility.DefaultNull(model.CalendarCode)},  
                                N'{model.CompanyCode}',   
                                N'{model.CreateUser}'     
                            );";

                int result = await sqlFunction.ExecuteSqlCommandQuery(query);

                if (result > 0)
                {
                    return new AddUpdateDelete() { Status = true, Message = "Success" };
                }
                else
                {
                    return new AddUpdateDelete() { Status = false, Message = "Not found" };
                }
            }
            catch (Exception ex)
            {
                return new AddUpdateDelete() { Status = false, Message = "Not found" };
            }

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
        

        public async Task<AddUpdateDelete> GetCalendarList(string userId)
        {
            string query = $@"select DISTINCT cal.Id, cal.COMPANY_CODE, cal.CALENDAR_CODE, cal.CALENDAR_NAME
								from BUSINESS_ASSIGNED_USERS_1964 bau
								join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.Id = bau.COMPANY_ID
								join BUSINESS_CALENDAR_MASTER_1925 cal on cal.COMPANY_CODE = cmp.COMPANY_CODE
								where 1=1
								and bau.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')
								and cmp.IS_ACTIVE = 'Y'
								and cal.STATUS != 'DELETED'";

            var result = await sqlFunction.ExecuteSqlQuery(query);

            if (result.Count() > 0)
            {
                return new AddUpdateDelete() { Status = true, Message = "success!", Data = result };
            }
            else
            {
                return new AddUpdateDelete() { Status = false, Message = "Some thing went wrong!" };
            }

        }

        public async Task<AddUpdateDelete> GetServiceList(string userId,string Calendercode)
        {
            string query = $@"select DISTINCT Sr.COMPANY_CODE, Sr.Id,Sr.CALENDAR_CODE,Sr.ACTIVITY_CODE,Sr.ACTIVITY_NAME ,sr.SERVICE_PAY_PER
								from BUSINESS_ASSIGNED_USERS_1964 bau
								join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.Id = bau.COMPANY_ID
								join BUSINESS_CALENDAR_MASTER_1925 cal on cal.COMPANY_CODE = cmp.COMPANY_CODE
								join SERVICE_MASTER_1933 sr on sr.CALENDAR_CODE = cal.CALENDAR_CODE
								where bau.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')
								and cmp.IS_ACTIVE = 'Y'
								and cal.STATUS != 'DELETED' and Sr.CALENDAR_CODE='{Calendercode}'";

            var result = await sqlFunction.ExecuteSqlQuery(query);

            return new AddUpdateDelete() { Status = true, Message = "success!", Data = result };

        }

        public async Task<AddUpdateDelete> GetClientList(string userId,string companyCode,string calendarCode = "")
        {
            string whereString = "";
            if (!string.IsNullOrEmpty(companyCode))
            {
                whereString = $" and t.COMPANY_CODE='{companyCode}'";
            } else if (!string.IsNullOrEmpty(companyCode) && !string.IsNullOrEmpty(calendarCode))
            {
                whereString = $" and t.COMPANY_CODE='{companyCode}' and t.CALENDAR_CODE='{calendarCode}'";
            }

            string query = $@"select distinct  um.Id,um.USER_ID,um.USER_EMAIL,um.USER_PHONE, pub.FIRST_NAME, pub.LAST_NAME
								from BUSINESS_ASSIGNED_USERS_1964 bau
								join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.Id = bau.COMPANY_ID
								join BUSINESS_CALENDAR_MASTER_1925 cal on cal.COMPANY_CODE = cmp.COMPANY_CODE
								join CALENDAR_FORM_1935 cf on cf.CALENDAR_CODE = cf.CALENDAR_CODE
								join TRANSACTION_MASTER_1942 t on t.formGroupKey = cf.formGroupKey
								join PARTICIPANT_MASTER_1940 p on p.Id = t.STUDENT
								join USER_MASTER_1915 um on um.USER_ID = p.STUDENT_ID
								join PUBLIC_USER_ACCOUNT_1943 pub on pub.USER_ID = um.USER_ID
								where 1=1
								and bau.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')
								and cmp.IS_ACTIVE = 'Y' and um.IS_ACTIVE='Y' {whereString}
								and cal.STATUS != 'DELETED'";

            var result = await sqlFunction.ExecuteSqlQuery(query);

            if (result.Count() > 0)
            {
                return new AddUpdateDelete() { Status = true, Message = "success!", Data = result };
            }
            else
            {
                return new AddUpdateDelete() { Status = false, Message = "Some thing went wrong!" };
            }
        }


        public async Task<List<NotificationPerson>> ParticiepentForAllUsers(string userId,string calendarCode,string companyCode,string levelType)
        {
            if (levelType == "calendar")
            {
                string query = $@"declare @CalendarCode nvarchar(20) = '{calendarCode}';

                                  with cte as (select DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN,PU.Preferred_language from TRANSACTION_MASTER_1942 TM         
                                                                     inner join PARTICIPANT_MASTER_1940 PM ON   TM.STUDENT=PM.Id
		                                                             INNER JOIN CALENDAR_FORM_1935  CF on CF.formGroupKey=TM.formGroupKey
		                                                             INNER JOIN USER_MASTER_1915 UM ON   UM.USER_ID=PM.STUDENT_ID
																	 inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
                                                                     inner join BUSINESS_CALENDAR_MASTER_1925 CLR on CLR.CALENDAR_CODE=TM.CALENDAR_CODE
																	 inner join BUSINESS_COMPANY_MASTER_1924 CM on CM.COMPANY_CODE=CLR.COMPANY_CODE
		                                                             WHERE TM.CALENDAR_CODE=@CalendarCode
									                                 union all
									                                 select distinct um.USER_ID, um.FB_MESSAGE_TOKEN,PU.Preferred_language from ORDER_MASTER_1969 ord
									                                 join USER_MASTER_1915 um on um.USER_ID = ord.USER_ID
																	 inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
                                                inner join BUSINESS_CALENDAR_MASTER_1925 CLR on CLR.CALENDAR_CODE=ord.CALENDAR_CODE
                                                                     inner join BUSINESS_COMPANY_MASTER_1924 CM on CM.COMPANY_CODE=CLR.COMPANY_CODE
									                                 where ord.ORDER_TYPE = 'PACKAGE' and ord.CALENDAR_CODE = @CalendarCode and ord.PAYMENT_STATUS = 'complete' ) select distinct * from cte;";

                var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(query)).ToList();
                return result;
            }
            if (levelType == "company")
            {
                string whereCond = "";
                
                if(companyCode== "All")
                {
                    whereCond = $"BAU.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')";
                }
                else
                {
                    whereCond = $"CM.COMPANY_CODE='{companyCode}'";
                }
                string query = $@"with cte as (select DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN,PU.Preferred_language from TRANSACTION_MASTER_1942 TM         
                                                                     inner join PARTICIPANT_MASTER_1940 PM ON   TM.STUDENT=PM.Id
		                                                             INNER JOIN CALENDAR_FORM_1935  CF on CF.formGroupKey=TM.formGroupKey
		                                                             INNER JOIN USER_MASTER_1915 UM ON   UM.USER_ID=PM.STUDENT_ID
																	 inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
																	 inner join BUSINESS_CALENDAR_MASTER_1925 CLR on CLR.CALENDAR_CODE=TM.CALENDAR_CODE
																	 inner join BUSINESS_COMPANY_MASTER_1924 CM on CM.COMPANY_CODE=CLR.COMPANY_CODE
                                                                     inner join BUSINESS_ASSIGNED_USERS_1964 BAU on BAU.COMPANY_ID=CM.Id
		                                                             WHERE {whereCond}
									                                 union all
									                                 select distinct um.USER_ID, um.FB_MESSAGE_TOKEN,PU.Preferred_language from ORDER_MASTER_1969 ord
									                                 join USER_MASTER_1915 um on um.USER_ID = ord.USER_ID
																	 inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
                                                                     inner join BUSINESS_CALENDAR_MASTER_1925 CLR on CLR.CALENDAR_CODE=ord.CALENDAR_CODE
                                                                     inner join BUSINESS_COMPANY_MASTER_1924 CM on CM.COMPANY_CODE=CLR.COMPANY_CODE
                                                                     inner join BUSINESS_ASSIGNED_USERS_1964 BAU on BAU.COMPANY_ID=CM.Id
									                                 where ord.ORDER_TYPE = 'PACKAGE' and ord.PAYMENT_STATUS = 'complete' and
                                                                     {whereCond}
                                                                     ) select distinct * from cte;";

                var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(query)).ToList();
                return result;
            }

            return new List<NotificationPerson>();
        }


        public async Task<List<NotificationPerson>> ParticiepentPerService(string serviceIds)
        {

            string sqlString = $@"with cte as (SELECT DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN,PU.Preferred_language FROM TRANSACTION_MASTER_1942 TM 
                                                                     INNER JOIN PARTICIPANT_MASTER_1940 PM ON PM.Id=TM.STUDENT
		                                                             INNER JOIN CALENDAR_FORM_1935 CF ON  CF.formGroupKey=TM.formGroupKey
		                                                             INNER JOIN form_calenderreferrence  CLR ON CF.formGroupKey =CLR.formGroupKey  AND CLR.referrenceFormId=2303
		                                                             INNER JOIN SERVICE_MASTER_1933 SM ON SM.Id=CLR.referrenceId
		                                                             INNER JOIN USER_MASTER_1915 UM ON UM.USER_ID=PM.STUDENT_ID 
                                                                     inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
                                                                     WHERE  SM.Id IN ({serviceIds})) 
                                                                     --and cast(cf.[start] as datetime) > '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")})
                                                                     select distinct * from cte;";

            var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(sqlString)).ToList();
            return result;

        }

        public async Task<List<NotificationPerson>> ParticiepenPerSession(string sessionIds,string calendarCode)
        {string sqlString = $@"with cte as (select distinct UM.USER_ID,UM.FB_MESSAGE_TOKEN,PU.Preferred_language from TRANSACTION_MASTER_1942  TM
		                                                             INNER JOIN PARTICIPANT_MASTER_1940  PM ON PM.Id=TM.STUDENT
				                                                     INNER JOIN CALENDAR_FORM_1935  CF ON CF.formGroupKey =TM.formGroupKey
				                                                     INNER JOIN USER_MASTER_1915  UM ON UM.USER_ID=PM.STUDENT_ID 
                                                                     inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
				                                                     WHERE CF.Id in ({sessionIds}) and CF.CALENDAR_CODE='{calendarCode}'						 
                                  )select distinct * from cte;";

            var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(sqlString)).ToList();
            return result;
        }
        
        public async Task<List<NotificationPerson>> ParticiepenPerClient(string clientIds)
        {string sqlString = $@"with cte as (select distinct UM.USER_ID,UM.FB_MESSAGE_TOKEN,PU.Preferred_language from USER_MASTER_1915  UM
                                                                     inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
				                                                     WHERE UM.Id in ({clientIds})					 
                                  )select distinct * from cte;";

            var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(sqlString)).ToList();
            return result;
        }

        public async Task<AddUpdateDelete> DeletePushNotification(int id)
        {
            try
            {
                string sqlString = $@"delete from Push_Notification_1987 where Id=" + id;
                var result = await sqlFunction.ExecuteSqlCommandQuery(sqlString);
                if (result > 0) {
                    return new AddUpdateDelete() { Status = true, Message = AppMessage.Success};
                }
                else
                {
                    return new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound };
                }
            }catch(Exception ex)
            {
                return new AddUpdateDelete() {Status=false,Message=ex.Message };
            }
        }


        public async Task<List<IDictionary<string, object>>> ParticiepenPerPerson()
        {

            string sqlString = $@"select * from  USER_MASTER_1915";//2845



            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        public async Task<List<IDictionary<string, object>>> GetSessionList(RequestSessionNotification model) {
            string sqlString = $@" SELECT clr.Id,clr.formGroupKey,clr.[start],clr.[end],clr.COMPANY_CODE,clr.CALENDAR_CODE,
                                   MAX(CASE WHEN clr_ref.referrenceFormId = 2303 THEN sm.ACTIVITY_NAME END) AS [SERVICE_NAME],
                                   MAX(CASE WHEN clr_ref.referrenceFormId = 2304 THEN (spm.FIRST_NAME + ' ' + spm.LAST_NAME) END) AS SERVICE_PROVIDER,
                                   MAX(CASE WHEN clr_ref.referrenceFormId = 2306 THEN lm.LOCATION_ADDRESS END) AS LOCATION_NAME
                                   FROM CALENDAR_FORM_1935 clr
                                   JOIN BUSINESS_CALENDAR_MASTER_1925 bclr ON clr.CALENDAR_CODE = bclr.CALENDAR_CODE
                                   JOIN BUSINESS_COMPANY_MASTER_1924 cmp ON cmp.COMPANY_CODE = bclr.COMPANY_CODE
                                   JOIN form_calenderreferrence clr_ref ON clr_ref.formgroupkey = clr.formGroupKey
                                   LEFT JOIN SERVICE_MASTER_1933 sm ON sm.Id = clr_ref.referrenceId AND clr_ref.referrenceFormId = 2303
                                   LEFT JOIN SERVICE_PROVIDER_MASTER_1934 spm ON spm.Id = clr_ref.referrenceId AND clr_ref.referrenceFormId = 2304
                                   LEFT JOIN LOCATION_MASTER_1936 lm ON lm.Id = clr_ref.referrenceId AND clr_ref.referrenceFormId = 2306
                                   where CAST(clr.[start] as date)>='{model.FROM_DATE}' and CAST(clr.[end] as date)<='{model.TO_DATE}' and clr.COMPANY_CODE='{model.COMPANY_CODE}' and clr.CALENDAR_CODE='{model.CALENDAR_CODE}'
                                   GROUP BY clr.Id,clr.formGroupKey,clr.[start],clr.[end],clr.COMPANY_CODE,clr.CALENDAR_CODE ";
            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }
    }
}
