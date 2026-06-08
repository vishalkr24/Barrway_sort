var calendar_category = [{ "categoryId": 1, "type": "1", "name": "1a" }, { "categoryId": 1, "type": "2", "name": "1b" },
{ "categoryId": 2, "type": "1", "name": "2a" }, { "categoryId": 2, "type": "2", "name": "2b" }, { "categoryId": 2, "type": "3", "name": "2c" }, { "categoryId": 2, "type": "4", "name": "2d" },
{ "categoryId": 3, "type": "1", "name": "3a" }, { "categoryId": 3, "type": "2", "name": "3b" }, { "categoryId": 3, "type": "3", "name": "3c" },
{ "categoryId": 4, "type": "1", "name": "5a" }, { "categoryId": 4, "type": "2", "name": "5b" }, { "categoryId": 4, "type": "3", "name": "5c" },
{ "categoryId": 6, "type": "1", "name": "6a" }];

function getCalendarCategoryMatrix(calendar) {

    return calendar_category.find(x => x.categoryId == calendar.CALENDAR_CATEGORY_ID && calendar.CALENDAR_TYPE == x.type)?.name ?? "";
}

$(document).on("change", "#filter-category-master", function () {
    setCalendarSubCategory($("#filter-category-master option:selected").val());
});

$(document).ready(function () {
    $("#nv-home").addClass("active");
    setDistrictMaster();
    setCalendarCategory();
    setCalendarSubCategory();

    setCalendarSubCategoryWise(false, false);
});

function setDistrictMaster() {
    var data = getDistrictMaster();

    if (data.Status) {

        var districts = data.Data;

        $("#filter-district-master").empty();
        $("#filter-district-master").append(`<option value="-1" selected>All districts</option>`);

        for (var i = 0; i < districts.length; i++) {
            $("#filter-district-master").append(`<option value="${districts[i].Id}">${districts[i].DISTRICT_NAME}</option>`);
        }

    }

}

function setCalendarSubCategory(id = null) {
    if (id == null || id == "-1") {
        $("#filter-sub-category-master").empty();
        $("#filter-sub-category-master").append(`<option value="-1" selected>All</option>`);
    } else {
        var data = getCalendarSubCategory(id);

        if (data.Status) {

            var districts = data.Data;


            $("#filter-sub-category-master").empty();
            $("#filter-sub-category-master").append(`<option value="-1" selected>All</option>`);
            for (var i = 0; i < districts.length; i++) {
                $("#filter-sub-category-master").append(`<option value="${districts[i].Id}">${districts[i].CALENDAR_SUB_CATEGORY_NAME}</option>`);
            }

        }
    }
}

function setCalendarCategory() {
    var data = getCalendarCommonCategory();

    if (data.Status) {

        var districts = data.Data;

        $("#filter-category-master").empty();
        $("#filter-category-master").append(`<option value="-1" selected>All</option>`);

        for (var i = 0; i < districts.length; i++) {
            $("#filter-category-master").append(`<option value="${districts[i].Id}">${districts[i].CMN_CATEGORY_NAME}</option>`);
        }

    }
}

function setCalendarSubCategoryWise(showFilterQuery = false, requestFromButton = false) {

    var fltr_subCategoryId = $("#filter-sub-category-master option:selected").val();
    var fltr_CategoryId = $("#filter-category-master option:selected").val();
    var fltr_districtId = $("#filter-district-master option:selected").val();

    var queryString = window.location.href.split("?")[1];

    if (queryString == null) {

    } else {
        queryString = queryString.split("&");
        try {
            var object = queryString;

            if (requestFromButton) {

            } else {
                fltr_CategoryId = object[0].split("=")[1];
                fltr_subCategoryId = object[1].split("=")[1];
                fltr_districtId = object[2].split("=")[1];
                if (fltr_districtId[fltr_districtId.length - 1] == "#") {
                    fltr_districtId = fltr_districtId.substring(0, fltr_districtId.length - 1)
                }
                $("#filter-category-master").val(fltr_CategoryId);
                $("#filter-sub-category-master").val(fltr_subCategoryId);
                $("#filter-district-master").val(fltr_districtId);
            }

            showFilterQuery = true;
        } catch (ex) {

        }
    }

    if (showFilterQuery) {

        var title = "Barrway | Marketplace";
        var url = "/Marketplace/index?CategoryId=" + fltr_CategoryId + "&SubCategoryId=" + fltr_subCategoryId + "&DistrictId=" + fltr_districtId + "";

        window.history.replaceState('index', title, url);

        $("#lblFilterLabel").show();

        if (fltr_CategoryId == "-1") {
            $("#lblSelectedCategory").text("All Categories");
        } else {
            $("#lblSelectedCategory").text($("#filter-category-master option:selected").text());
        }

        if (fltr_subCategoryId == "-1") {
            $("#lblSelectedSubCategory").text("All Sub Categories");
        } else {
            $("#lblSelectedSubCategory").text($("#filter-sub-category-master option:selected").text());
        }

        if (fltr_districtId == "-1") {
            $("#lblSelectedDistrict").text("All Districts");
        } else {
            $("#lblSelectedDistrict").text($("#filter-district-master option:selected").text() + " District");
        }

    } else {
        $("#lblFilterLabel").hide();
        $("#lblSelectedCategory").text("");
        $("#lblSelectedSubCategory").text("");
        $("#lblSelectedDistrict").text("");
    }

    if (fltr_subCategoryId == "-1") {
        fltr_subCategoryId = "";
    }

    if (fltr_CategoryId == "-1") {
        fltr_CategoryId = "";
    }

    if (fltr_districtId == "-1") {
        fltr_districtId = "";
    }

    var data = GetFilterCompanyData(fltr_CategoryId, fltr_subCategoryId, fltr_districtId);
    console.log(data);
    if (data.Status) {
        var corouselClassMaster = ["", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"];
        var corouselCounter = 0;

        var categories = data.Data;

        console.log(categories, "categories");

        $("#company-category-wise-area").empty();
        $("#company-category-wise-area").append(`<div class="col-md-12" id="company-category-wise-area">
            </div>`);

        for (var i = 0; i < categories.length; i++) {

            var calendars = data.Data[i];

            console.log(calendars, "calendars");

            if (calendars.length > 0) {

                corouselCounter++;

                $("#company-category-wise-area").append(`<div class="my-slide ${corouselClassMaster[corouselCounter]}">
                                                            <div class="heading-cata"> 
                                                                <h3>${calendars[0].CMN_CATEGORY_NAME}</h3>
                                                            <div class="heading-cata"><a href="/marketplace/AllCalanders?Category=${calendars[0].CategoryId}">View more (${calendars[0].NumberOfCalendar})</a></div>
                                                            </div>
                                                            
                                                            <div id="owl-demo${corouselCounter}" class="owl-carousel owl-theme"></div>

                                                        </div>`);

                for (var j = 0; j < calendars.length; j++) {
                    var tags = [];
                    var tagString = "";

                    
                    if (calendars[j].TAGS != null && calendars[j].TAGS != "" && IsJsonString(calendars[j].TAGS)) {
                        var tags = JSON.parse(calendars[j].TAGS);
                        for (var k = 0; k < tags.length; k++) {

                            if (k > 0) {
                                tagString += '<span>,</span>';
                            }
                            tagString += `&nbsp;<a href='/Marketplace/Search?keyword=${tags[k].value}'>${tags[k].value}</a>`;
                        }
                    }

                   
                    var feturedSpan_html = ''
                    if (calendars[j].IS_FEATURED == 'Y') {
                        feturedSpan_html = '<div class="clr-tag new-clr-tag"><span>Featured</span></div>';
                    }

                    $("#owl-demo" + corouselCounter).append(` <div class="item">
                                                    <div class="item-inner" onclick="viewMarketplaceCompanyCalendar('${calendars[j].PAGE_URL ? calendars[j].PAGE_URL : calendars[j].COMPANY_CODE}','${calendars[j].CALENDAR_CODE}')">
                                                       ${feturedSpan_html}
                                                        <div class="pro-im">
                                                            <img src="${(calendars[j].CALENDAR_PHOTO_PATH == "") ? "../assets/marketplace/image/pro.png" : calendars[j].CALENDAR_PHOTO_PATH.replaceAll("~", "..")}" onerror="this.src='../assets/marketplace/image/pro.png'">
                                                        </div>
                                                        <div class="pro-text">
                                                            <p class="p1"><b>${calendars[j].COMPANY_NAME_ENGLISH}</b></p>
                                                            <p class="p2">${calendars[j].CALENDAR_NAME} <span class="clr-tag">${getCalendarCategoryMatrix(calendars[j])}<span></p>
                                                            <p class="p3">${calendars[j].DISTRICT_NAME}</p>
                                                            <p class="p4">${tagString}</p>
                                                        </div>
                                                    </div>
                                                </div>`);

                }

                $("#owl-demo" + corouselCounter).owlCarousel({
                    loop: true,
                    margin: 10,
                    dots: false,
                    responsiveClass: true,
                    responsive: {
                        0: {
                            items: 2,
                            nav: false,
                            dots: true
                        },
                        600: {
                            items: 3,
                            nav: false,
                            dots: true
                        },
                        1000: {
                            items: 5,
                            nav: true,
                            loop: false,
                            margin: 20
                        }
                    }
                });

            }


        }



    }

}

function IsJsonString(str) {
    try {
        JSON.parse(str);
    } catch (e) {
        return false;
    }
    return true;
}