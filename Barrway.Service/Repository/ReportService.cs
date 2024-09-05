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
    }
}
