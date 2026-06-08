function getCompanyCategory() {
    var data;
    $.ajax({
        url: "/Public/GetCompanyCategory/",
        type: "GET",
        async: false,
        success: function (response) {

            data = response;
        },
        error: function (errorResponse) {

            data = null;
        }
    })
    return data;
}

function getServiceProviderData(companyCode, calendarCode) {
    var data;
    $.ajax({
        url: "/Calendar/GetServiceProviderMasterList/",
        async: false,
        type: "POST",
        data: {
            data: {},
            companyCode: companyCode,
            calendarCode: calendarCode
        },
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    });
    return data;
}

function getServiceProviderDataByCalendar(companyCode, calendarCode) {
    var data;
    $.ajax({
        url: "/Calendar/GetServiceProviderMasterList/",
        async: false,
        type: "POST",
        data: {
            data: {
                filters: [{
                    field: "CALENDAR_CODE",
                    type: "=",
                    value: calendarCode
                }]
            },
            companyCode: companyCode
        },
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    });
    return data;
}

function getCompanyWebsitePalette() {
    var data;
    $.ajax({
        url: "/Public/getCompanyWebsitePalette/",
        type: "GET",
        async: false,
        success: function (response) {

            data = response;
        },
        error: function (errorResponse) {

            data = null;
        }
    })
    return data;
}

function getUserRole() {
    var role = "";
    $.ajax({
        url: "/public/GetRole",
        type: "get",
        async: false,
        success: function (response) {
            role = response;
        }
    })
    return role;
}

function getLoggedSingleUser() {
    var user = null;
    $.ajax({
        url: "/Useradmin/GetSingleUserByUserId",
        type: "POST",
        async: false,
        success: function (response) {
            user = response;
        }
    })
    return user;
}

function getCompanyCalendarPackages(companyCode) {
    var data;
    $.ajax({
        url: "/Marketplace/GetCompanyCalendarPackages/",
        type: "GET",
        data: {
            CompanyCode: companyCode
        },
        async: false,
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {

            data = null;
        }
    })
    return data;
}

function getCompanySubCategory(categoryId) {
    var data;
    $.ajax({
        url: "/Public/GetCompanySubCategory/",
        type: "GET",
        data: {
            CategoryId: categoryId
        },
        async: false,
        success: function (response) {

            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function GetAllCompanySubCategory() {
    var data;
    $.ajax({
        url: "/Public/GetAllCompanySubCategory/",
        type: "GET",
        async: false,
        success: function (response) {

            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function getCalendarCategory() {
    var data;
    $.ajax({
        url: "/Public/GetCalendarCategory/",
        type: "GET",
        async: false,
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {

            data = null;
        }
    })
    return data;
}

function getCalendarCommonCategory() {
    var data;
    $.ajax({
        url: "/Public/GetCalendarCommonCategory/",
        type: "GET",
        async: false,
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {

            data = null;
        }
    })
    return data;
}

function getCalendarSubCategory(categoryId) {
    var data;
    $.ajax({
        url: "/Public/GetCalendarSubCategory/",
        type: "GET",
        data: {
            CalendarCategoryId: categoryId
        },
        async: false,
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function getAllCalendarSubCategory() {
    var data;
    $.ajax({
        url: "/Public/GetAllCalendarSubCategory/",
        type: "GET",
        async: false,
        success: function (response) {

            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function GetFilterCompanyData(categoryId, subCategoryId, districtId) {

    var data;
    $.ajax({
        url: "/Public/GetFilterCompanyData/",
        async: false,
        type: "GET",
        data: {
            CategoryId: categoryId,
            SubCategoryId: subCategoryId,
            DistrictId: districtId
        },
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;

}

function GetAllCalandersBycategory(categoryId, subCategoryId) {
    var data;
    $.ajax({
        url: "/Public/GetAllCalenderByCategory/",
        async: false,
        type: "GET",
        data: {
            CategoryId: categoryId,
            SubCategoryId: subCategoryId           
        },
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;

}





function getCountryMaster() {
    var data;
    $.ajax({
        url: "/Public/GetCountryMaster/",
        async: false,
        type: "GET",
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function getCityMaster(countryId) {

    var data;
    $.ajax({
        url: "/Public/GetCityMaster/",
        type: "GET",
        data: {
            CountryId: countryId
        },
        success: function (response) {
            data = response;
        },
        async: false,
        error: function (errorResponse) {
            data = null;

        }
    })
    return data;
}

function getDistrictMaster(cityId) {
    var data;
    $.ajax({
        url: "/Public/GetDistrictMaster/",
        type: "GET",
        data: {
            CityId: cityId
        },
        async: false,
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function getDistrictMaster() {
    var data;

    $.ajax({
        url: "/Public/GetAllDistrictMaster/",
        type: "GET",
        async: false,
        success: function (response) {
            data = response;
            console.log(response);
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}

function viewMarketplaceCompanyDetails(companyCode, calendarId) {
    window.location.replace("/Marketplace/CompanyDetail?CompanyCode=" + companyCode + "&CalendarId=" + calendarId);
}

function viewMarketplaceCompanyCalendar(companyCode, calendarCode) {
   /* window.location.replace("/Marketplace/CompanySchedule?CompanyCode=" + companyCode + "&CalendarCode=" + calendarCode);*/
    window.location.replace("/company/calander/" + companyCode + "/" + calendarCode);
}

function GetAllSubscriptionPlansForBusiness() {
    var data;
    $.ajax({
        url: "/BusinessAdmin/GetAllSubscriptionPlansForBusiness/",
        async: false,
        type: "GET",
        success: function (response) {
            data = response;
        },
        error: function (errorResponse) {
            data = null;
        }
    })
    return data;
}


//function CoptoClipboard(inputId) {
//    // Get the text field
//    var copyText = document.getElementById(inputId);
//    var baseUrl = $(".baseUrl").html();
//    // Select the text field
//    copyText.select();
//    copyText.setSelectionRange(0, 99999); // For mobile devices
//    // Copy the text inside the text field
//    navigator.clipboard.writeText(baseUrl+copyText.value);

//}


function CoptoClipboard(inputId) {
    var copyText = document.getElementById(inputId);
    var baseUrl = $(".baseUrl").html();
    var text = baseUrl + copyText.value;

    // Check if the Clipboard API is available
    if (navigator.clipboard) {
        navigator.clipboard.writeText(text).then(function () {
            console.log('Text copied to clipboard successfully!');
        }).catch(function (err) {
            console.error('Could not copy text: ', err);
        });
    } else {
        // Fallback for older browsers
        const textArea = document.createElement('textarea');
        textArea.value = text;
        // Avoid scrolling to bottom
        textArea.style.top = '0';
        textArea.style.left = '0';
        textArea.style.position = 'fixed';
        document.body.appendChild(textArea);
        textArea.focus();
        textArea.select();
        try {
            const successful = document.execCommand('copy');
            const msg = successful ? 'successful' : 'unsuccessful';
            console.log('Fallback: Copying text command was ' + msg);
        } catch (err) {
            console.error('Fallback: Oops, unable to copy', err);
        }
        document.body.removeChild(textArea);
    }
}