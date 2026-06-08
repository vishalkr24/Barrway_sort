using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Barrway.DTO.AuthViewModel
{
    public class PhoenSignUpViewModel
    {
        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "User_name_is_required")]
        [MaxLength(20, ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "User_name_max_length_20_characters")]
        //[RegularExpression("^[a-zA-Z][a-zA-Z0-9_@-]*$", ErrorMessage = "Username must start with a letter and can only contain letters, numbers, and the characters '_', '@', and '-'.")]
        [RegularExpression("^[a-zA-Z0-9]+$", ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "The_Username_field_can_only_contain_alphabets_and_numbers")]
        public string USER_NAME { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "First_name_is_required")]
        [RegularExpression(@"^[^\d!@#$%^&*()_+=[\]{};:'""|,.<>/?\\]+$", ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "First_name_must_only_contain_letters")]
        [MaxLength(30, ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "First_name_max_length_characters")]
        public string FIRST_NAME { get; set; }

        [RegularExpression(@"^[^\d!@#$%^&*()_+=[\]{};:'""|,.<>/?\\]+$", ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Last_name_must_only_contain_letters")]
        [MaxLength(30, ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Last_name_max_length_characters")]
        public string LAST_NAME { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Phone_is_required")]
        
        public string USER_PHONE { get; set; }
        public string Country_Code { get; set; }
        public string Country_Origin_Code { get; set; }


        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Password_is_required")]
        //[MinLength(8, ErrorMessage = "Password length should be greater than 8 characters")]
        [MaxLength(16, ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Password_length_should_be_less_than_characters")]
        //[RegularExpression("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[!@#$%^&*()_+\\-=\\[\\]{};:\"\\|,.<>\\/?]).+$", ErrorMessage = "Create a strong password.")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d@_\-!]{8,}$", ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Password_must_be_at_least_characters_long_contain_both_letters_and_numbers_and_can_include_special_characters")]
        public string USER_PASSWORD { get; set; }



        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Confirm_your_password_characters")]
        [MinLength(8, ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Password_length_should_be_greater_than_ characters")]
        [MaxLength(16, ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Password_length_should_be_less_than_characters")]
        [Compare("USER_PASSWORD", ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Confirm_password_does_not_match")]

        public string USER_CONFIRM_PASSWORD { get; set; }

        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_check_our_terms_conditions")]
        public bool TERMS_ACCEPTED { get; set; }


        public bool IS_EXTERNAL_SIGNUP { get; set; } = false;
        public string ReturnUrl { get; set; }
    }


    public class PhoneOtp
    {
       
        [Required(ErrorMessageResourceType = typeof(Barrway.DTO.Resources.Resource), ErrorMessageResourceName = "Please_enter_OTP")]        
        public string OTP { get; set; }
    }
}
