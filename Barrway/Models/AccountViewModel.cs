using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace Barrway.Models
{
    public class ExternalLoginConfirmationViewModel
    {
        [Required]
        [Display(Name = "Email")]
        public string Email { get; set; }
    }

    public class ExternalLoginListViewModel
    {
        public string ReturnUrl { get; set; }
    }

    public class SendCodeViewModel
    {
        public string SelectedProvider { get; set; }
        public ICollection<System.Web.Mvc.SelectListItem> Providers { get; set; }
        public string ReturnUrl { get; set; }
        public bool RememberMe { get; set; }
    }

    public class VerifyCodeViewModel
    {
        [Required]
        public string Provider { get; set; }

        [Required]
        [Display(Name = "Code")]
        public string Code { get; set; }
        public string ReturnUrl { get; set; }

        [Display(Name = "Remember this browser?")]
        public bool RememberBrowser { get; set; }

        public bool RememberMe { get; set; }
    }

    public class ForgotViewModel
    {
        [Required]
        [Display(Name = "Email")]
        public string Email { get; set; }
    }


    public class RegisterViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [StringLength(100, ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "The_password_must_be_at_least_characters_long", MinimumLength = 6)]  

        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "The_password_and_confirmation_password_did_not_matched")]  
        public string ConfirmPassword { get; set; }
    }


    public class ForgotPasswordViewModel
    {
        [EmailAddress]
        public string Email { get; set; }       

    }

    public class ForgotPasswordPhoneViewModel
    {
       
        public string Country_Code { get; set; }
        public string Country_Origin_Code { get; set; }
        [Required(ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "Please_enter_your_mobile_number")]
        public string USER_PHONE { get; set; }

    }



}