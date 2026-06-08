$(document).ready(function () {
    debugger;
    if (getUserRole() == "BUSINESS_USER" || getUserRole() == "GENERAL_USER") {
        setPageStatus();
    } else {
        $("#content-2").show();
        $("#content").hide();
    }

    showNavbarNavigation('dashboardMegaMenu');
    setDashboardData();
});

function setDashboardData() {
    var response = getCompanyDashboardData(localStorage.getItem('COMPANY_CODE'));

    console.log(response);

    if (response.Status) {
        data = response.Data[0];
        $("#lblBookingToday").text(data[2].BookingsToday)
        $("#lblBookingThisWeek").text(data[3].BookingsThisWeek)
        $("#lblNumberOfServiceProvider").text(data[4].ServiceProviders)
        $("#lblNumberOfCalendar").text(data[0].Calendars)
        $("#lblNumberOfServices").text(data[1].Services)
        $(".lblNumberOfAdmin").text(data[5].Admins)
        if (data.length > 6 && data[6] != null) {
            var priceBeforeFee = parseFloat(data[6].ORDER_PRICE);

            $(".valid-till").text(moment(data[6].EXPIRY_DATE).format("YYYY-MM-DD"));
            $(".plan-name-and-price").text(capitalizeFirstLetter(data[6].PLAN_NAME) + " HK$" + (parseFloat(priceBeforeFee).toFixed(2)) + "/month");
            $(".booking-available").text(((parseInt(data[6].ASSIGNED_CALENDARS) == -1) ? "Unlimited" : data[6].AVAILABLE_CALENDARS));

            if (parseInt(data[6].ASSIGNED_CALENDARS) != -1 && parseInt(data[6].AVAILABLE_CALENDARS) == 0)
            {
                $(".booking-available").addClass("text-danger fw-bold")
            }

        }

        if (response.Data[1] != null) {
            var sessionData = response.Data[1];

            let tr = "";

            if (sessionData.length > 0) {
                let len = sessionData.length;

                for (var i = 0; i < len; i++) {
                    if (sessionData[i].ASSIGNED_SESSIONS == "-1") {
                        tr += `<tr>
                                                    <td>${sessionData[i].CALENDAR_NAME}</td>
                                                    <td class=""><span class="">${sessionData[i].SESSIONS_CREATED}/Unlimited</span></td>
                                                </tr>`;
                    } else {

                        let session20perc = (parseInt(sessionData[i].ASSIGNED_SESSIONS) * 20) / 100;

                        if (parseInt(sessionData[i].ASSIGNED_SESSIONS) - parseInt(session20perc) <= parseInt(sessionData[i].SESSIONS_CREATED)) {
                            tr += `<tr>
                                                    <td>${sessionData[i].CALENDAR_NAME}</td>
                                                    <td class=""><span class="warning">${sessionData[i].SESSIONS_CREATED}/${sessionData[i].ASSIGNED_SESSIONS}</span></td>
                                                </tr>`;
                        } else {
                            tr += `<tr>
                                                    <td>${sessionData[i].CALENDAR_NAME}</td>
                                                    <td class=""><span class="">${sessionData[i].SESSIONS_CREATED}/${sessionData[i].ASSIGNED_SESSIONS}</span></td>
                                                </tr>`;
                        }
                    }


                }

            } else {
                tr = `<tr rowspan="2">
                                                    <td>No Calendars Created Yet</td>
                                                </tr>`;
            }

            $("#subs-det-table tbody").append(tr);
        } else {
            let tr = `<tr rowspan="2">
                                                    <td>No Calendars Created Yet</td>
                                                </tr>`;
            $("#subs-det-table tbody").append(tr);
        }

    }

}

function capitalizeFirstLetter(string) {
    string = string.toLowerCase();
    return string.charAt(0).toUpperCase() + string.slice(1);
}

function setPageStatus() {
    

    var response = getCompanyWebsite(localStorage.getItem("COMPANY_CODE"));

    if (response.Data == null) {
        $("#content-2").hide();
        $("#content").show();
        return;
    }

    if (response.Data.CURRENT_STEP == "COMPLETED") {
        $("#content-2").show();
        $("#content").hide();
    } else {

        if (response.Data.CURRENT_STEP == "COMPANY WEBSITE") {
            $("#ScheduleSetupBtn").empty();
            $("#ScheduleSetupBtn").append(`<a href="javascript:void(0)" class="activated">Done </a>`);
        }

        if (response.Data.COMPANY_PROFILE_STATUS == "Y") {
            $("#CompanyProfileSetupBtn").empty();
            $("#CompanyProfileSetupBtn").append(`<a href="/BusinessAdmin/CompanyMaster" class="activated">View > </a>`);
            /*$("#CompanyProfileSetupBtn").attr("onclick", "");*/
        }

        if (response.Data.COMPANY_CALENDAR_STATUS == "Y") {
            /*$("#CalendarSetupBtn a").text("Done");*/
            debugger;
            $("#CalendarSetupBtn").empty();
            if (localStorage.getItem("CALENDAR_TYPE") == null || localStorage.getItem("CALENDAR_TYPE") == "" || localStorage.getItem("CALENDAR_TYPE") == "null") {
                $("#CalendarSetupBtn").append(`<a href="/BusinessAdmin/SetupCalendarEvent?CompanyId=${localStorage.getItem("COMPANY_ID")}&CalendarCode=${localStorage.getItem("CALENDAR_CODE")}&Step=2" class="purple">Finish setup > </a>`);
            } else {
                $("#CalendarSetupBtn").append(`<a href="/BusinessAdmin/CalendarMaster" class="activated">View > </a>`);
            }
            

        }

        $("#content-2").hide();
        $("#content").show();
    }
}

function setCalendarData() {
    var data = GetCompanyCalendars(localStorage.getItem("COMPANY_ID"));

    if (data.Status) {

        var calendarData = data.Data;

        for (var i = 0; i < calendarData.length; i++) {

        }

    }

}