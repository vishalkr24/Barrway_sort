var plans = null;
var currentPlanData = null;

$(document).ready(function () {
    showNavbarNavigation('subscriptionsMegaMenu');
    currentPlanData = GetUserActiveSubscriptionPlan();

    if (currentPlanData.Data == null) {
        showSubscriptionPlansSections();
    } else {
        showSubscriptionDashboardSection();
    }

    $("input[name=CARD_NUMBER]").each(function (index, element) {

        element.addEventListener("keydown", function (event) {
            debugger;
            var $ele = $(this);
            var key = event.key;

            if ($ele.val().length >= 4) {
                if (key === "Backspace" || key === "Delete") {
                    return true;
                } else {
                    event.preventDefault();
                    return false;
                }
            } else {
                return true;
            }

        })

        element.addEventListener("keyup", function (event) {
            var $ele = $(this);
            var ele_id = parseInt($ele.attr("id").split("-")[1]);

            if ($ele.val().length >= 4) {
                if (ele_id < 4) {
                    $("#CARD_NUMBER-" + (ele_id + 1)).focus();
                } else {
                    $("#CARD_EXPIRY_DATE").focus();
                }

            }

        })

    });

    document.getElementById("card-details-form").addEventListener("submit", function (event) {

        if (!this.checkValidity()) {

            event.preventDefault();

            alert("Please fill out the card details correctly.");

            this.reportValidity();
        } else {

            var formData = {};
            var elements = this.elements; // Get all form elements

            for (var i = 0; i < elements.length; i++) {
                var element = elements[i];

                // Ignore elements without a name or those that shouldn't be submitted (like buttons)
                if (element.id && element.type !== "submit" && element.type !== "button") {
                    formData[element.id] = element.value;
                }
            }

            if (!(formData["CARD_NUMBER-1"].length == 4 && formData["CARD_NUMBER-2"].length == 4 && formData["CARD_NUMBER-3"].length == 4 && formData["CARD_NUMBER-4"].length == 4)) {
                alert("Enter a valid card number");
            }

            if (!(formData["CARD_CVV"].length == 3)) {
                alert("Enter a valid cvv");
            }

            $.ajax({
                url: "/BusinessAdmin/UpdatePaymentDetails",
                type: "POST",
                data: {
                    COMPANY_CODE: localStorage.getItem("COMPANY_CODE"),
                    CARD_EXPIRY_DATE: formData["CARD_EXPIRY_DATE"],
                    CARD_CVV: formData["CARD_CVV"],
                    CARD_NUMBER: formData["CARD_NUMBER-1"] + formData["CARD_NUMBER-2"] + formData["CARD_NUMBER-3"] + formData["CARD_NUMBER-4"],
                    CARD_TYPE: formData["CARD_TYPE"]
                },
                success: function (response) {
                    if (response.Status) {
                        setSubscriptionDashboardData();
                        closePaymentMethodModal();
                        swal({
                            icon: "success",
                            title: "Card Saved",
                            text: "Your card details have been saved successfully!"
                        })
                    } else {

                        if (response.Message.includes(",")) {

                            var errlst = response.Message.split(",")
                            var errMsg = "";

                            for (let i = 0; i < errlst.length; i++) {
                                errMsg += `${i + 1}.) ${errlst[i]}\n`;
                            }

                            swal({
                                icon: "info",
                                title: "Warning",
                                text: `${errMsg}`
                            });

                        } else {

                            swal({
                                icon: "info",
                                title: "Warning",
                                text: response.Message
                            });

                        }

                    }
                },
                error: function (error) {

                }
            });

            console.log("Form is valid!");
        }
    });

});

function validateCardNumberLength(ele, event) {

    var $ele = $(ele);
    var key = ele.key;

    if ($ele.val().length >= 4) {
        if (key === "Backspace" || key === "Delete") {
            return true;
        } else {
            return false;
        }
    } else {
        return true;
    }


}

function setSubscriptionPlans() {
    var data = GetAllSubscriptionPlansForBusiness();

    var colorTheme = ["purple", "turquois", "salmon"];

    $("#divSubscriptionPlans").empty();

    if (data.Status) {
        plans = data.Data;

        if (currentPlanData.Data != null) {

            var currentPlan = currentPlanData.Data;

            var colorCounter = 0;
            for (var i = 0; i < plans.length; i++) {

                colorCounter++;
                if (colorCounter > 2)
                    colorCounter = 0;

                /*generateSubscriptionHTML(plans[i], colorTheme[colorCounter], currentPlan, (plans[i].Id == currentPlan.PACKAGE_ID))*/
                generateSubscriptionHTML(plans[i], colorTheme[colorCounter], currentPlan)
                //var validityDiv = ``;
                //if (plans[i].SUBSCRIPTION_HAS_VALIDITY == "Y") {
                //    validityDiv = ` <tr>
                //                            <td>Vaid till:</td>
                //                            <td>${SUBSCRIPTION_PLAN_VALIDITY}</td>
                //                        </tr>`;
                //}

                //var div = "";

                //if (plans[i].Id == currentPlan.PACKAGE_ID) {
                //    div = `<div class="pricing-custome basic">
                //                <div class="pricing-custome-inner">
                //                    <div class="pricing-body">
                //                        <h3>Your current plan</h3>
                //                        <h2>${plans[i].PLAN_NAME}</h2>
                //                        <p><span class="extra-larg salmon-color">$${plans[i].YEARA_PRICE}</span> <span class="sm">paid yearly</span></p>
                //                        <p>HK$ ${parseFloat(plans[i].PLAN_PRICE)}/ month</p>
                //                        <div class="price-btn"><button class="payment" onclick="window.location.href = '/BusinessAdmin/PaymentHistory'">Payment history</button></div>
                //<div class="price-list-detail">
                //    <ul>
                //        <li><b>${plans[i].NUM_OF_AVAIL_CLR}</b></li>
                //        <li>Calendar</li>
                //        <li><b>${plans[i].VALID_SESSIONS}</b></li>
                //        <li>Sessions/month/calendar</li>
                //        <li><b>${plans[i].VALID_BOOKING_SESSION}</b></li>
                //        <li>Bookings/session/calendar</li>
                //        <li><b>Unlimited</b></li>
                //        <li>Company admin</li>
                //        <li><b>1</b></li>
                //        <li>Company website</li>
                //        <li><b>Stripe</b></li>
                //        <li>Payment gateway</li>
                //        <li><b>${plans[i].PAYMENT_TRAN_FEE}%</b></li>
                //        <li>Payment transaction fee</li>
                //    </ul>
                //</div>
                //                    </div>
                //                </div>
                //            </div>`;
                //} else {
                //    div = `<div class="pricing-custome">
                //                <div class="pricing-custome-inner">
                //                    <div class="heder-price ${colorTheme[colorCounter]}"></div>
                //                    <div class="pricing-body">
                //                        <div class="empty-space"></div>
                //                        <h2>${plans[i].PLAN_NAME}</h2>
                //                        <div style="${((plans[i].PLAN_PRICE == -1 || plans[i].YEARA_PRICE == -1)) ? `display:block; height: 100px;` : `display:none;`}"></div>
                //                        <div style="${((plans[i].PLAN_PRICE == -1 || plans[i].YEARA_PRICE == -1)) ? `display:none;` : `display:block;`}">
                //                            <p><span class="extra-larg turquois-color">$${plans[i].YEARA_PRICE}</span> <span class="sm">paid yearly</span></p>
                //                            <p>HK$ ${parseFloat(plans[i].PLAN_PRICE)}/ month</p>
                //                        </div>

                //                        ${((plans[i].IS_FREE_PLAN == "Y") ? `<div class="price-btn" style="height: 70px;"></div>` : `<div class="price-btn"><button class="payment" onclick='buyPackage(${plans[i].Id}, false)'>Upgrade</button></div>` )}
                //                        <div class="price-list-detail">
                //                            <ul>
                //                                <li><b>${plans[i].NUM_OF_AVAIL_CLR}</b></li>
                //                                <li>Calendar</li>
                //                                <li><b>${plans[i].VALID_SESSIONS}</b></li>
                //                                <li>Sessions/month/calendar</li>
                //                                <li><b>${plans[i].VALID_BOOKING_SESSION}</b></li>
                //                                <li>Bookings/session/calendar</li>
                //                                <li><b>Unlimited</b></li>
                //                                <li>Company admin</li>
                //                                <li><b>1</b></li>
                //                                <li>Company website</li>
                //                                <li><b>Stripe</b></li>
                //                                <li>Payment gateway</li>
                //                                <li><b>${plans[i].PAYMENT_TRAN_FEE}%</b></li>
                //                                <li>Payment transaction fee</li>
                //                            </ul>
                //                        </div>
                //                    </div>
                //                </div>
                //            </div>`;
                //}

                /*$("#divSubscriptionPlans").append(div);*/
            }

        } else {

            var colorCounter = 0;
            for (var i = 0; i < plans.length; i++) {
                colorCounter++;
                if (colorCounter > 2)
                    colorCounter = 0;

                generateSubscriptionHTML(plans[i], colorTheme[colorCounter], null);
            }
        }
    }
}

function setSubscriptionDashboardData() {
    var dashboardData = GetSubscriptionDashboardData(localStorage.getItem("COMPANY_ID"));

    if (dashboardData != null) {
        if (dashboardData.Status && dashboardData.Data != null) {

            $("#lblCompanyAddress").text(dashboardData.Data.COMPANY_ADDRESS);

            if (dashboardData.Data.CARD_EXPIRY_DATE != null) {
                $("#lblCardExpiryDate").text(moment(dashboardData.Data.CARD_EXPIRY_DATE, "MM/YYYY").format("YYYY/MM"));
            }
            
            if (dashboardData.Data.CARD_TYPE != null && dashboardData.Data.CARD_NUMBER != null) {
                $("#lblPaymentMethodAbbr").text(dashboardData.Data.CARD_TYPE + " " + dashboardData.Data.CARD_NUMBER);
                $("#changePaymentbtn").text("Change");
            } else {
                $("#crd-wraper").hide();
                $("#changePaymentbtn").text("Add Payment Details");
            }

        }
    }

    if (localStorage.getItem("COMPANY_ROLE") == "SUPERUSER") {

    } else {
        $(".subCard-superuser-action").empty();
    }

    $("#lblCompanyName").text(localStorage.getItem("COMPANY_NAME_ENGLISH"));

    $("#lblPlanName").text(currentPlanData.Data.PLAN_NAME + " plan");
    $("#lblSubscriptionExiryDate").text(moment(currentPlanData.Data.EXPIRY_DATE).format("YYYY-MM-DD"));
    let ele = ((currentPlanData.Data.IS_MONTHLY == "Y") ? parseFloat(currentPlanData.Data.ORIGINAL_MONTHLY_PRICE).toFixed(2) + "/ month" : parseFloat(currentPlanData.Data.ORIGINAL_YEARA_PRICE * 12).toFixed(2) + "/ year");
    $("#lblSubscriptionYearlyPrice").text(ele);

    bindPaymentHistoryTabulator();

}

function changePaymentMethod() {

    if (localStorage.getItem("COMPANY_ROLE") == "ADMIN") {
        return;
    }

    $.ajax({
        url: "/BusinessAdmin/GetCompanyPaymentMethod",
        method: "POST",
        data: {
            CompanyId: localStorage.getItem("COMPANY_ID")
        },
        success: function (response) {

            if (response.Status) {
                response = response.Data;
            }

            $("#CARD_EXPIRY_DATE").val(response.Expiry_Date);

            $("#CARD_CVV").val(response.Card_Cvv);

            $("#CARD_TYPE").val(response.Card_Type);

            if (response.Card_Number != null && response.Card_Number.length == 16) {
                $("#CARD_NUMBER-1").val(response.Card_Number.substring(0, 4));
                $("#CARD_NUMBER-2").val(response.Card_Number.substring(4, 8));
                $("#CARD_NUMBER-3").val(response.Card_Number.substring(8, 12));
                $("#CARD_NUMBER-4").val(response.Card_Number.substring(12, 16));
            }

            $("#PaymentMethodModal").modal("show");
        }
    })

}

function closePaymentMethodModal() {
    $("#PaymentMethodModal").modal("hide");
}


function bindPaymentHistoryTabulator() {

    let startDate = $("#pay-his-start-date").val();
    let endDate = $("#pay-his-end-date").val();

    var companyId = localStorage.getItem("COMPANY_ID")
    var PaymentHistoryMasterList = function () {
        var columns = [
            {
                title: 'Action', field: 'ACTION', formatter: function (cell, formatter) {
                    return `<a href='#' class="btn btn-card-purple text-light" style="border-radius:300px;">PDF</a>`;
                }, headerSort: false
            },
            { title: 'Order Id', field: 'ORDER_ID', headerFilter: "input" },
            { title: 'Plan Name', field: 'PLAN_NAME', headerFilter: "input" },
            { title: 'Description', field: 'PAYMENT_DESCRIPTION', headerFilter: "input" },
            { title: 'Method', field: 'PAYMENT_METHOD', headerFilter: "input" },
            {
                title: 'Payment', field: 'HKD', headerFilter: "input", formatter: function (cell, formatter) {
                    return parseFloat(cell.getData().HKD).toFixed(2);
                }
            },
            {
                title: 'Paid Date', field: 'PAYMENT_DATE', headerFilter: "input", formatter: function (cell, formatter) {
                    return moment(cell.getData().created_at).format("DD-MM-YYYY HH:mm:ss")
                }
            },
            {
                title: 'Status', field: 'PAYMENT_STATUS', headerFilter: "input", formatter: function (cell, formatter) {
                    return (cell.getData().PAYMENT_STATUS == "complete") ? "<label style='padding: 2px 4px; border-radius: 4px; font-size: 13px; color:white; background: green;'>Success</label>" : (cell.getData().PAYMENT_STATUS == "open") ? "<label style='padding: 2px 4px; border-radius: 4px; font-size: 13px; color:white; background: crimson;'>Incomplete</label>" : "<label style='padding: 2px 4px; border-radius: 4px; font-size: 13px; color:white; background: orange;'>Pending</label>";
                }
            }
        ];

        setTimeout(function () {
            var options = {
                placeholder: "No Data.",
                tooltips: function (cell) {
                    return cell.getValue();
                },
                height: "530px",
                layout: "fitColumns",
                responsiveLayout: false,
                initialSort: [
                    { column: "created_at", dir: "desc" }
                ],
                persistenceID: "persisrecords",
                persistenceMode: true,
                persistentLayout: true,
                persistence: {
                    sort: false, //persist column sorting
                    filter: false, //persist filter sorting
                    columns: false, //persist columns
                },
                persistenceWriterFunc: function (id, type, data) {
                    localStorage.setItem(id + "-" + type, JSON.stringify(data));
                },
                persistenceReaderFunc: function (id, type) {
                    //id - tables persistence id
                    //type - type of data being persisted ("sort", "filter", "group", "page" or "columns")
                    var data = localStorage.getItem(id + "-" + type);
                    var dataParse = JSON.parse(data);
                    if (!DataService.isEmpty(data) && type == "columns") {
                        _.each(headers, function (item) {
                            var exists = _.findWhere(dataParse, {
                                field: item.field
                            });
                            if (!DataService.isEmpty(exists)) {
                                exists.visible = item.visible;
                            }
                        })
                    }
                    else if (type == "page") {
                        if (!DataService.isEmpty(data) && $scope.paginationSizeFormRecords != 0)
                            dataParse.paginationSize = $scope.paginationSizeFormRecords;
                    }
                    return data ? dataParse : false;
                },
                columns: columns,
                footerElement: "<div style='text-align:left' id='no-of-forms'></div>",
                dataLoaded: function (data) {
                    //data - all data loaded into the table                        
                    var count = 0;
                    if (data.length > 0)
                        count = data[0].total_records;
                    $('#form-records .tabulator-footer #no-of-forms').text("Total: " + count + " Entries");
                },
                /// pagination: "local",              
                ajaxFiltering: true,
                ajaxSorting: true,
                ajaxLoader: true,
                ajaxURL: "/BusinessAdmin/GetCompanyPaymentHistory",
                ajaxConfig: "POST", //ajax HTTP request type
                ajaxContentType: "json",
                ajaxParams: { //ajax parameters
                    StartDate: startDate,
                    EndDate: endDate
                },
                ajaxProgressiveLoad: "scroll",
                ajaxProgressiveLoadScrollMargin: 75,
                ajaxRequesting: function (url, params) {

                    var called = true;
                    if (params.sorters.length == 0) {
                        params.sorters.push({ field: "created_at", dir: "desc" });
                    }
                    //if (called)
                    //$('#form-records').block({ message: '<h4>Getting Form Records...</h4>' });
                    return called; //abort ajax request
                },
                ajaxResponse: function (url, params, response) {
                    //url - the URL of the request
                    //params - the parameters passed with the request
                    //response - the JSON object returned in the body of the response.
                    //$('#form-records').unblock();
                    //$.unblockUI();
                    if (response.data) {
                        return response;
                    }
                    else {
                        return response;
                    }

                },
                paginationSize: 50,

            };
            var tabulator = initTabulator2('form-records', options);
            $('.form-builder-loader').hide();
        }, 150);

    };

    PaymentHistoryMasterList();
}

function showSubscriptionDashboardSection() {

    setSubscriptionDashboardData();

    setTimeout(function () {
        $(".nav-subs-plans-link").hide();

        $("#content").show();
        $("#content-2").hide();
    }, 500);

}

function showSubscriptionPlansSections() {

    $(".nav-subs-plans-link").show();

    $("input[name=Is_Monthly_Check]").on("change", function () {
        if ($("input[name=Is_Monthly_Check]").is(":checked")) {
            $(".slider label[data-check-value=month]").addClass("active");
            $(".slider label[data-check-value=year]").removeClass("active");
            setSubscriptionPlans();
        } else {
            $(".slider label[data-check-value=year]").addClass("active");
            $(".slider label[data-check-value=month]").removeClass("active");
            setSubscriptionPlans();
        }
    })

    $("input[name=Is_Monthly_Check]").trigger("change");

    $("#content-2").show();
    $("#content").hide();
}


// Functions for subscription binding
function generateSubscriptionHTML(planData, color, currentPlan = null) {

    // keys based on plans
    let isFreePlan = (planData.IS_FREE_PLAN == "Y") ? true : false;
    let isUnilimitedPlan = (planData.PLAN_PRICE == -1 || planData.YEARA_PRICE == -1) ? true : false;

    let subscriptionSkeleton = ``;

    // keys based on current plan
    if (currentPlan == null) {
        // User has never got any subscription
        subscriptionSkeleton = `<div class="pricing-custome" data-id="brwy-subs-${planData.Id}">
                                <div class="pricing-custome-inner">
                                    <div class="heder-price ${color}"></div>
                                    <div class="pricing-body">
                                        <div element-id="price-section"></div>
                                        <div element-id="button-section"></div>
                                        <div element-id="package-detail-section"></div>
                                    </div>
                                </div>
                            </div>`;
    } else {

        if (currentPlan.PACKAGE_ID == planData.Id) {
            subscriptionSkeleton = `<div class="pricing-custome basic" data-id="brwy-subs-${planData.Id}">
                                <div class="pricing-custome-inner">
                                    <div class="pricing-body">
                                        <h3>Your current plan</h3>
                                        <div element-id="price-section"></div>
                                        <div element-id="button-section"></div>
                                        <div element-id="package-detail-section"></div>
                                    </div>
                                </div>
                            </div>`;
        } else {
            subscriptionSkeleton = `<div class="pricing-custome" data-id="brwy-subs-${planData.Id}">
                                <div class="pricing-custome-inner">
                                    <div class="heder-price ${color}"></div>
                                    <div class="pricing-body">
                                        <div element-id="price-section"></div>
                                        <div element-id="button-section"></div>
                                        <div element-id="package-detail-section"></div>
                                    </div>
                                </div>
                            </div>`;
        }

    }

    $("#divSubscriptionPlans").append(subscriptionSkeleton);
    generatePriceSection(planData, color, isUnilimitedPlan, currentPlan);
    generateButtonSection(planData, isUnilimitedPlan, isFreePlan, currentPlan);
    generatePackageDetailSection(planData, isUnilimitedPlan, currentPlan);

}


function generatePriceSection(planData, color, isUnilimitedPlan, currentPlan = null) {
    let $ele = $(`div[data-id=brwy-subs-${planData.Id}] .pricing-body [element-id=price-section]`);
    let str = ``;
    let emptySpace = `<div class="empty-space"></div>`;
    let IsMonthly = $("input[name=Is_Monthly_Check]").is(":checked");
    let IsFreePlan = (planData.IS_FREE_PLAN == "Y") ? true : false;

    $ele.empty();

    if (currentPlan != null) {
        if (currentPlan.PACKAGE_ID == planData.Id) {
            emptySpace = ``;
        }
    }

    if (isUnilimitedPlan) {
        str = `${emptySpace}
                <h2>${planData.PLAN_NAME}</h2>
                <div style="height: 95px;"></div>`
    } else {
        if (IsMonthly) {
            str = `${emptySpace}
                <h2>${planData.PLAN_NAME}</h2>
                <div>
                    <p><span class="extra-larg ${color}-color">$${planData.PLAN_PRICE}</span> ${((IsFreePlan) ? `` : `<span class="sm"> paid monthly</span>`)} </p>
                    <p>HK$ ${parseFloat(planData.PLAN_PRICE)}/ month</p>
                </div>`
        } else {
            str = `${emptySpace}
                <h2>${planData.PLAN_NAME}</h2>
                <div>
                    <p><span class="extra-larg ${color}-color">$${planData.YEARA_PRICE}</span> ${((IsFreePlan) ? `` : `<span class="sm">/month (paid yearly)</span></p>`)} 
                    <p>HK$ ${parseFloat(planData.PLAN_PRICE)}/ month</p>
                </div>`
        }

    }

    $ele.append(str);
}

function generateButtonSection(planData, isUnilimitedPlan, isFreePlan, currentPlan = null) {
    let $ele = $(`div[data-id=brwy-subs-${planData.Id}] .pricing-body [element-id=button-section]`);
    let str = ``;

    $ele.empty();

    if (isFreePlan) {
        if (planData.CAN_ACTIVATE_FREE_PLAN == "Y") {
            str = `<div class="price-btn"><button class="payment" style="background: #72328a; border: #72328a;" onclick='buyPackage(${planData.Id}, false)'>Activate</button></div>`;
        } else {
            str = `<div class="price-btn" style="height: 70px;"></div>`;
        }
    } else {
        if (currentPlan != null) {
            if (parseFloat(currentPlan.ORIGINAL_YEARA_PRICE) > (parseFloat(planData.YEARA_PRICE))) {
                str = `<div class="price-btn"><button class="payment" onclick='buyPackage(${planData.Id}, false)'>Downgrade</button></div>`;
            } else {
                str = `<div class="price-btn"><button class="payment" onclick='buyPackage(${planData.Id}, false)'>Upgrade</button></div>`;
            }
        } else {
            str = `<div class="price-btn"><button class="payment" onclick='buyPackage(${planData.Id}, false)'>Subscribe</button></div>`;
        }


    }

    if (isUnilimitedPlan) {
        str = `<div class="price-btn"><button class="payment" onclick="window.location.href = '#'">Contact Us</button></div>`;
    }

    if (currentPlan != null) {
        if (planData.Id == currentPlan.PACKAGE_ID) {
            //str = `<div class="price-btn"><button class="payment" onclick="window.location.href = '/BusinessAdmin/PaymentHistory'">Payment history</button></div>`;
            str = `<div class="price-btn" style="height: 70px;"></div>`;
        }
    }


    $ele.append(str);
}

function generatePackageDetailSection(planData, isUnilimitedPlan, currentPlan = null) {

    let $ele = $(`div[data-id=brwy-subs-${planData.Id}] .pricing-body [element-id=package-detail-section]`);
    let str = ``;

    $ele.empty();
    {
        //if (currentPlan != null) {
        //    if (currentPlan.PACKAGE_ID == planData.Id) {
        //        str = `<div class="price-list-detail">
        //             <ul>
        //                 <li><b>${((planData.AVAILABLE_COMPANY == "-1") ? "Unlimited" : planData.AVAILABLE_COMPANY)}</b></li>
        //                 <li>Company</li>
        //                 <li><b>${((planData.NUM_OF_AVAIL_CLR == "-1") ? "Unlimited" : planData.NUM_OF_AVAIL_CLR)}</b></li>
        //                 <li>Calendar</li>
        //                 <li><b>${((planData.VALID_SESSIONS == "-1") ? "Unlimited" : planData.VALID_SESSIONS)}</b></li>
        //                 <li>Sessions/month/calendar</li>
        //                 <li><b>${((planData.VALID_BOOKING_SESSION == "-1") ? "Unlimited" : planData.VALID_BOOKING_SESSION)}</b></li>
        //                 <li>Bookings/session/calendar</li>
        //                 <li><b>${((planData.COMPANY_ADMIN == "-1") ? "Unlimited" : planData.COMPANY_ADMIN)}</b></li>
        //                 <li>Company admin</li>
        //                 <li><b>${((planData.COMPANY_WEBSITE == "-1") ? "Unlimited" : planData.COMPANY_WEBSITE)}</b></li>
        //                 <li>Company website</li>
        //                 <li><b>${((planData.PAYMENT_GATEWAY == "-1") ? "Stripe" : planData.PAYMENT_GATEWAY)}</b></li>
        //                 <li>Payment gateway</li>
        //                 <li><b>${planData.PAYMENT_TRAN_FEE}%</b></li>
        //                 <li>Payment transaction fee</li>
        //             </ul>
        //         </div>`;
        //    } else {
        //        str = `<div class="price-list-detail">
        //             <ul>
        //                 <li><b>${((planData.AVAILABLE_COMPANY == "-1") ? "Unlimited" : planData.AVAILABLE_COMPANY)}</b></li>
        //                 <li>Company</li>
        //                 <li><b>${((planData.NUM_OF_AVAIL_CLR == "-1") ? "Unlimited" : planData.NUM_OF_AVAIL_CLR)}</b></li>
        //                 <li>Calendar</li>
        //                 <li><b>${((planData.VALID_SESSIONS == "-1") ? "Unlimited" : planData.VALID_SESSIONS)}</b></li>
        //                 <li>Sessions/month/calendar</li>
        //                 <li><b>${((planData.VALID_BOOKING_SESSION == "-1") ? "Unlimited" : planData.VALID_BOOKING_SESSION)}</b></li>
        //                 <li>Bookings/session/calendar</li>
        //                 <li><b>${((planData.COMPANY_ADMIN == "-1") ? "Unlimited" : planData.COMPANY_ADMIN)}</b></li>
        //                 <li>Company admin</li>
        //                 <li><b>${((planData.COMPANY_WEBSITE == "-1") ? "Unlimited" : planData.COMPANY_WEBSITE)}</b></li>
        //                 <li>Company website</li>
        //                 <li><b>${((planData.PAYMENT_GATEWAY == "") ? "Stripe" : planData.PAYMENT_GATEWAY)}</b></li>
        //                 <li>Payment gateway</li>
        //                 <li><b>${planData.PAYMENT_TRAN_FEE}%</b></li>
        //                 <li>Payment transaction fee</li>
        //             </ul>
        //         </div>`;
        //    }
        //} else {
        //    str = `<div class="price-list-detail">
        //             <ul>
        //                 <li><b>${((planData.AVAILABLE_COMPANY == "-1") ? "Unlimited" : planData.AVAILABLE_COMPANY)}</b></li>
        //                 <li>Company</li>
        //                 <li><b>${((planData.NUM_OF_AVAIL_CLR == "-1") ? "Unlimited" : planData.NUM_OF_AVAIL_CLR)}</b></li>
        //                 <li>Calendar</li>
        //                 <li><b>${((planData.VALID_SESSIONS == "-1") ? "Unlimited" : planData.VALID_SESSIONS)}</b></li>
        //                 <li>Sessions/month/calendar</li>
        //                 <li><b>${((planData.VALID_BOOKING_SESSION == "-1") ? "Unlimited" : planData.VALID_BOOKING_SESSION)}</b></li>
        //                 <li>Bookings/session/calendar</li>
        //                 <li><b>${((planData.COMPANY_ADMIN == "-1") ? "Unlimited" : planData.COMPANY_ADMIN )}</b></li>
        //                 <li>Company admin</li>
        //                 <li><b>${((planData.COMPANY_WEBSITE == "-1") ? "Unlimited" : planData.COMPANY_WEBSITE)}</b></li>
        //                 <li>Company website</li>
        //                 <li><b>${((planData.PAYMENT_GATEWAY == "-1") ? "Stripe" : planData.PAYMENT_GATEWAY)}</b></li>
        //                 <li>Payment gateway</li>
        //                 <li><b>${planData.PAYMENT_TRAN_FEE}%</b></li>
        //                 <li>Payment transaction fee</li>
        //             </ul>
        //         </div>`;
        //}
    }
    str = `<div class="price-list-detail">
                 <ul>
                     <li><b>${((planData.AVAILABLE_COMPANY == "-1") ? "Unlimited" : planData.AVAILABLE_COMPANY)}</b></li>
                     <li>Company</li>
                     <li><b>${((planData.NUM_OF_AVAIL_CLR == "-1") ? "Unlimited" : planData.NUM_OF_AVAIL_CLR)}</b></li>
                     <li>Calendar</li>
                     <li><b>${((planData.VALID_SESSIONS == "-1") ? "Unlimited" : planData.VALID_SESSIONS)}</b></li>
                     <li>Sessions/month/calendar</li>
                     <li><b>${((planData.VALID_BOOKING_SESSION == "-1") ? "Unlimited" : planData.VALID_BOOKING_SESSION)}</b></li>
                     <li>Bookings/session/calendar</li>
                     <li><b>${((planData.COMPANY_ADMIN == "-1") ? "Unlimited" : planData.COMPANY_ADMIN)}</b></li>
                     <li>Company admin</li>
                     <li><b>${((planData.COMPANY_WEBSITE == "-1") ? "Unlimited" : planData.COMPANY_WEBSITE)}</b></li>
                     <li>Company website</li>
                     <li><b>${((planData.PAYMENT_GATEWAY == "") ? "Stripe" : planData.PAYMENT_GATEWAY)}</b></li>
                     <li>Payment gateway</li>
                     <li><b>${planData.PAYMENT_TRAN_FEE}%</b></li>
                     <li>Payment transaction fee</li>
                 </ul>
             </div>`;

    $ele.append(str);

}

// End of Functions for subscription binding 


function buyPackage(PackageId, isMonthly) {
    $("#txtCompanyId").val(localStorage.getItem("COMPANY_ID"));
    //if (plans != null) {
    //    if (plans.find(x => x.Id == PackageId).IS_FREE_PLAN == "Y") {
    //        alert("Can't buy free package.");
    //        return;
    //    }
    //}

    if ($("input[name=Is_Monthly_Check]").is(":checked")) {
        isMonthly = true;
    }

    $.ajax({
        url: "/Account/CheckPublicUserLogin",
        type: "POST",
        success: function (response) {
            swal({
                icon: "info",
                title: "Confirm Package!",
                text: (plans.find(x => x.Id == PackageId).IS_FREE_PLAN == "Y") ? "Are you sure to activate free package?" : "Are you sure you want to buy this package?",
                buttons: {
                    confirm: "Yes",
                    cancel: "No"
                }
            }).then(function (confirm) {
                if (confirm) {
                    $("#txtPackageName").val(PackageId);
                    $("#txtIsMonthly").val(isMonthly);
                    $("#paymentForm").submit();
                }
            })
        }
    });


}

function initTabulator2(elementID, options) {
    if (!elementID) {
        alert("Tabulator element is not set.");
    }

    var basicConfig = {
        height: "60%",
        layout: 'fitDataFill',
        placeholder: "No record found.",
        movableColumns: true,
        tooltips: true,
        tooltipsHeader: true,
        responsiveLayout: false,
        persistenceMode: "local",
        persistentLayout: true,
        persistentSort: true, //Enable sort persistence
        persistentFilter: false, //Enable filter persistence
        groupStartOpen: false,
        groupToggleElement: "header",
        paginationSize: 50,
        ajaxLoader: false,
        ajaxProgressiveLoadScrollMargin: 300, //triger next ajax load when scroll bar is 300px or less from the bottom of the table.
        ajaxRequesting: function (url, params) {
            //url - the URL of the request
            //params - the parameters passed with the request
            showTextLoader('#' + elementID, 'Loading Data');
        },
        ajaxResponse: function (url, params, response) {
            //url - the URL of the request
            //params - the parameters passed with the request
            //response - the JSON object returned in the body of the response.
            $('#' + elementID).unblock();
            return response; //return the response data to tabulator
        },
        ajaxError: function (xhr, textStatus, errorThrown) {
            //xhr - the XHR object
            //textStatus - error type
            //errorThrown - text portion of the HTTP status
            $('#' + elementID).unblock();
        }
    };

    var config = basicConfig;

    if (options !== '') {
        config = $.extend({}, basicConfig, options);
    }

    //$("#" + elementID).tabulator(config);
    return new Tabulator("#" + elementID, config);
}