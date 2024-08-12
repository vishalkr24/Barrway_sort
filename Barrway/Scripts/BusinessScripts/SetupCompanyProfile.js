$(document).ready(function () {
    $("#COMPANY_SUB_CATEGORY_ID").attr("disabled", true);
    //setCompanyCategory();

    $("#company-creation-form").submit(function (evt) {
        evt.preventDefault();

        let companyNameEnglish = $("#COMPANY_NAME_ENGLISH").val();
        let companyNameChinese = $("#COMPANY_NAME_CHINESE").val();

        if (companyNameEnglish == "" || companyNameEnglish == null) {
            $("#COMPANY_NAME_ENGLISH_ERROR").text("Company name in english is required!");
            return;
        }

        $.ajax({
            url: "/BusinessAdmin/SaveCompanyProfileDetails",
            type: "POST",
            data: {
                model: {
                    COMPANY_NAME_ENGLISH: companyNameEnglish,
                    COMPANY_NAME_CHINESE: companyNameChinese
                },
                IsNew: $("#is-new-value").val()
            },
            success: function (response) {
                $("#COMPANY_NAME_ENGLISH_ERROR").text("");
                $("#COMPANY_NAME_CHINESE_ERROR").text("");

                if (response.Code >= 1000 && response.Code < 2000) {
                    switch (response.Code) {
                        case 1000:
                            alert(response.Message);
                            break;
                        case 1001:
                            $("#COMPANY_NAME_ENGLISH_ERROR").text(response.Message);
                            break;
                        case 1002:
                            $("#COMPANY_NAME_CHINESE_ERROR").text(response.Message);
                            break;
                        case 1004:
                            swal({
                                icon: "error",
                                title: "Error",
                                text: response.Message
                            }).then((res) => {
                                window.location.reload();
                            });
                            break;
                        default:
                            break;
                    }
                } else if (response.Code >= 2000 && response.Code < 3000) {

                    swal({
                        icon: "info",
                        title: "Info",
                        text: response.Message
                    }).then((res) => {
                        window.location.href = "/BusinessAdmin/SubscriptionPlan";
                    });

                } else if (response.Code >= 3000 && response.Code < 4000) {

                    swal({
                        icon: "success",
                        title: "Congratulations!",
                        text: response.Message
                    }).then((res) => {

                        localStorage.setItem("COMPANY_ID", response.Data);
                        window.location.href = `/BusinessAdmin/SetupCompanyCalendar?CompanyId=${response.Data}&IsPartial=true`;

                    });

                }

            }
        })

    })

    //setCompanyWebsite();
})

//$(document).on("change", "#COMPANY_CATEGORY_ID", function () {
//    BindCompanySubCategory($("#COMPANY_CATEGORY_ID option:selected").val());
//})

//function setCompanyWebsite() {
//    var response = getCompanyWebsite(localStorage.getItem("COMPANY_CODE"));
//    if (response.Data.COMPANY_PROFILE_STATUS == "Y") {
//        $("#companyProfileSkipButton").hide();
//    }
//}