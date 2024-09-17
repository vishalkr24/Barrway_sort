using Barrway.DTO.Common;
using Barrway.DTO.Notification;
using Barrway.Service.IRepository;
using Barrway.Utility.Common;

using FormGeneratorDTOs.DTOs;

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
                    { "NOTIFICATION_ENGLISH","NOTIFICATION_ENGLISH"},
                    { "NOTIFICATION_CHINESE","NOTIFICATION_CHINESE"},                    
                    { "SEND_TO","SEND_TO"},                    
                    { "created_at","calendar.created_at"},
                    { "updated_at","calendar.updated_at"},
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
                        if (item.field == "created_at" || item.field == "updated_at")
                        {
                            string filter = await sqlFunction.GetDateFilter(item, "calendar");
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
                                    select Id,SEND_TO,SERVICE_ID,SESSION_ID,CLIENT_USER_ID,SEND_DATE_TIME,NOTIFICATION_ENGLISH,NOTIFICATION_CHINESE,STATUS,created_at,updated_at,CALENDAR_CODE,COMPANY_CODE,CREATE_USER  from Push_Notification_1987 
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
                                N'{model.ServiceId}',    
                                N'{model.SessionId}',    
                                N'{model.ClientUserId}', 
                                GETDATE(), 
                                N'{model.NotificationEnglish}', 
                                N'{model.NotificationChinese}', 
                                N'{model.Status}',       
                                GETDATE(),              
                                GETDATE(),                   
                                NULL,                  
                                N'{model.CalendarCode}',  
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
            string query = $@"select DISTINCT Sr.COMPANY_CODE, Sr.Id,Sr.CALENDAR_CODE,Sr.ACTIVITY_CODE,Sr.ACTIVITY_NAME 
								from BUSINESS_ASSIGNED_USERS_1964 bau
								join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.Id = bau.COMPANY_ID
								join BUSINESS_CALENDAR_MASTER_1925 cal on cal.COMPANY_CODE = cmp.COMPANY_CODE
								join SERVICE_MASTER_1933 sr on sr.CALENDAR_CODE = cal.CALENDAR_CODE
								where 1=1
								and bau.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')
								and cmp.IS_ACTIVE = 'Y'
								and cal.STATUS != 'DELETED' and Sr.CALENDAR_CODE='{Calendercode}'";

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

        public async Task<AddUpdateDelete> GetSessionList(string userId, string CalendarCode, string fromDate, string Todate)
        {

            string query = "";

            if(fromDate =="" && Todate == "")
            {
                query = $@"select Id,title,COMPANY_CODE,CALENDAR_CODE,start,[end] from CALENDAR_FORM_1935 where CALENDAR_CODE='CLR00100' AND  cast([start] as datetime) >= '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}'";
            }

            if (fromDate != "" && Todate != "")
            {
                query = $@"select Id,title,COMPANY_CODE,CALENDAR_CODE,start,[end] from CALENDAR_FORM_1935 where CALENDAR_CODE='CLR00100' AND  cast([start] as datetime) >= '{fromDate}' AND cast([end] as datetime) >= '{fromDate}'";
            }






            //    string query = $@"select DISTINCT cal.CALENDAR_CODE, cal.COMPANY_CODE, cf.[start], cf.[end]
            //from BUSINESS_ASSIGNED_USERS_1964 bau
            //join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.Id = bau.COMPANY_ID
            //join BUSINESS_CALENDAR_MASTER_1925 cal on cal.COMPANY_CODE = cmp.COMPANY_CODE
            //join CALENDAR_FORM_1935 cf on cf.CALENDAR_CODE = cf.CALENDAR_CODE
            //where 1=1
            //and bau.ASSIGNED_USER=(select Id from USER_MASTER_1915 where USER_ID='{userId}')
            //and cmp.IS_ACTIVE = 'Y'
            //and cal.STATUS != 'DELETED' and cf.activities = ''
            //and cast(cf.[start] as datetime) > '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}'";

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

        public async Task<AddUpdateDelete> GetClientList(string userId,string CompanyCode)
        {
            string query = $@"select DISTINCT pub.USER_ID, pub.FIRST_NAME, pub.LAST_NAME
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
								and cmp.IS_ACTIVE = 'Y'
								and cal.STATUS != 'DELETED'
								and cast(cf.[start] as datetime) > 'DateTimeUtility.Now().ToString('yyyy-MM-dd HH:mm')'";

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


        public async Task<List<NotificationPerson>> ParticiepentPerCalendar(string CalendarCode)
        {
            string query = $@"declare @CalendarCode nvarchar(max) = '{CalendarCode}';

                                  with cte as (select DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN,PU.Preferred_language from TRANSACTION_MASTER_1942 TM         
                                                                     inner join PARTICIPANT_MASTER_1940 PM ON   TM.STUDENT=PM.Id
		                                                             INNER JOIN CALENDAR_FORM_1935  CF on CF.formGroupKey=TM.formGroupKey
		                                                             INNER JOIN USER_MASTER_1915 UM ON   UM.USER_ID=PM.STUDENT_ID
																	 inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
		                                                             WHERE TM.CALENDAR_CODE=@CalendarCode
									                                 union all
									                                 select distinct um.USER_ID, um.FB_MESSAGE_TOKEN,PU.Preferred_language from ORDER_MASTER_1969 ord
									                                 join USER_MASTER_1915 um on um.USER_ID = ord.USER_ID
																	 inner join PUBLIC_USER_ACCOUNT_1943 PU on PU.USER_ID=UM.USER_ID
									                                 where ord.ORDER_TYPE = 'PACKAGE' and ord.CALENDAR_CODE = @CalendarCode and ord.PAYMENT_STATUS = 'complete' ) select distinct * from cte;";

            var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(query)).ToList();
            return result;
            
        }


        public async Task<List<NotificationPerson>> ParticiepentPerService(string ActivityId)
        {
            //string sqlString = $@"select distinct um.USER_ID, um.FB_MESSAGE_TOKEN from SERVICE_MASTER_1933 s
            //                    join TRANSACTION_MASTER_1942 t on t.ACTIVITY = s.Id
            //                    join PARTICIPANT_MASTER_1940 p on p.Id = t.STUDENT
            //                    join USER_MASTER_1915 um on um.USER_ID = p.STUDENT_ID
            //                    where s.Id = '{ActivityId}'";

            //string sqlString = $@"SELECT DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN FROM TRANSACTION_MASTER_1942 TM 
            //                      INNER JOIN PARTICIPANT_MASTER_1940 PM ON PM.Id=TM.STUDENT
            //                      INNER JOIN CALENDAR_FORM_1935 CF ON  CF.formGroupKey=TM.formGroupKey
            //                      INNER JOIN form_calenderreferrence  CLR ON CF.formGroupKey =CLR.formGroupKey  AND CLR.referrenceFormId=2303
            //                      INNER JOIN SERVICE_MASTER_1933 SM ON SM.Id=CLR.referrenceId
            //                      INNER JOIN USER_MASTER_1915 UM ON UM.USER_ID=PM.STUDENT_ID WHERE  SM.Id='{ActivityId}'";

            string sqlString = $@"declare @CalendarCode nvarchar(max) = (select CALENDAR_CODE from SERVICE_MASTER_1933 sm where sm.Id = '{ActivityId}');

                                  with cte as (SELECT DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN FROM TRANSACTION_MASTER_1942 TM 
                                                                     INNER JOIN PARTICIPANT_MASTER_1940 PM ON PM.Id=TM.STUDENT
		                                                             INNER JOIN CALENDAR_FORM_1935 CF ON  CF.formGroupKey=TM.formGroupKey
		                                                             INNER JOIN form_calenderreferrence  CLR ON CF.formGroupKey =CLR.formGroupKey  AND CLR.referrenceFormId=2303
		                                                             INNER JOIN SERVICE_MASTER_1933 SM ON SM.Id=CLR.referrenceId
		                                                             INNER JOIN USER_MASTER_1915 UM ON UM.USER_ID=PM.STUDENT_ID WHERE  SM.Id='{ActivityId}' and cast(cf.[start] as datetime) > '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}'

									                                 union all

									                                 select distinct um.USER_ID, um.FB_MESSAGE_TOKEN from ORDER_MASTER_1969 ord
									                                 join USER_MASTER_1915 um on um.USER_ID = ord.USER_ID
									                                 where ord.ORDER_TYPE = 'PACKAGE' and ord.CALENDAR_CODE = @CalendarCode and ord.PAYMENT_STATUS = 'complete'								 
                                  )

                                  select distinct * from cte;";

            var result = (await sqlFunction.ExecuteSqlQuery<NotificationPerson>(sqlString)).ToList();
            return result;

        }

        //public async Task<List<IDictionary<string, object>>> ParticiepentPerService(string ActivityId)
        //{

        //    //string sqlString = $@"select distinct um.USER_ID, um.FB_MESSAGE_TOKEN from SERVICE_MASTER_1933 s
        //    //                    join TRANSACTION_MASTER_1942 t on t.ACTIVITY = s.Id
        //    //                    join PARTICIPANT_MASTER_1940 p on p.Id = t.STUDENT
        //    //                    join USER_MASTER_1915 um on um.USER_ID = p.STUDENT_ID
        //    //                    where s.Id = '{ActivityId}'";

        //    //string sqlString = $@"SELECT DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN FROM TRANSACTION_MASTER_1942 TM 
        //    //                      INNER JOIN PARTICIPANT_MASTER_1940 PM ON PM.Id=TM.STUDENT
        //    //                      INNER JOIN CALENDAR_FORM_1935 CF ON  CF.formGroupKey=TM.formGroupKey
        //    //                      INNER JOIN form_calenderreferrence  CLR ON CF.formGroupKey =CLR.formGroupKey  AND CLR.referrenceFormId=2303
        //    //                      INNER JOIN SERVICE_MASTER_1933 SM ON SM.Id=CLR.referrenceId
        //    //                      INNER JOIN USER_MASTER_1915 UM ON UM.USER_ID=PM.STUDENT_ID WHERE  SM.Id='{ActivityId}'";

        //    string sqlString = $@"declare @CalendarCode nvarchar(max) = (select CALENDAR_CODE from SERVICE_MASTER_1933 sm where sm.Id = '{ActivityId}');

        //                          with cte as (SELECT DISTINCT UM.USER_ID,UM.FB_MESSAGE_TOKEN FROM TRANSACTION_MASTER_1942 TM 
        //                                                             INNER JOIN PARTICIPANT_MASTER_1940 PM ON PM.Id=TM.STUDENT
		      //                                                       INNER JOIN CALENDAR_FORM_1935 CF ON  CF.formGroupKey=TM.formGroupKey
		      //                                                       INNER JOIN form_calenderreferrence  CLR ON CF.formGroupKey =CLR.formGroupKey  AND CLR.referrenceFormId=2303
		      //                                                       INNER JOIN SERVICE_MASTER_1933 SM ON SM.Id=CLR.referrenceId
		      //                                                       INNER JOIN USER_MASTER_1915 UM ON UM.USER_ID=PM.STUDENT_ID WHERE  SM.Id='{ActivityId}'

								//	                                 union all

								//	                                 select distinct um.USER_ID, um.FB_MESSAGE_TOKEN from ORDER_MASTER_1969 ord
								//	                                 join USER_MASTER_1915 um on um.USER_ID = ord.USER_ID
								//	                                 where ord.ORDER_TYPE = 'PACKAGE' and ord.CALENDAR_CODE = @CalendarCode and ord.PAYMENT_STATUS = 'complete'								 
        //                          )

        //                          select distinct * from cte;";

        //    var result = await sqlFunction.ExecuteSqlQuery(sqlString);
        //    return result;
        //}

        public async Task<List<IDictionary<string, object>>> ParticiepenPerSession(string EventID)
        {



            //string sqlString = $@"select distinct um.USER_ID, um.FB_MESSAGE_TOKEN 
            //                        from CALENDAR_FORM_1935 cf
            //                        join TRANSACTION_MASTER_1942 t on t.SLOT = cf.Id
            //                        join PARTICIPANT_MASTER_1940 p on p.Id = t.STUDENT
            //                        join USER_MASTER_1915 um on um.USER_ID = p.STUDENT_ID
            //                        where cf.Id= '{EventID}'";//2845

            //string sqlString = $@"	select UM.USER_ID,UM.FB_MESSAGE_TOKEN from TRANSACTION_MASTER_1942  TM
            //                   INNER JOIN PARTICIPANT_MASTER_1940  PM ON PM.Id=TM.STUDENT
            //             INNER JOIN CALENDAR_FORM_1935  CF ON CF.formGroupKey =TM.formGroupKey
            //             INNER JOIN USER_MASTER_1915  UM ON UM.USER_ID=PM.STUDENT_ID 
            //             WHERE CF.Id='{EventID}'";

            string sqlString = $@"declare @CalendarCode nvarchar(max) = (select CALENDAR_CODE from CALENDAR_FORM_1935 cf where cf.Id = '{EventID}');

                                  with cte as (select UM.USER_ID,UM.FB_MESSAGE_TOKEN from TRANSACTION_MASTER_1942  TM
		                                                             INNER JOIN PARTICIPANT_MASTER_1940  PM ON PM.Id=TM.STUDENT
				                                                     INNER JOIN CALENDAR_FORM_1935  CF ON CF.formGroupKey =TM.formGroupKey
				                                                     INNER JOIN USER_MASTER_1915  UM ON UM.USER_ID=PM.STUDENT_ID 
				                                                     WHERE CF.Id='{EventID}'

									                                 union all

									                                 select distinct um.USER_ID, um.FB_MESSAGE_TOKEN from ORDER_MASTER_1969 ord
									                                 join USER_MASTER_1915 um on um.USER_ID = ord.USER_ID
									                                 where ord.ORDER_TYPE = 'PACKAGE' and ord.CALENDAR_CODE = @CalendarCode and ord.PAYMENT_STATUS = 'complete'								 
                                  )

                                  select distinct * from cte;";

            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }


        public async Task<List<IDictionary<string, object>>> ParticiepenPerPerson()
        {

            string sqlString = $@"select * from  USER_MASTER_1915";//2845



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
