$(document).ready(function () { 
    SetNotificationMaster();


    $(document).on("click", "button.btndelete", function () {
        if (!confirm("Are you sure delete this?")) {
            return;
        }
        var id = $(this).data("id");

        $.ajax({
            type: "POST",
            url: "/Notification/DeletePushNotification/"+id, // Update with the correct endpoint URL
            contentType: "application/json",
            success: function (response) {
                if (response.Status) {
                    alert("Notification deleted successfully!");
                } else {
                    alert(response.Message);
                }
                SetNotificationMaster();
            },
            error: function (xhr, status, error) {
                console.error("An error occurred: " + xhr.responseText);
            }
        });
    });
})

function SetNotificationMaster() {
    //var data = GetCompanyCalendars(localStorage.getItem("COMPANY_ID"), "", "");
    //console.log(data);
    var companyId = localStorage.getItem("COMPANY_ID");
    var statusInfo = { "person": "users", "upcoming_session": "upcomming session users", "session": "session users", "service": "service users", "all_user": "all user" };
    var NotificatioList = function () {
        var columns = [
            {
                title: '', field: 'ACTION', formatter: function (cell, formatter) {

                    var htmlLayout = "";
                    htmlLayout += `<div class="btn-group"> <button class="btn btn-danger btndelete" data-id="${cell.getRow().getData().Id}"><i class="fa fa-trash"></i></button>`;
                    if (cell.getRow().getData().STATUS == 'SENT') {
                        htmlLayout += `<a href='javascript:void(0)' onclick="ReSendPushNotification('${cell.getData().Id}')" class="btn btn-info text-light">Resend</a></div>`;
                    }
                    else {
                        htmlLayout += `<a href='javascript:void(0)' onclick="SendPushNotification('${cell.getData().Id}')" class="btn btn-info text-light">Send</a></div>`;
                    }
                    return htmlLayout;
                }, headerSort: false
            },
            
            
            { title: 'Status', field: 'STATUS', headerFilter: "input" },
            {
                title: 'SEND TO', field: 'SEND_TO', headerFilter: "input", formatter: function (cell, formatter) {
                    var status = cell.getRow().getData().SEND_TO;
                    var COMPANY_CODE = cell.getRow().getData().COMPANY_CODE;
                    var CALENDAR_CODE = cell.getRow().getData().CALENDAR_CODE;
                    var prefix = "";
                    if (!$.isEmpty(COMPANY_CODE) && !$.isEmpty(CALENDAR_CODE)) {
                        prefix += cell.getRow().getData().CALENDAR_NAME;
                    } else if (!$.isEmpty(COMPANY_CODE)) {
                        if (COMPANY_CODE == 'All') {
                            prefix += "All company";
                        } else {
                            prefix += cell.getRow().getData().COMPANY_NAME_ENGLISH;
                        }
                        
                    }
                    return prefix+" "+statusInfo[status];
                }
            },
            {
                title: 'SENT DATE TIME', field: 'SEND_DATE_TIME', headerFilter: "input", formatter: function (cell, formatter) {
                    return moment(cell.getData().created_at).format("DD-MM-YYYY HH:mm:ss")
                }
            },
            { title: 'NOTIFICATION ENGLISH', field: 'NOTIFICATION_ENGLISH', headerFilter: "input" },
            { title: 'NOTIFICATION CHINESE', field: 'NOTIFICATION_CHINESE', headerFilter: "input" },           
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
                ajaxURL: "/Notification/GeNotificationList",
                ajaxConfig: "POST", //ajax HTTP request type
                ajaxContentType: "json",
                //ajaxParams: { //ajax parameters
                //    CompanyId: companyId
                //},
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

    NotificatioList();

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

function SendPushNotification(Id) {
   
}

function ReSendPushNotification(Id) {

}
$.isEmpty = function (data) {
    return !(data && data != "" && data != "null");
}