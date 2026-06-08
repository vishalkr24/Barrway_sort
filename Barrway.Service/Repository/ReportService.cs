using Barrway.DTO.BusinessModels;
using Barrway.DTO.Common;
using Barrway.DTO.SuperAdminModels;
using Barrway.Service.IRepository;
using Barrway.Utility.Common;
using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.WebPages;
using System.Windows.Forms;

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
            string sqlString = $@"declare @PageSize int={PageSize} ,  @PageNumber int={PageNumber} ; with formdata as (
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
        
        public async Task<List<IDictionary<string, object>>> GetSettlementInvoiceReport(GenerateDynamicFormData data)
        {
            Dictionary<string, string> filters = new Dictionary<string, string>() {
                    { "COMPANY_NAME_ENGLISH","cmp.COMPANY_NAME_ENGLISH"},
                    { "SETTLEMENT_STATUS","f.SETTLEMENT_STATUS"},
                    { "INVOICE_NO","f.INVOICE_NO"},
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
                    if(item.field== "FROM_DATE" || item.field == "TO_DATE")
                    {
                        string filter = CustomMethods.generateHeaderFilterSearchQuery(item.field, item.value, 0, false);
                        applyFilter.Add(filter);
                    }
                }
            }

            string applyFilterQuery = string.Join(" and ", applyFilter);
            applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());

            int PageSize = data.size > 0 ? data.size : 20;
            int PageNumber = data.page > 0 ? data.page : 1;
            string sqlString = $@"declare @PageSize int={PageSize} ,  @PageNumber int={PageNumber}; with formdata as (
                                  select f.*,cmp.COMPANY_NAME_ENGLISH from [SETTELMENT_INVOICE_MASTER_1988] f
								   join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.COMPANY_CODE=f.[COMPANY_CODE]
                                   {(!string.IsNullOrEmpty(applyFilterQuery) ? " where " + applyFilterQuery : "")}
                                  )
                                  Select COUNT(*) OVER() total_records,@PageSize size, @PageNumber as 'page',* from formdata ORDER BY {column} {dir} OFFSET @PageSize * (@PageNumber - 1) ROWS   FETCH NEXT @PageSize ROWS ONLY OPTION(RECOMPILE);";
            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }
        public async Task<List<IDictionary<string, object>>> GetCompanySettlementInvoiceReport(GenerateDynamicFormData data)
        {
            Dictionary<string, string> filters = new Dictionary<string, string>() {
                    { "CALENDAR_NAME","cm.CALENDAR_NAME"},
                    { "SETTLEMENT_STATUS","sim.SETTLEMENT_STATUS"},
                    { "INVOICE_NO","f.INVOICE_NO"}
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
                    if (item.field == "FROM_DATE" || item.field == "TO_DATE")
                    {
                        string filter = CustomMethods.generateHeaderFilterSearchQuery(item.field, item.value, 0, false);
                        applyFilter.Add(filter);
                    }
                }
            }
            if (!string.IsNullOrEmpty(data.start) && !string.IsNullOrEmpty(data.end))
            {
                DateTime _start, _end;
                if (DateTime.TryParse(data.start, out _start) && DateTime.TryParse(data.end, out _end))
                {
                    string filter = $"( CAST(sim.[FROM_DATE] as date) >='{_start.ToString("yyyy-MM-dd")}' and CAST(sim.[TO_DATE] as date) <='{_end.ToString("yyyy-MM-dd")}' )";
                    applyFilter.Add(filter);
                }
            }

            string applyFilterQuery = string.Join(" and ", applyFilter);
            applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());

            int PageSize = data.size > 0 ? data.size : 20;
            int PageNumber = data.page > 0 ? data.page : 1;
            string sqlString = $@"declare @PageSize int={PageSize} ,  @PageNumber int={PageNumber} ; with formdata as (
                                  select f.*,cmp.COMPANY_NAME_ENGLISH,cm.CALENDAR_NAME,sim.SETTLEMENT_STATUS,sim.FROM_DATE,sim.TO_DATE from SETTELMENT_INVOICE_DETAIL_1989 f
                                  join SETTELMENT_INVOICE_MASTER_1988 sim on sim.INVOICE_NO=f.INVOICE_NO
                                  join BUSINESS_CALENDAR_MASTER_1925 cm on cm.CALENDAR_CODE=f.CALENDAR_CODE
                                  join BUSINESS_COMPANY_MASTER_1924 cmp on cmp.COMPANY_CODE=sim.[COMPANY_CODE]
                                  join USER_MASTER_1915 um on um.Id=cmp.CREATED_USER_ID
                                  where cmp.COMPANY_CODE='{data.COMPANY_CODE}'
                                   {(!string.IsNullOrEmpty(applyFilterQuery) ? " and " + applyFilterQuery : "")}
                                  )
                                  Select COUNT(*) OVER() total_records,@PageSize size, @PageNumber as 'page',* from formdata ORDER BY {column} {dir} OFFSET @PageSize * (@PageNumber - 1) ROWS   FETCH NEXT @PageSize ROWS ONLY OPTION(RECOMPILE);";
            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }


        public async Task<List<IDictionary<string, object>>> GetServiceProviderPaymentReport(GenerateDynamicFormData data)
        {
            Dictionary<string, string> filters = new Dictionary<string, string>() {
                    { "CALENDAR_NAME","cm.CALENDAR_NAME"},
                    { "LOCATION_NAME","lm.LOCATION_ADDRESS"},
                    { "SERVICE_NAME","sm.ACTIVITY_NAME"}
                };

            string column = "", dir = "";
            if (data.sorters != null && data.sorters.Count() > 0)
            {
                column = data.sorters.FirstOrDefault().field;
                dir = data.sorters.FirstOrDefault().dir;
            }
            else
            {
                column = "[start]";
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
                    if (item.field == "start" || item.field == "end")
                    {
                        string filter = CustomMethods.generateHeaderFilterSearchQuery(item.field, item.value, 0, false);
                        applyFilter.Add(filter);
                    }
                    if (item.field == "SERVICE_PROVIDER_NAME")
                    {
                        string filter = $" (spm.FIRST_NAME+' '+spm.LAST_NAME) like N'%{item.value}%' ";
                        applyFilter.Add(filter);
                    }
                }
            }
            if (!string.IsNullOrEmpty(data.start) && !string.IsNullOrEmpty(data.end))
            {
                DateTime _start, _end;
                if (DateTime.TryParse(data.start, out _start) && DateTime.TryParse(data.end, out _end))
                {
                    string filter = $"( CAST(f.[start] as date) >='{_start.ToString("yyyy-MM-dd")}' and CAST(f.[end] as date) <='{_end.ToString("yyyy-MM-dd")}' )";
                    applyFilter.Add(filter);
                }
            }

            string applyFilterQuery = string.Join(" and ", applyFilter);
            applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());
            string commonQuery = $@"select distinct f.Id,f.formGroupKey,f.CALENDAR_CODE,clr.CALENDAR_NAME,f.[start],f.[end],(spm.FIRST_NAME+' '+spm.LAST_NAME) as SERVICE_PROVIDER_NAME,spm.SERVICE_PROVIDER_ID,
                                  sm.ACTIVITY_NAME as [SERVICE_NAME],lm.LOCATION_ADDRESS as LOCATION_NAME,
                                  ROUND((DATEDIFF(MINUTE, f.[start], f.[end]) / 60.0),2) DURATION,
                                  dbo.GetServiceProviderPaymentRate(spm.SERVICE_PROVIDER_ID,ROUND((DATEDIFF(MINUTE, f.[start], f.[end]) / 60.0),2),1) TOTAL_PAYMENT,
                                  dbo.GetServiceProviderPaymentRate(spm.SERVICE_PROVIDER_ID,ROUND((DATEDIFF(MINUTE, f.[start], f.[end]) / 60.0),2),0) HOURLY_FEE
                                  from CALENDAR_FORM_1935 f
                                  join (select sm.ACTIVITY_NAME,sm.fees_1,sm.Id SERVICE_ID,clr_ref_sm.formgroupkey sm_formgroupkey from form_calenderreferrence clr_ref_sm join SERVICE_MASTER_1933 sm on clr_ref_sm.referrenceId=sm.Id and clr_ref_sm.referrenceFormId=2303) sm on sm.sm_formgroupkey=f.formGroupKey
                                  left join (select lm.LOCATION_ADDRESS,lm.Id LOCATION_ID,clr_ref_lm.formgroupkey lm_formgroupkey from form_calenderreferrence clr_ref_lm join LOCATION_MASTER_1936 lm on clr_ref_lm.referrenceId=lm.Id and clr_ref_lm.referrenceFormId=2306) lm on lm.lm_formgroupkey=f.formGroupKey
                                  left join (select spm.FIRST_NAME,spm.LAST_NAME,spm.Id SERVICE_PROVIDER_ID,clr_ref_spm.formgroupkey spm_formgroupkey,spm.HOURLY_RATE,spm.PAY_RATE,spm.PAY_BY_HOUR_MONTH from form_calenderreferrence clr_ref_spm join SERVICE_PROVIDER_MASTER_1934 spm on clr_ref_spm.referrenceId=spm.Id and clr_ref_spm.referrenceFormId=2304) spm on spm.spm_formgroupkey=f.formGroupKey
                                  join BUSINESS_CALENDAR_MASTER_1925 clr on clr.CALENDAR_CODE=f.CALENDAR_CODE
                                  left join TRANSACTION_MASTER_1942 trans on f.formGroupKey=trans.formGroupKey 
                                  left join PARTICIPANT_MASTER_1940 parti on trans.TRAN_USER_ID=parti.STUDENT_ID
                                  left join USER_MASTER_1915 um  on um.[USER_ID]=parti.STUDENT_ID
                                  where clr.COMPANY_CODE='{data.COMPANY_CODE}' {(!string.IsNullOrEmpty(applyFilterQuery) ? " and " + applyFilterQuery : "")}
                                  group by
                                  f.Id,f.formGroupKey,f.CALENDAR_CODE,clr.CALENDAR_NAME,f.[start],f.[end], sm.ACTIVITY_NAME,lm.LOCATION_ADDRESS,spm.FIRST_NAME,spm.LAST_NAME,spm.SERVICE_PROVIDER_ID";
            if (data.size == -1 && data.page == -1)
            {
                var result1= await sqlFunction.ExecuteSqlQuery(commonQuery);
                return result1;
            }
            int PageSize = data.size > 0 ? data.size : 20;
            int PageNumber = data.page > 0 ? data.page : 1;
            
            string sqlString = $@"declare @PageSize int={PageSize} ,  @PageNumber int={PageNumber} ; 
                                  with formdata as ({commonQuery})
                                  Select COUNT(*) OVER() total_records,@PageSize size, @PageNumber as 'page',* from formdata ORDER BY {column} {dir} OFFSET @PageSize * (@PageNumber - 1) ROWS   FETCH NEXT @PageSize ROWS ONLY OPTION(RECOMPILE);";
            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        


        public async Task<List<IDictionary<string, object>>> GetClientPaymentHistory(GenerateDynamicFormData data)
        {
            Dictionary<string, string> filters = new Dictionary<string, string>() {
                    { "CALENDAR_NAME","bclr.CALENDAR_NAME"},
                    { "ORDER_NO","om.ORDER_NO"},
                    { "ORDER_TYPE","om.ORDER_TYPE"},
                    { "PAYMENT_TYPE","om.PAYMENT_TYPE"},
                    { "ORDER_PRICE","om.ORDER_PRICE"},
                    { "PAYMENT_STATUS","om.PAYMENT_STATUS"},
                };

            string column = "", dir = "";
            if (data.sorters != null && data.sorters.Count() > 0)
            {
                column = data.sorters.FirstOrDefault().field;
                dir = data.sorters.FirstOrDefault().dir;
            }
            else
            {
                column = "[PAYMENT_DATE]";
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
                    if (item.field == "PAYMENT_DATE")
                    {
                        string filter = CustomMethods.generateHeaderFilterSearchQuery(item.field, item.value, 0, false);
                        applyFilter.Add(filter);
                    }
                    if (item.field == "CLIENT_NAME")
                    {
                        string filter = $" (um_d.FIRST_NAME+' '+um_d.LAST_NAME) like N'%{item.value}%' ";
                        applyFilter.Add(filter);
                    }
                    if (item.field == "PACKAGE_NAME")
                    {
                        if ("individual".Contains(item.value.ToLower()))
                        {
                            string filter = $" ( (clr_pm.PACKAGE_NAME like N'%{item.value}%') OR (sm.ACTIVITY_NAME like N'%{item.value}%') OR (om.ORDER_TYPE like '%slot%') )";
                            applyFilter.Add(filter);
                        }
                        else
                        {
                            string filter = $" ((clr_pm.PACKAGE_NAME like N'%{item.value}%') OR (sm.ACTIVITY_NAME like N'%{item.value}%')) ";
                            applyFilter.Add(filter);
                        }
                        
                    }
                }
            }
            if (!string.IsNullOrEmpty(data.start) && !string.IsNullOrEmpty(data.end))
            {
                DateTime _start, _end;
                if (DateTime.TryParse(data.start, out _start) && DateTime.TryParse(data.end, out _end))
                {
                    string filter = $"( CAST(om.[PAYMENT_DATE] as date) >='{_start.ToString("yyyy-MM-dd")}' and CAST(om.[PAYMENT_DATE] as date) <='{_end.ToString("yyyy-MM-dd")}' )";
                    applyFilter.Add(filter);
                }
            }

            string applyFilterQuery = string.Join(" and ", applyFilter);
            applyFilterQuery = applyFilterQuery.TrimEnd("and ".ToCharArray());

            int PageSize = data.size > 0 ? data.size : 20;
            int PageNumber = data.page > 0 ? data.page : 1;
            string sqlString = $@"declare @PageSize int={PageSize} ,  @PageNumber int={PageNumber} ; with formdata as (
                                  select distinct om.ORDER_NO,um_d.FIRST_NAME+' '+um_d.LAST_NAME CLIENT_NAME,bclr.CALENDAR_NAME,om.ORDER_TYPE,clr_pm.PACKAGE_NAME,sm.ACTIVITY_NAME,om.PAYMENT_DATE,om.PAYMENT_TYPE,om.ORDER_PRICE,
                                  om.PAYMENT_STATUS,(SUM(ld.CREDIT_COIN)-SUM(ld.DEBIT_COIN)) TOTAL_COMPANY_PAYMENT,
                                  (SUM(ld_b.CREDIT_COIN)-SUM(ld_b.DEBIT_COIN)) TOTAL_BARRWAY_PAYMENT
                                  from ORDER_MASTER_1969 om
                                  join BUSINESS_CALENDAR_MASTER_1925 bclr on bclr.CALENDAR_CODE=om.CALENDAR_CODE
                                  join USER_MASTER_1915 um on um.USER_ID=um.USER_ID
                                  join PUBLIC_USER_ACCOUNT_1943 um_d on um.USER_ID=um_d.USER_ID
                                  join LEDGER_MASTER_1957 ld on ld.ORDER_NO=om.ORDER_NO and ld.LEDGER_TYPE='PRICE' and ld.USER_ID=um.USER_ID and ld.TRANSACTION_USER_TYPE in ('COMPANY_ADMIN')
                                  join LEDGER_MASTER_1957 ld_b on ld_b.ORDER_NO=om.ORDER_NO and ld_b.LEDGER_TYPE='PRICE' and ld_b.USER_ID='BarrwayAdmin' and ld_b.TRANSACTION_USER_TYPE in ('BARRWAY_ADMIN')
                                  left join CALENDAR_PACKAGE_MASTER_1952 clr_pm on clr_pm.Id=om.PACKAGE_ID
                                  left join SERVICE_MASTER_1933 sm on sm.Id=om.SERVICE_ID and om.ORDER_TYPE='COURSE'
                                  where bclr.COMPANY_CODE='{data.COMPANY_CODE}'
                                  {(!string.IsNullOrEmpty(applyFilterQuery) ? " and " + applyFilterQuery : "")}
                                  group by 
                                  om.ORDER_NO,um_d.FIRST_NAME,um_d.LAST_NAME,bclr.CALENDAR_NAME,om.ORDER_TYPE,clr_pm.PACKAGE_NAME,om.PAYMENT_DATE,om.PAYMENT_TYPE,om.ORDER_PRICE,om.PAYMENT_STATUS,sm.ACTIVITY_NAME
                                  )
                                  Select COUNT(*) OVER() total_records,@PageSize size, @PageNumber as 'page',* from formdata ORDER BY {column} {dir} OFFSET @PageSize * (@PageNumber - 1) ROWS   FETCH NEXT @PageSize ROWS ONLY OPTION(RECOMPILE);";
            var result = await sqlFunction.ExecuteSqlQuery(sqlString);
            return result;
        }

        public async Task<AddUpdateDelete> RunSettlementfromCompany(SettlementCompanyReqModel data)
        {
            string sqlString = $@"select  um.USER_ID,cmp.COMPANY_CODE,cmp.COMPANY_NAME_ENGLISH,cmp.COMPANY_NAME_CHINESE,clr.CALENDAR_NAME,om.CALENDAR_CODE,om.ORDER_NO,SUM(om.ORDER_PRICE) TOTAL_PAYMENT,(SUM(ld.CREDIT_COIN)-SUM(ld.DEBIT_COIN)) TOTAL_COMPANY_PAYMENT
                                        , (SUM(ld_b.CREDIT_COIN)-SUM(ld_b.DEBIT_COIN)) TOTAL_BARRWAY_PAYMENT
                                        from BUSINESS_COMPANY_MASTER_1924 cmp 
                                        join USER_MASTER_1915 um on um.Id=cmp.CREATED_USER_ID
                                        join BUSINESS_CALENDAR_MASTER_1925 clr on clr.COMPANY_CODE=cmp.COMPANY_CODE
                                        join ORDER_MASTER_1969 om on om.CALENDAR_CODE=clr.CALENDAR_CODE and om.ORDER_TYPE in ('SLOT1','SLOT2','PACKAGE','COURSE')
                                        join LEDGER_MASTER_1957 ld on ld.ORDER_NO=om.ORDER_NO and ld.LEDGER_TYPE='PRICE' and ld.USER_ID=um.USER_ID and ld.TRANSACTION_USER_TYPE in ('COMPANY_ADMIN')
                                        join LEDGER_MASTER_1957 ld_b on ld_b.ORDER_NO=om.ORDER_NO and ld_b.LEDGER_TYPE='PRICE' and ld_b.USER_ID='BarrwayAdmin' and ld_b.TRANSACTION_USER_TYPE in ('BARRWAY_ADMIN')
                                        where om.created_at>='{data.FromDate}' and om.created_at<='{data.ToDate}' and om.PAYMENT_STATUS='complete' and (om.SETTLEMENT_STATUS is NULL or om.SETTLEMENT_STATUS!='PAID')
										and om.ORDER_NO not in (select ORDER_NO from invoice_detail_view)
                                        group by um.USER_ID,cmp.COMPANY_CODE,cmp.COMPANY_NAME_ENGLISH,cmp.COMPANY_NAME_CHINESE,om.CALENDAR_CODE,om.ORDER_NO,clr.CALENDAR_NAME";
            var result = await sqlFunction.ExecuteSqlQuery<SattlementCompanyModel>(sqlString);


            if (result.Count() == 0)
            {
                return new AddUpdateDelete() { Status = false, Message = "No records found" };
            }
            //Generate Invoice Master
            sqlString = "Declare @InvoiceId int;Declare @InvoiceNo varchar(50);";
            foreach (var item in result.GroupBy(x=>x.COMPANY_CODE))
            {
                sqlString+= $@" INSERT INTO [dbo].[SETTELMENT_INVOICE_MASTER_1988]
                            ([formGroupKey] ,[formID] ,[userID] ,[Current_Status] ,[cycle] ,[MasterFormID] ,[MasterFormRow],[formRecordOrder] ,[formRecordStatus],[ApprovalStatus]
                            ,[INVOICE_NO],[COMPANY_CODE],[FROM_DATE],[TO_DATE],[CLIENT_TOTAL_PAYMENT],[TOTAL_COMPANY_PAYMENT],[TOTAL_BARRWAY_PAYMENT],[SETTLEMENT_STATUS]
                            ,[created_at],[updated_at],[created_by],[updated_by])
                            VALUES";

                decimal? TOTAL_PAYMENT = item.Sum(x => x.TOTAL_PAYMENT);
                decimal? TOTAL_COMPANY_PAYMENT = item.Sum(x => x.TOTAL_COMPANY_PAYMENT);
                decimal? TOTAL_BARRWAY_PAYMENT = item.Sum(x => x.TOTAL_BARRWAY_PAYMENT);
                string formgroupkey=Guid.NewGuid().ToString();  
                sqlString += $@" ('{formgroupkey}' ,2358 ,30314 ,0 ,0 ,0 ,0 ,0 ,0 ,NULL ,NULL ,'{item.Key}' ,'{data.FromDate}' ,'{data.ToDate}' ,{TOTAL_PAYMENT} ,{TOTAL_COMPANY_PAYMENT} ,{TOTAL_BARRWAY_PAYMENT}
                                  ,'PENDING',getdate(),getdate(),NULL,NULL);
                                   set @InvoiceId= (SELECT CAST(SCOPE_IDENTITY() as int));
                                   set @InvoiceNo=(select INVOICE_NO from SETTELMENT_INVOICE_MASTER_1988 where Id=@InvoiceId)";



                var resultCalendarWhise = result.Where(x => x.COMPANY_CODE == item.Key).ToList();

                sqlString += $@"INSERT INTO [dbo].[SETTELMENT_INVOICE_DETAIL_1989]
                                ([formGroupKey] ,[formID] ,[userID] ,[Current_Status] ,[cycle] ,[MasterFormID] ,[MasterFormRow] ,[formRecordOrder] ,[formRecordStatus] ,[ApprovalStatus] ,[INVOICE_NO] ,
                                [created_at] ,[updated_at] ,[created_by],[updated_by],[CALENDAR_CODE],[CLIENT_TOTAL_PAYMENT],[TOTAL_COMPANY_PAYMENT],[TOTAL_BARRWAY_PAYMENT])
                                VALUES";
                foreach (var item2 in resultCalendarWhise.GroupBy(x => x.CALENDAR_CODE))
                {
                    decimal? CLR_TOTAL_PAYMENT = item2.Sum(x => x.TOTAL_PAYMENT);
                    decimal? CLR_TOTAL_COMPANY_PAYMENT = item2.Sum(x => x.TOTAL_COMPANY_PAYMENT);
                    decimal? CLR_TOTAL_BARRWAY_PAYMENT = item2.Sum(x => x.TOTAL_BARRWAY_PAYMENT);
                    sqlString += $@" ('{formgroupkey}' ,2359 ,30314 ,0 ,0 ,0 ,0 ,0 ,0 ,NULL ,@InvoiceNo ,getdate() ,getdate(),NULL ,NULL ,'{item2.Key}' ,{CLR_TOTAL_PAYMENT}
                                  ,{CLR_TOTAL_COMPANY_PAYMENT},{CLR_TOTAL_BARRWAY_PAYMENT}),";
                }
                sqlString = sqlString.Trim(',');
                sqlString += ";";

                sqlString += $@"INSERT INTO [dbo].[SETTELMENT_INVOICE_ORDER_LOG_1990]
                                ([formGroupKey] ,[formID] ,[userID] ,[Current_Status] ,[cycle] ,[MasterFormID] ,[MasterFormRow] ,[formRecordOrder] ,[formRecordStatus] ,[ApprovalStatus] ,[INVOICE_NO] ,[ORDER_NO],[CALENDAR_CODE],
                                [created_at] ,[updated_at] ,[created_by],[updated_by])
                                VALUES";

                var resultOrderWhise = result.Where(x => x.COMPANY_CODE == item.Key).ToList();
                foreach (var item2 in resultOrderWhise)
                {
                    sqlString += $@" ('{formgroupkey}' ,2359 ,30314 ,0 ,0 ,0 ,0 ,0 ,0 ,NULL ,@InvoiceNo ,'{item2.ORDER_NO}','{item2.CALENDAR_CODE}',getdate() ,getdate(),NULL ,NULL),";
                }
                sqlString = sqlString.Trim(',');
                sqlString += ";";
                foreach (var item2 in resultOrderWhise)
                {
                    sqlString += $@" 
                                    update ORDER_MASTER_1969 set SETTLEMENT_STATUS='UNPAID' where ORDER_NO='{item2.ORDER_NO}';";
                }
            }

            var resultInsert = await sqlFunction.ExecuteSqlCommandQuery(sqlString);
            if (resultInsert > 0)
            {
                return new AddUpdateDelete() { Status=true,Message=AppMessage.Success,Data=result};
            }
            return new AddUpdateDelete() { Status = false, Message = AppMessage.SomeInternalError};
        }

        public async Task<AddUpdateDelete> UpdateInvoiceStatus(UpdateInvoiceStatusRequestModel data)
        {
            try
            {
                if (string.IsNullOrEmpty(data.INVOICE_REMARKS))
                {
                    return new AddUpdateDelete() { Status = false, Message = "Remarks is required for updating settlement status." };
                }

                string sqlString = $@"update SETTELMENT_INVOICE_MASTER_1988
                                        set SETTLEMENT_STATUS = '{data.INVOICE_STATUS}',
                                        STATUS_UPDATE_REMARKS = '{data.INVOICE_REMARKS}',
                                        updated_at = '{DateTimeUtility.Now().ToString("yyyy-MM-dd HH:mm")}'
                                        where Id = '{data.INVOICE_ID}'";
                var result = await sqlFunction.ExecuteSqlCommandQuery(sqlString);

                if (result > 0)
                {
                    return new AddUpdateDelete() { Status = true, Message = "Invoice status updated successfully!" };
                }
                else
                {
                    return new AddUpdateDelete() { Status = false, Message = "Failed to update invoice status." };
                }
            }
            catch (Exception ex)
            {
                return new AddUpdateDelete() { Status = false, Message = "Failed to update invoice status." };
            }
        }

        public async Task<AddUpdateDelete> GetPrintInvoiceDetail(string orderNo)
        {
            string query = $@"select ord.*, comp.COMPANY_NAME_ENGLISH from ORDER_MASTER_1969 ord
                              join BUSINESS_CALENDAR_MASTER_1925 cal on cal.CALENDAR_CODE = ord.CALENDAR_CODE
                              join BUSINESS_COMPANY_MASTER_1924 comp on comp.COMPANY_CODE = cal.COMPANY_CODE 
                              where ord.ORDER_NO='{orderNo}'";
            var order_master = (await sqlFunction.ExecuteSqlQuery(query)).FirstOrDefault();
            Dictionary<string,object> data= new Dictionary<string,object>();
            if (order_master != null)
            {
                data["order_master"] = order_master;
                if (order_master["ORDER_TYPE"]?.ToString() == "PACKAGE")
                {
                    query = $@"select *from CALENDAR_PACKAGE_MASTER_1952 where Id={order_master["PACKAGE_ID"]?.ToString()}";
                    var package_master = (await sqlFunction.ExecuteSqlQuery(query)).FirstOrDefault();
                    if (package_master != null)
                    {
                        data["package_master"] = package_master;
                    }   
                }
                if (order_master["ORDER_TYPE"]?.ToString() == "COURSE")
                {
                    query = $@"select *from SERVICE_MASTER_1933 where Id={order_master["SERVICE_ID"]?.ToString()}";
                    var service_master = (await sqlFunction.ExecuteSqlQuery(query)).FirstOrDefault();
                    if (service_master != null)
                    {
                        data["servi_master"] = service_master;
                    }
                }
                query = $@"select um.*,pum.FIRST_NAME,pum.LAST_NAME from USER_MASTER_1915 um
                               join PUBLIC_USER_ACCOUNT_1943 pum on pum.USER_ID=um.USER_ID where um.USER_ID=N'{order_master["USER_ID"]?.ToString()}'";
                var user_master = (await sqlFunction.ExecuteSqlQuery(query)).FirstOrDefault();
                if (user_master != null)
                {
                    data["user_master"] = user_master;
                }
                return new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = data };
            }
            else
            {
                return new AddUpdateDelete() { Status=false,Message=AppMessage.NotFound};
            }
        }

        public async Task<AddUpdateDelete> GetSettlementInvoicePrintDetails(string invoiceId)
        {
            try
            {
                string query = $@"select 
                                company.COMPANY_CODE, company.COMPANY_NAME_ENGLISH, invm.INVOICE_NO, invm.FROM_DATE, invm.TO_DATE, 
                                invm.CLIENT_TOTAL_PAYMENT, invm.TOTAL_BARRWAY_PAYMENT, invm.TOTAL_COMPANY_PAYMENT,
                                invm.SETTLEMENT_STATUS, isNull(invm.SETTLEMENT_AMOUNT, 0.00) SETTLEMENT_AMOUNT, isNull(invm.STATUS_UPDATE_REMARKS, '') STATUS_UPDATE_REMARKS,                                
                                cal.CALENDAR_CODE, cal.CALENDAR_NAME, 
                                invd.CLIENT_TOTAL_PAYMENT as D_CLIENT_TOTAL_PAYMENT,
                                invd.TOTAL_BARRWAY_PAYMENT as D_TOTAL_BARRWAY_PAYMENT,
                                invd.TOTAL_COMPANY_PAYMENT as D_TOTAL_COMPANY_PAYMENT
                                from SETTELMENT_INVOICE_MASTER_1988 invm
                                join SETTELMENT_INVOICE_DETAIL_1989 invd on invm.INVOICE_NO = invd.INVOICE_NO
                                join BUSINESS_COMPANY_MASTER_1924 company on company.COMPANY_CODE = invm.COMPANY_CODE
                                join BUSINESS_CALENDAR_MASTER_1925 cal on cal.CALENDAR_CODE = invd.CALENDAR_CODE
                                where invm.Id = {invoiceId}";

                var invoiceDetails = await sqlFunction.ExecuteSqlQuery(query);

                SettlementInvoicePrintModel model = new SettlementInvoicePrintModel()
                {
                    SettlementAmount = Convert.ToDouble(invoiceDetails[0]["SETTLEMENT_AMOUNT"]?.ToString()).ToString("N2"),
                    SettlementStatus = invoiceDetails[0]["SETTLEMENT_STATUS"]?.ToString(),
                    Remarks = invoiceDetails[0]["STATUS_UPDATE_REMARKS"]?.ToString(),
                    CompanyName = invoiceDetails[0]["COMPANY_NAME_ENGLISH"]?.ToString(),
                    ClientTotalPayment = Convert.ToDouble(invoiceDetails[0]["CLIENT_TOTAL_PAYMENT"]?.ToString()).ToString("N2"),
                    TotalBarrwayPayment = Convert.ToDouble(invoiceDetails[0]["TOTAL_BARRWAY_PAYMENT"]?.ToString()).ToString("N2"),
                    TotalCompanyPayment = Convert.ToDouble(invoiceDetails[0]["TOTAL_COMPANY_PAYMENT"]?.ToString()).ToString("N2"),
                    FromDate = Convert.ToDateTime(invoiceDetails[0]["FROM_DATE"]?.ToString()).ToString("dd/MM/yyyy  "),
                    ToDate = Convert.ToDateTime(invoiceDetails[0]["TO_DATE"]?.ToString()).ToString("dd/MM/yyyy"),
                    Id = invoiceId,
                    InvoiceNo = invoiceDetails[0]["INVOICE_NO"]?.ToString()
                };

                List<SettlementDetailsModel> settlementDetails = new List<SettlementDetailsModel>();

                invoiceDetails.ForEach(x =>
                {
                    settlementDetails.Add(new SettlementDetailsModel()
                    {
                        CalendarCode = x["CALENDAR_CODE"]?.ToString(),
                        CalendarName = x["CALENDAR_NAME"]?.ToString(),
                        ClientTotalPayment = Convert.ToDouble(x["D_CLIENT_TOTAL_PAYMENT"]?.ToString()).ToString("N2"),
                        TotalCompanyPayment = Convert.ToDouble(x["D_TOTAL_COMPANY_PAYMENT"]?.ToString()).ToString("N2"),
                        TotalBarrwayPayment = Convert.ToDouble(x["D_TOTAL_BARRWAY_PAYMENT"]?.ToString()).ToString("N2")
                    });
                });

                model.SettlementDetails = settlementDetails;

                return new AddUpdateDelete() { Status = true, Message = "Success", Data = model };

            }
            catch (Exception ex)
            {
                return new AddUpdateDelete() { Status = false, Message = ex.Message, Data = new SettlementInvoicePrintModel() };
            }
        }
    }
}
