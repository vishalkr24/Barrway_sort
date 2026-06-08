using Barrway.DTO.CustomValidations;
using FormGeneratorDTOs.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace Barrway.DTO.BusinessModels
{
    public class BusinessCompanyViewModel
    {
        public string Id { get; set; }

        public string CREATED_USER_ID { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Invalid_Company_Code")]
        public string COMPANY_CODE { get; set; } = String.Empty;

        public string COMPANY_LOGO_NAME { get; set; }

        [ValidImageFile(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_an_image")]
        public HttpPostedFileBase COMPANY_LOGO_PATH { get; set; }
        public string COMPANY_BANNER_NAME { get; set; }

        [ValidImageFile(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_an_image")]
        public HttpPostedFileBase COMPANY_BANNER_PATH { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_an_image")]
        public string COMPANY_NAME_ENGLISH { get; set; } = String.Empty;

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Company_name_in_chinese_is_required")]
        public string COMPANY_NAME_CHINESE { get; set; } = String.Empty;

        public string COMPANY_PHONE { get; set; } = String.Empty;
        public string COMPANY_EMAIL { get; set; } = String.Empty;
        
        [Required(ErrorMessage = "Company address is required.")]
        public string COMPANY_ADDRESS { get; set; } = String.Empty;
        public string WECHAT_URL { get; set; } = String.Empty;
        public string IS_DEFAULT { get; set; } = String.Empty;
        public string FACEBOOK_URL { get; set; } = String.Empty;
        public string TWITTER_URL { get; set; } = String.Empty;
        public string INSTAGRAM_URL { get; set; } = String.Empty;
        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Page_url_is_required")]
        public string PAGE_URL { get; set; } = String.Empty;
        public string Latitude { get; set; } = String.Empty;
        public string Longitude { get; set; } = String.Empty;
        public string TAGS { get; set; } = String.Empty;
        public string IS_SEARCHABLE_IN_MARKETPLACE { get; set; }

        [AllowHtml]
        public string COMPANY_SERVICE { get; set; } = String.Empty;
        public string COMPANY_DESCRIPTION { get; set; } = String.Empty;
        public float TOTAL_WEBSITE_VISITS { get; set; } = 0;

        //[ValidDropdownValue(ErrorMessage = "Please select your company category")]
        //public string COMPANY_CATEGORY_ID { get; set; } = String.Empty;

        //[ValidDropdownValue(ErrorMessage = "Please select your sub category")]
        //public string COMPANY_SUB_CATEGORY_ID { get; set; } = String.Empty;

        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_country")]
        public string COUNTRY_ID { get; set; } = String.Empty;

        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_city")]
        public string CITY_ID { get; set; } = String.Empty;

        [ValidDropdownValue(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_select_your_district")]
        public string DISTRICT_ID { get; set; } = String.Empty;

        [Required(ErrorMessage = "Postal Code is required.")]
        public string COMPANY_POSTAL_CODE { get; set; }

        public string TEMPLATE_ID { get; set; }
        public string PALETTE_ID { get; set; }

        public CompanyPhotoAlbumViewModel photoAlbumForm { get; set; }

        public List<CompanyPhotoAlbumModel> photoAlbumList { get; set; }
        public List<CompanyPackages> CompanyPackage { get; set; }

        public string CURRENT_STEP { get; set; }
        public string COMPANY_PROFILE_STATUS { get; set; }
        public string COMPANY_CALENDAR_STATUS { get; set; }

    }

    public class CompanyPackages
    {
        public string Id { get; set; }
        public string CALENDAR_CODE { get; set; }
        public string CALENDAR_NAME { get; set; }
        public string COMPANY_CODE { get; set; }
        public string PACKAGE_NAME { get; set; }
        public string PACKAGE_PRICE { get; set; }
        public string PRICE_PER_SLOT { get; set; }
        public string PACKAGE_COIN { get; set; }
        public string PACKAGE_SEQUENCE { get; set; }
        public string PACKAGE_DESCRIPTION { get; set; }
        public string IS_ACTIVE { get; set; }
        public string CREDIT_EXPIRE_DATE { get; set; }
        public string VALIDITY_IN_MONTHS { get; set; }

    }

}
