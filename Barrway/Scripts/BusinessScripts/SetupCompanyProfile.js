$(document).ready(function () {
    $("#COMPANY_SUB_CATEGORY_ID").attr("disabled", true);
    //setCompanyCategory();
    
    setCompanyWebsite();
})

//$(document).on("change", "#COMPANY_CATEGORY_ID", function () {
//    BindCompanySubCategory($("#COMPANY_CATEGORY_ID option:selected").val());
//})

function setCompanyWebsite() {
    var response = getCompanyWebsite(localStorage.getItem("COMPANY_CODE"));
    if (response.Data.COMPANY_PROFILE_STATUS == "Y") {
        $("#companyProfileSkipButton").hide();
    }
}