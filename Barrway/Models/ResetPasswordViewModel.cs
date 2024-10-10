using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace Barrway.Models
{
    public class ResetPasswordViewModel
    {
        [Required]
        public string token { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "Confirm_password_is_required")] 
        [Compare("newpassword", ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "Confirm_Password_did_to_matched")]
        public string confirmpassword { get; set; }
       
        [Required(ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "Password_is_required")]
        //[MinLength(8, ErrorMessage = "Password length should be greater than 8 characters")]
        [MaxLength(16, ErrorMessageResourceType = typeof(Barrway.Resources.Resource), ErrorMessageResourceName = "Password_length_should_be_less_than_16_characters")]
        //[RegularExpression("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[!@#$%^&*()_+\\-=\\[\\]{};:\"\\|,.<>\\/?]).+$", ErrorMessage = "Create a strong password.")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d@_\-!]{8,}$",   ErrorMessageResourceType =typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Password_must_be_at_least_8_characters_long_contain_both_letters_and_numbers_and_can_include_special_characters")]
        public string newpassword { get; set; }
    }


    public class PhoneResetPasswordViewModel
    {
       

        [Required(ErrorMessageResourceType =typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Confirm_password_is_required")]
        [Compare("newpassword", ErrorMessageResourceType =typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Confirm_Password_did_to_matched")]
        public string confirmpassword { get; set; }

        [Required( ErrorMessageResourceType = typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Password_is_required")]
        [MinLength(8,ErrorMessageResourceType = typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Password_length_should_be_greater_than_8_characters")]
        [MaxLength(16, ErrorMessageResourceType = typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Password_length_should_be_less_than_16_characters")]
        [RegularExpression("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[!@#$%^&*()_+\\-=\\[\\]{};:\"\\|,.<>\\/?]).+$", ErrorMessageResourceType = typeof(Barrway.Resources.Resource),ErrorMessageResourceName = "Create_a_strong_password")] 
        public string newpassword { get; set; }
    }
}