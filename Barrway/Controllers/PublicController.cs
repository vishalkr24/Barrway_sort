using Barrway.Service.IRepository;
using Barrway.DTO.BusinessModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json;
using System.Threading.Tasks;
using Barrway.DTO.Common;
using System.IO;
using Barrway.Security;
using FormGeneratorDTOs.DTOs;
using Barrway.Resources;

namespace Barrway.Controllers
{
    public class PublicController : BaseController
    {

        private readonly IBusinessUserService businessUserService;
        private readonly IGlobalMasterService globalMasterService;
        private readonly IPublicUserService publicUserService;

        public PublicController(IBusinessUserService businessUserService, IGlobalMasterService globalMasterService, IPublicUserService publicUserService)
        {
            this.businessUserService = businessUserService;
            this.globalMasterService = globalMasterService;
            this.publicUserService = publicUserService;
        }

        #region Data Methods

        public async Task<string> GetRole()
        {
            if (User.Identity.IsAuthenticated)
            {
                return UserIdentity.Role.ToString();
            }
            else
            {
                return null;
            }
        }


        public async Task<ActionResult> GetCountryMaster()
        {
            try
            {
                var result = await globalMasterService.GetCountryMaster();

                if (result.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = result.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetCityMaster(string CountryId)
        {
            try
            {
                var result = await globalMasterService.GetCityMaster(CountryId);

                if (result.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = result.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetDistrictMaster(string CityId)
        {
            try
            {
                var result = await globalMasterService.GetDistrictMaster(CityId);

                if (result.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = result.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetAllDistrictMaster()
        {
            try
            {
                var result = await globalMasterService.GetDistrictMaster();

                if (result.Status)
                {
                    return Json(new AddUpdateDelete() { Status = true, Data = result.Data, Message = AppMessage.Success }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new AddUpdateDelete() { Status = false, Message = AppMessage.NotFound }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> GetCompanyCategory()
        {
            try
            {
                var categoryData = await globalMasterService.GetCompanyCategoryMaster();

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = categoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> getCompanyWebsitePalette()
        {
            try
            {
                var categoryData = await globalMasterService.getCompanyWebsitePalette();

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = categoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetCompanySubCategory(string CategoryId)
        {
            try
            {
                var subCategoryData = await globalMasterService.GetCompanySubCategoryMaster(CategoryId);

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = subCategoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetAllCompanySubCategory()
        {
            try
            {
                var subCategoryData = await globalMasterService.GetCompanySubCategoryMaster();

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = subCategoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetFilterCompanyData(string CategoryId, string SubCategoryId, string DistrictId)
        {
            try
            {
                var Data = await globalMasterService.GetFilterCompanyData(CategoryId, SubCategoryId, DistrictId);

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = Data.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetCalendarCategory()
        {
            try
            {
                var categoryData = await globalMasterService.GetCalendarCategoryMaster();

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = categoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetCalendarCommonCategory()
        {
            try
            {
                var categoryData = await globalMasterService.GetCalendarCommonCategoryMaster();

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = categoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetCalendarSubCategory(string CalendarCategoryId)
        {
            try
            {
                var subCategoryData = await globalMasterService.GetCalendarSubCategoryMaster(CalendarCategoryId);

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = subCategoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        public async Task<ActionResult> GetAllCalendarSubCategory()
        {
            try
            {
                var subCategoryData = await globalMasterService.GetCalendarSubCategoryMaster();

                return Json(new AddUpdateDelete() { Status = true, Message = AppMessage.Success, Data = subCategoryData.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new AddUpdateDelete() { Status = false, Message = ex.ToString() }, JsonRequestBehavior.AllowGet);
            }

        }

        [HttpGet]
        public async Task<ActionResult> MarkPresent(string EventId)
        {
            if (User.Identity.IsAuthenticated)
            {
                var result = await publicUserService.MarkPresent(EventId, UserIdentity.UserName);
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.Please_login_to_mark_your_attendance }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public async Task<ActionResult> MarkPresentByCompany(string TransactionId, string EventId)
        {
            if (User.Identity.IsAuthenticated)
            {
                var result = await publicUserService.MarkPresentByCompany(TransactionId, EventId);
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(new AddUpdateDelete() { Status = false, Message = Resource.Please_login_to_mark_your_attendance }, JsonRequestBehavior.AllowGet);
            }
        }

        #endregion
    }
}