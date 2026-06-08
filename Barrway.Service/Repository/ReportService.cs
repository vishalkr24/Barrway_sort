using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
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
    public class ReportService: IReportService
    {
        private readonly ISqlFunction sqlFunction;

        public ReportService(ISqlFunction sqlFunction)
        {
            this.sqlFunction = sqlFunction;
        }
        public async Task<List<IDictionary<string, object>>> GetClientBookingActivity(GenerateDynamicFormData data)
        {
            Dictionary<string, string> filters = new Dictionary<string, string>() {
                    { "STUDENT_NAME","parti.STUDENT_NAME"},
                    { "ATTENDANCE","trans.ATTENDANCE"},
                    { "CALENDAR_NAME","clr.CALENDAR_NAME"}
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
                        var filter = filters[item.field];

                        filter = filter + " like N'%" + item.value + "%'";
                        applyFilter.Add(filter);
                    }
                    if(item.field=="start" || item.field == "end")
                    {
                        string filter = CustomMethods.generateHeaderFilterSearchQuery(item.field, item.value, 0, false);
                        applyFilter.Add(filter);
                    }
                }
            }

            if(!string.IsNullOrEmpty(data.start) && !string.IsNullOrEmpty(data.end))
            {
                DateTime _start, _end;
                if(DateTime.TryParse(data.start,out _start) && DateTime.TryParse(data.end, out _end)){
                    string filter = $"( CAST(f.[start] as date) >='{_start.ToString("yyyy-MM-dd")}' and CAST(f.[end] as date) <='{_end.ToString("yyyy-MM-dd")}' )";
                    applyFilter.Add(filter);
                }
            }

            string applyFilterQuery = string.Join(" and ", applyFilter);
            applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());

            int PageSize = data.size > 0 ? data.size : 20;
            int PageNumber = data.page > 0 ? data.page : 1;
            string sqlString = $@"declare @PageSize int=10 ,  @PageNumber int=1 ; with formdata as (
                                  select f.*,
                                  (select sm.[ACTIVITY_NAME] from SERVICE_MASTER_1933 sm where Id = (select t_ref.referrenceId from form_calenderreferrence t_ref where formgroupKey = f.formGroupKey and t_ref.referrenceFormId = '2303')) as 'SERVICE_NAME'
                                  ,(select FIRST_NAME from SERVICE_PROVIDER_MASTER_1934 where Id = (select t_ref.referrenceId from form_calenderreferrence t_ref where formgroupKey = f.formGroupKey and t_ref.referrenceFormId = '2304')) as 'SERVICE_PROVIDER'
                                  ,(select LOCATION_ADDRESS from LOCATION_MASTER_1936 where Id = (select t_ref.referrenceId from form_calenderreferrence t_ref where formgroupKey = f.formGroupKey and t_ref.referrenceFormId = '2306')) as 'LOCATION_NAME',
                                  parti.STUDENT_NAME,parti.NICKNAME,parti.EMAIL,parti.STUDENT_ID [USER_ID],trans.ATTENDANCE,clr.CALENDAR_NAME
                                  from CALENDAR_FORM_1935 f
                                  join BUSINESS_CALENDAR_MASTER_1925 clr on clr.CALENDAR_CODE=f.CALENDAR_CODE
                                  join TRANSACTION_MASTER_1942 trans on f.formGroupKey=trans.formGroupKey 
                                  join PARTICIPANT_MASTER_1940 parti on trans.TRAN_USER_ID=parti.STUDENT_ID
                                  left join USER_MASTER_1915 um  on um.[USER_ID]=parti.STUDENT_ID
                                  where f.COMPANY_CODE = '{data.COMPANY_CODE}' {(!string.IsNullOrEmpty(applyFilterQuery) ? " and " + applyFilterQuery : "")}
                                  )
                                  Select COUNT(*) OVER() total_records,@PageSize size, @PageNumber as 'page',* from formdata ORDER BY {column} {dir} OFFSET @PageSize * (@PageNumber - 1) ROWS   FETCH NEXT @PageSize ROWS ONLY OPTION(RECOMPILE);";
            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }
        
        //public async Task<AddUpdateDelete> RunSettlementfromCompany(GenerateDynamicFormData data)
        //{
        //    //Dictionary<string, string> filters = new Dictionary<string, string>() {
        //    //        { "STUDENT_NAME","parti.STUDENT_NAME"},
        //    //        { "ATTENDANCE","trans.ATTENDANCE"},
        //    //        { "CALENDAR_NAME","clr.CALENDAR_NAME"}
        //    //    };

        //    //string column = "", dir = "";
        //    //if (data.sorters != null && data.sorters.Count() > 0)
        //    //{
        //    //    column = data.sorters.FirstOrDefault().field;
        //    //    dir = data.sorters.FirstOrDefault().dir;
        //    //}
        //    //else
        //    //{
        //    //    column = "created_at";
        //    //    dir = "desc";
        //    //}

        //    //List<string> applyFilter = new List<string>();
        //    //if (data.filters != null && data.filters.Count() > 0)
        //    //{
        //    //    foreach (var item in data.filters)
        //    //    {
        //    //        if (filters.Any(x => x.Key == item.field) && !string.IsNullOrEmpty(item.value))
        //    //        {
        //    //            var filter = filters[item.field];

        //    //            filter = filter + " like N'%" + item.value + "%'";
        //    //            applyFilter.Add(filter);
        //    //        }
        //    //        if(item.field=="start" || item.field == "end")
        //    //        {
        //    //            string filter = CustomMethods.generateHeaderFilterSearchQuery(item.field, item.value, 0, false);
        //    //            applyFilter.Add(filter);
        //    //        }
        //    //    }
        //    //}

        //    //if(!string.IsNullOrEmpty(data.start) && !string.IsNullOrEmpty(data.end))
        //    //{
        //    //    DateTime _start, _end;
        //    //    if(DateTime.TryParse(data.start,out _start) && DateTime.TryParse(data.end, out _end)){
        //    //        string filter = $"( CAST(f.[start] as date) >='{_start.ToString("yyyy-MM-dd")}' and CAST(f.[end] as date) <='{_end.ToString("yyyy-MM-dd")}' )";
        //    //        applyFilter.Add(filter);
        //    //    }
        //    //}

        //    //string applyFilterQuery = string.Join(" and ", applyFilter);
        //    //applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());

        //    //int PageSize = data.size > 0 ? data.size : 20;
        //    //int PageNumber = data.page > 0 ? data.page : 1;
        //    string sqlString = $@"select  um.USER_ID,cmp.COMPANY_CODE,cmp.COMPANY_NAME_ENGLISH,cmp.COMPANY_NAME_CHINESE,SUM(om.ORDER_PRICE) TOTAL_PAYMENT,(SUM(ld.CREDIT_COIN)-SUM(ld.DEBIT_COIN)) TOTAL_COMPANY_PAYMENT
        //                                , (SUM(ld_b.CREDIT_COIN)-SUM(ld_b.DEBIT_COIN)) TOTAL_BARRWAY_PAYMENT
        //                                from BUSINESS_COMPANY_MASTER_1924 cmp 
        //                                join USER_MASTER_1915 um on um.Id=cmp.CREATED_USER_ID
        //                                join BUSINESS_CALENDAR_MASTER_1925 clr on clr.COMPANY_CODE=cmp.COMPANY_CODE
        //                                join ORDER_MASTER_1969 om on om.CALENDAR_CODE=clr.CALENDAR_CODE and om.ORDER_TYPE in ('SLOT1','SLOT2','PACKAGE','COURSE')
        //                                join LEDGER_MASTER_1957 ld on ld.ORDER_NO=om.ORDER_NO and ld.LEDGER_TYPE='PRICE' and ld.USER_ID=um.USER_ID and ld.TRANSACTION_USER_TYPE in ('COMPANY_ADMIN')
        //                                join LEDGER_MASTER_1957 ld_b on ld_b.ORDER_NO=om.ORDER_NO and ld_b.LEDGER_TYPE='PRICE' and ld_b.USER_ID='BarrwayAdmin' and ld_b.TRANSACTION_USER_TYPE in ('BARRWAY_ADMIN')
        //                                group by um.USER_ID,cmp.COMPANY_CODE,cmp.COMPANY_NAME_ENGLISH,cmp.COMPANY_NAME_CHINESE";
        //    var result = await sqlFunction.ExecuteSqlQuery<SattlementCompanyModel>(sqlString);


        //    if (result.Count() == 0)
        //    {
        //        return new AddUpdateDelete() { Status = false, Message = "No records found" };
        //    }
        //    sqlString = $@" INSERT INTO [dbo].[SETTELMENT_INVOICE_MASTER_1988]
        //                    ([formGroupKey] ,[formID] ,[userID] ,[Current_Status] ,[cycle] ,[MasterFormID] ,[MasterFormRow],[formRecordOrder] ,[formRecordStatus],[ApprovalStatus]
        //                    ,[INVOICE_NO],[COMPANY_CODE],[FROM_DATE],[TO_DATE],[CLIENT_TOTAL_PAYMENT],[TOTAL_COMPANY_PAYMENT],[TOTAL_BARRWAY_PAYMENT],[SETTLEMENT_STATUS]
        //                    ,[created_at],[updated_at],[created_by],[updated_by])
        //                    VALUES";

        //    foreach (var item in result)
        //    {
        //        sqlString += "";
        //    }

        //    return result;
        //} 
    }
    
}
