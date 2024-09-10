$(document).ready(function () {
    showNavbarNavigation('calendarsMegaMenu');
    setCalendarMaster();

    $("input[name=Is_Published]").on("change", function () {
        if ($("input[name=Is_Published]").is(":checked") == true) {
            $(".slider label[data-check-value=N]").addClass("active");
            $(".slider label[data-check-value=Y]").removeClass("active");

        } else {
            $(".slider label[data-check-value=Y]").addClass("active");
            $(".slider label[data-check-value=N]").removeClass("active");
        }
    })

})

function setCalendarMaster() {
    //var data = GetCompanyCalendars(localStorage.getItem("COMPANY_ID"), "", "");
    //console.log(data);
    var companyId = localStorage.getItem("COMPANY_ID")
    var CalendarMasterList = function () {
        var columns = [
            {
                title: '', field: 'ACTION', formatter: function (cell, formatter) {
                    console.log(cell.getRow().getData());
                    if (cell.getRow().getData().STATUS == 'DELETED') {
                        return "";
                    }

                    return `<a href='javascript:void(0)' onclick="DeleteCalendar('${cell.getData().CALENDAR_CODE}')" class="btn btn-danger text-light" style="border-radius:300px;">Delete</a>
                    <a href='/BusinessAdmin/SetupCompanyCalendar?CompanyId=${cell.getRow().getData().COMPANY_ID}&IsPartial=false&CalendarCode=${cell.getRow().getData().CALENDAR_CODE}' class="btn btn-primary text-light" style="border-radius:300px;">Edit</a>`;
                }, headerSort: false
            },
            //{
            //    title: 'Status', field: 'Status', formatter: function (cell, formatter) {
            //        console.log(cell.getRow().getData());
            //        return `<div class="content-cust">
            //              <label class="switch">
            //                <input type="checkbox" id="on" name="on/off"  value="on" >
            //                <span class="slider round"></span>                           
            //              </label>
            //            </div>`;
            //    }, headerSort: false
            //},
            {
                title: 'Status', field: 'Status', formatter: function (cell, formatter) {
                    console.log(cell.getRow().getData().Id);
                    console.log(cell.getRow().getData().STATUS, "STATUS");

                    //var id = cell.getRow().getData().Id;
                    //if (cell.getRow().getData().STATUS == 'DRAFT') {
                    //    return `<button class="btn btn-info" onclick="PublishCalander(` + cell.getRow().getData().Id+`)" style="border-radius:300px;">Publish</button>`;
                    //}
                    //if (cell.getRow().getData().STATUS == 'PUBLISH') {
                    //    return `<button class="btn btn-danger" onclick="DtaftCalander(` + cell.getRow().getData().Id +`)" style="border-radius:300px;">Un publish</button>`;
                    //}

                    if (cell.getRow().getData().STATUS == 'DRAFT') {
                        return `<label class="slider slider` + cell.getRow().getData().Id + `">
                                    <input type="checkbox" class="d-none" name="Is_Published`+ cell.getRow().getData().Id + `" id="Is_Published` + cell.getRow().getData().Id + `" identityId="` + cell.getRow().getData().Id + `" checked>
                                    <label data-check-value="DRAFT" for="Is_Published`+ cell.getRow().getData().Id + `" class="active">Draft</label>
                                    <label class="" data-check-value="PUBLISH" for="Is_Published`+ cell.getRow().getData().Id + `">Publish</label>
                                </label>`;
                    }
                    if (cell.getRow().getData().STATUS == 'PUBLISH') {
                        return `<label class="slider slider` + cell.getRow().getData().Id + `">
                                    <input type="checkbox" class="d-none" name="Is_Published`+ cell.getRow().getData().Id + `" id="Is_Published` + cell.getRow().getData().Id + `" identityId="` + cell.getRow().getData().Id + `" >
                                    <label data-check-value="DRAFT" for="Is_Published`+ cell.getRow().getData().Id + `" class="">Draft</label>
                                    <label class="active" data-check-value="PUBLISH" for="Is_Published`+ cell.getRow().getData().Id + `">Publish</label>
                                </label>`;
                    }

                    if (cell.getRow().getData().STATUS == 'DELETED') {
                        return `<div style="color: crimson; text-align: center;">Deleted</label>`;
                    }


                }, headerFilter: "input"
            },
            { title: 'Status', field: 'STATUS', headerFilter: "input" },
            { title: 'Company Code', field: 'COMPANY_CODE', headerFilter: "input" },
            { title: 'Company Name', field: 'COMPANY_NAME_ENGLISH', headerFilter: "input" },
            { title: 'Calendar Name', field: 'CALENDAR_NAME', headerFilter: "input" },
            { title: 'Calendar Type', field: 'CALENDAR_CATEGORY_NAME', headerFilter: "input" },
            {
                title: 'Created Date', field: 'created_at', headerFilter: "input", formatter: function (cell, formatter) {
                    return moment(cell.getData().created_at).format("DD-MM-YYYY HH:mm:ss")
                }
            },
            {
                title: 'Updated Date', field: 'updated_at', headerFilter: "input", formatter: function (cell, formatter) {
                    return moment(cell.getData().created_at).format("DD-MM-YYYY HH:mm:ss")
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
                layout: "fitDataFill",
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
                ajaxURL: "/BusinessAdmin/GetCompanyCalendars",
                ajaxConfig: "POST", //ajax HTTP request type
                ajaxContentType: "json",
                ajaxParams: { //ajax parameters
                    CompanyId: companyId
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
            var tabulator = initTabulator('form-records', options);
            $('.form-builder-loader').hide();
        }, 150);

    };

    CalendarMasterList();

}

function DeleteCalendar(calendarCode) {
    swal({
        icon: "warning",
        title: "Delete Calendar",
        text: "Are you sure to delete the calendar?",
        buttons: {
            confirm: "Yes",
            cancel: "No"
        }
    }).then(function (check) {
        if (check) {
            $.ajax({
                url: "/BusinessAdmin/DeleteCalendar",
                type: "POST",
                data: {
                    CalendarCode: calendarCode
                },
                success: function (response) {
                    if (response.Status) {
                        localStorage.removeItem("CALENDAR_CODE");
                        swal({
                            icon: "success",
                            title: "Calendar Deleted",
                            text: "Calendar deleted successfully!"
                        }).then(function (check) {
                            window.location.reload();
                        });
                        
                        /*setCalendarMaster();*/
                    } else {
                        swal({
                            icon: "info",
                            title: "Can not delete Calendar",
                            text: response.Message
                        });
                    }
                }
            })
        }
    });
    
}



function initTabulator(elementID, options) {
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



function PublishCalander(id) {
    $.ajax({
        url: "/BusinessAdmin/PublishCalander",
        method: "POST",
        data: {
            Id: id
        },
        success: function (response) {
            if (response != null) {
                swal({
                    icon: (response.Status) ? "success" : "error",
                    title: (response.Status) ? "Success" : "Error",
                    text: (response.Status) ? "Calander published" : "Something went wong",
                }).then(function (check) {
                    if (response.Status == true) {
                        setCalendarMaster();
                    }
                });
            }

        }
    })

}


function DtaftCalander(id) {
    $.ajax({
        url: "/BusinessAdmin/DraftCalander",
        method: "POST",
        data: {
            Id: id
        },
        success: function (response) {
            if (response != null) {
                swal({
                    icon: (response.Status) ? "success" : "error",
                    title: (response.Status) ? "Success" : "Error",
                    text: (response.Status) ? "Calander un published" : "Something went wong",
                }).then(function (check) {
                    if (response.Status == true) {
                        setCalendarMaster();
                    }
                });
            }

        }
    })

}


$(document).on("click", ".d-none", function () {
    var identityId = this.getAttribute("identityId");
    if ($("input[name=Is_Published" + identityId + "]").is(":checked") == true) {
        $(".slider" + identityId + " label[data-check-value=DRAFT]").addClass("active");
        $(".slider" + identityId + " label[data-check-value=PUBLISH]").removeClass("active");
        DtaftCalander(identityId);
    } else {
        $(".slider" + identityId + " label[data-check-value=PUBLISH]").addClass("active");
        $(".slider" + identityId + " label[data-check-value=DRAFT]").removeClass("active");
        PublishCalander(identityId);
    }

});
