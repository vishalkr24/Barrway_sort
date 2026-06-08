using Barrway.DTO.Common;
using Barrway.DTO.UserAdminModels;
using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Barrway.Service.IRepository
{
    public interface ICalendarService
    {
        Task<AddUpdateDelete> UpdateCalendarReference(FormCalenderReferrenceTable data);
        Task<AddUpdateDelete<List<IDictionary<string, object>>>> GetPublicUserTransactionEvent(string eventIds);
        Task<IDictionary<string, object>> GetCalendarMaster(string code);
        Task<List<IDictionary<string, object>>> GetEvents(Form_DataTable data);
        Task<List<IDictionary<string, object>>> GetMyBooking(string userName, string companycode, DateTime start, DateTime end);
        Task<List<IDictionary<string, object>>> GetTransactionAll(string formGroupKey);
        Task<AddUpdateDelete> CheckOverlapEventSameResource(CheckOverlapEvent data);
    }
}
