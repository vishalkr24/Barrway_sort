var plans = null;
$(document).ready(function () {
    showNavbarNavigation('subscriptionsMegaMenu');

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
});

function setSubscriptionPlans() {
    var data = GetAllSubscriptionPlansForBusiness();

    var colorTheme = ["purple", "turquois", "salmon"];

    $("#divSubscriptionPlans").empty();

    if (data.Status) {
        plans = data.Data;
        var currentPlanData = GetUserActiveSubscriptionPlan();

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


function generatePriceSection (planData, color, isUnilimitedPlan, currentPlan = null) {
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
                    <p><span class="extra-larg ${color}-color">$${planData.PLAN_PRICE}</span> ${((IsFreePlan) ? `` : `<span class="sm"> paid monthly</span>` )} </p>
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
            str = `<div class="price-btn"><button class="payment" onclick="window.location.href = '/BusinessAdmin/PaymentHistory'">Payment history</button></div>`;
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
                text: (plans.find(x => x.Id == PackageId).IS_FREE_PLAN == "Y") ? "Are you sure to activate free package?": "Are you sure you want to buy this package?",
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