(function () {
    'use strict';
    FormGeneratorApp.controller('SettlementFromCompanyController', function ($scope, DataService, $timeout) {
        //$scope.paginationSizeFormRecords = 50;
        $scope.userForm = { fromdate: '', todate: '' };
        var tabulator;
        $scope.filterDate = function (myform) {
            if (myform.$valid) {
                $scope.invalid = false;
                var filter = { start: moment($scope.userForm.fromdate, 'DD-MM-YYYY').format("YYYY-MM-DD"), end: moment($scope.userForm.todate, 'DD-MM-YYYY').format("YYYY-MM-DD") };
                $scope.CompanySettlementInvoiceReport(filter);
            } else {
                $scope.invalid = true;
            }
        };
        $scope.CompanySettlementInvoiceReport = function (dateFilter) {
            var columns = [
                { title: 'Invoice no', field: 'INVOICE_NO', headerFilter: "input" },
                { title: 'Calendar', field: 'CALENDAR_NAME', headerFilter: "input" },
                { title: 'From date', field: 'FROM_DATE', headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd" },
                { title: 'To date', field: 'TO_DATE', headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd" },
                { title: 'Received from client(HKD$)', field: 'CLIENT_TOTAL_PAYMENT', formatter: "money", formatterParams: { precision: 2 } },
                { title: 'You received(HKD$)', field: 'TOTAL_COMPANY_PAYMENT', formatter: "money", formatterParams: { precision: 2 } },
                { title: 'Commission to Barrway (HKD$)', field: 'TOTAL_BARRWAY_PAYMENT', formatter: "money", formatterParams: { precision: 2 } },
                { title: 'STATUS', field: 'SETTLEMENT_STATUS', headerFilter: "input" }
            ];

            $timeout(function () {
                var options = {
                    placeholder: "No Data.",
                    tooltips: function (cell) {
                        return cell.getValue();
                    },
                    height: "530px",
                    layout: "fitDataFill",
                    // layout: "fitColumns",
                    responsiveLayout: false,
                    initialSort: [
                        { column: "created_at", dir: "desc" }
                    ],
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
                    ajaxURL: BASE_URL + "report/GetCompanySettlementInvoiceReport",
                    ajaxConfig: "POST", //ajax HTTP request type
                    ajaxContentType: "json",
                    ajaxParams: { COMPANY_CODE: localStorage.getItem("COMPANY_CODE") }, //ajax parameters
                    ajaxProgressiveLoad: "scroll",
                    ajaxProgressiveLoadScrollMargin: 75,
                    ajaxRequesting: function (url, params) {
                        if (dateFilter) {
                            params.start = dateFilter.start;
                            params.end = dateFilter.end;
                        }
                        var called = true;
                        if (params.sorters.length == 0) {
                            params.sorters.push({ field: "created_at", dir: "desc" });
                        }
                        if (called)
                            $('#form-records').block({ message: '<h4>Getting Form Records...</h4>' });
                        return called; //abort ajax request
                    },
                    ajaxResponse: function (url, params, response) {
                        //url - the URL of the request
                        //params - the parameters passed with the request
                        //response - the JSON object returned in the body of the response.
                        $('#form-records').unblock();
                        $.unblockUI();

                        if (!DataService.isEmpty(response.data)) {
                            return response;
                        }
                        else {
                            return response;
                        }
                    },
                    paginationSize: $scope.paginationSizeFormRecords,
                    persistentLayout: false,
                    persistentSort: false, //Enable sort persistence
                    persistentFilter: false

                };
                tabulator = initTabulator('form-records', options);
                $('.form-builder-loader').hide();
            }, 150);

        };
        $scope.CompanySettlementInvoiceReport(null);

        $scope.groupbychange = function (value) {
            if (value && value != '') {
                tabulator.setGroupBy(value);
            } else {
                tabulator.setGroupBy(false);
            }
        }

    });

    FormGeneratorApp.controller('ServiceProWorkRecordController', function ($scope, $timeout, DataService) {
        $scope.paginationSizeFormRecords = 50;
        $scope.safeApply = function (fn) {
            var phase = this.$root.$$phase;
            if (phase == '$apply' || phase == '$digest') {
                if (fn && (typeof (fn) === 'function')) {
                    fn();
                }
            } else {
                this.$apply(fn);
            }
        };

        $scope.userForm = { fromdate: '', todate: '' };
        var tabulator;
        $scope.filterDate = function (myform) {
            if (myform.$valid) {
                $scope.invalid = false;
                var filter = { start: moment($scope.userForm.fromdate, 'MM-YYYY').startOf('month').format("YYYY-MM-DD"), end: moment($scope.userForm.todate, 'MM-YYYY').endOf('month').format("YYYY-MM-DD") };
                $scope.ServiceProviderPaymentReport(filter);
            } else {
                $scope.invalid = true;
            }
        };

        $scope.generatepayslip = function (myform) {
            if (myform.$valid) {
                $scope.invalid = false;
                var filter = { start: moment($scope.userForm.fromdate, 'MM-YYYY').startOf('month').format("YYYY-MM-DD"), end: moment($scope.userForm.todate, 'MM-YYYY').endOf('month').format("YYYY-MM-DD") };
                window.location.href = BASE_URL + "report/generatepayslip?startdate=" + filter.start + "&enddate=" + filter.end + "&companycode=" + localStorage.getItem("COMPANY_CODE");
            } else {
                $scope.invalid = true;
            }
        };

        $scope.ServiceProviderPaymentReport = function (dateFilter) {
            var columns = [
                { title: 'CALENDAR', field: 'CALENDAR_NAME', headerFilter: "input" },
                { title: 'NAME', field: 'SERVICE_PROVIDER_NAME', headerFilter: "input" },
                { title: 'SERVICE NAME', field: 'SERVICE_NAME', headerFilter: "input" },
                { title: 'LOCATION', field: 'LOCATION_NAME' },
                {
                    title: 'FROM TIME', field: 'start', formatter: function (cell, formatter) {
                        return moment(cell.getData().start).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd"
                },
                {
                    title: 'TO TIME', field: 'end', formatter: function (cell, formatter) {
                        return moment(cell.getData().end).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd"
                },
                { title: 'DURATION', field: 'DURATION', formatter: "money", formatterParams: { precision: 2 } },
                { title: 'UNIT RATE($/H)', field: 'HOURLY_FEE', formatter: "money", formatterParams: { precision: 2 } },
                { title: 'PAYMENT', field: 'TOTAL_PAYMENT', formatter: "money", formatterParams: { precision: 2 } }
            ];

            $timeout(function () {
                var options = {
                    placeholder: "No Data.",
                    tooltips: function (cell) {
                        return cell.getValue();
                    },
                    height: "530px",
                    layout: "fitDataFill",
                    // layout: "fitColumns",
                    responsiveLayout: false,
                    initialSort: [
                        { column: "[start]", dir: "desc" }
                    ],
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
                    ajaxURL: BASE_URL + "report/GetServiceProviderPaymentReport",
                    ajaxConfig: "POST", //ajax HTTP request type
                    ajaxContentType: "json",
                    ajaxParams: { COMPANY_CODE: localStorage.getItem("COMPANY_CODE") }, //ajax parameters
                    ajaxProgressiveLoad: "scroll",
                    ajaxProgressiveLoadScrollMargin: 75,
                    ajaxRequesting: function (url, params) {
                        if (dateFilter) {
                            params.start = dateFilter.start;
                            params.end = dateFilter.end;
                        }
                        var called = true;
                        if (params.sorters.length == 0) {
                            params.sorters.push({ field: "[start]", dir: "desc" });
                        }
                        if (called)
                            $('#form-records').block({ message: '<h4>Getting Form Records...</h4>' });
                        return called; //abort ajax request
                    },
                    ajaxResponse: function (url, params, response) {
                        //url - the URL of the request
                        //params - the parameters passed with the request
                        //response - the JSON object returned in the body of the response.
                        $('#form-records').unblock();
                        $.unblockUI();

                        if (!DataService.isEmpty(response.data)) {
                            return response;
                        }
                        else {
                            return response;
                        }
                    },
                    paginationSize: $scope.paginationSizeFormRecords,
                    persistentLayout: false,
                    persistentSort: false, //Enable sort persistence
                    persistentFilter: false

                };
                tabulator = initTabulator('form-records', options);
                $('.form-builder-loader').hide();
            }, 150);

        };
        $scope.ServiceProviderPaymentReport(null);

        $scope.groupbychange = function (value) {

            if (value && value != '') {
                tabulator.setGroupBy(value);
            } else {
                tabulator.setGroupBy(false);
            }
        }
    });

    FormGeneratorApp.controller('ClientBookingActivityController', function ($scope, DataService, $timeout) {
        $scope.paginationSizeFormRecords = 50;
        $scope.userForm = { fromdate: '', todate: '' };
        var tabulator;
        $scope.filterDate = function (myform) {
            if (myform.$valid) {
                $scope.invalid = false;
                var filter = { start: moment($scope.userForm.fromdate, 'DD-MM-YYYY').format("YYYY-MM-DD"), end: moment($scope.userForm.todate, 'DD-MM-YYYY').format("YYYY-MM-DD") };
                $scope.ClientBookingActivity(filter);
            } else {
                $scope.invalid = true;
            }
        };
        $scope.ClientBookingActivity = function (dateFilter) {
            var columns = [
                { title: 'CLIENT NAME', field: 'STUDENT_NAME', headerFilter: "input" },
                { title: 'ATTENDANCE', field: 'ATTENDANCE', headerFilter: "input" },
                { title: 'CALENDAR', field: 'CALENDAR_NAME', headerFilter: "input" },
                { title: 'SERVICE', field: 'SERVICE_NAME' },
                { title: 'SERVICE PROVIDER', field: 'SERVICE_PROVIDER' },
                { title: 'LOCATION', field: 'LOCATION_NAME' },
                {
                    title: 'FROM TIME', field: 'start', formatter: function (cell, formatter) {
                        return moment(cell.getData().start).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd"
                },
                {
                    title: 'TO TIME', field: 'end', formatter: function (cell, formatter) {
                        return moment(cell.getData().end).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd"
                }
            ];

            $timeout(function () {
                var options = {
                    placeholder: "No Data.",
                    tooltips: function (cell) {
                        return cell.getValue();
                    },
                    height: "530px",
                    layout: "fitDataFill",
                    // layout: "fitColumns",
                    responsiveLayout: false,
                    initialSort: [
                        { column: "created_at", dir: "desc" }
                    ],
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
                    ajaxURL: BASE_URL + "report/GetClientBookingActivity",
                    ajaxConfig: "POST", //ajax HTTP request type
                    ajaxContentType: "json",
                    ajaxParams: { COMPANY_CODE: localStorage.getItem("COMPANY_CODE") }, //ajax parameters
                    ajaxProgressiveLoad: "scroll",
                    ajaxProgressiveLoadScrollMargin: 75,
                    ajaxRequesting: function (url, params) {
                        if (dateFilter) {
                            params.start = dateFilter.start;
                            params.end = dateFilter.end;
                        }
                        var called = true;
                        if (params.sorters.length == 0) {
                            params.sorters.push({ field: "created_at", dir: "desc" });
                        }
                        if (called)
                            $('#form-records').block({ message: '<h4>Getting Form Records...</h4>' });
                        return called; //abort ajax request
                    },
                    ajaxResponse: function (url, params, response) {
                        //url - the URL of the request
                        //params - the parameters passed with the request
                        //response - the JSON object returned in the body of the response.
                        $('#form-records').unblock();
                        $.unblockUI();

                        if (!DataService.isEmpty(response.data)) {
                            return response;
                        }
                        else {
                            return response;
                        }
                    },
                    paginationSize: $scope.paginationSizeFormRecords,
                    persistentLayout: false,
                    persistentSort: false, //Enable sort persistence
                    persistentFilter: false

                };
                tabulator = initTabulator('form-records', options);
                $('.form-builder-loader').hide();
            }, 150);

        };
        $scope.ClientBookingActivity(null);

        $scope.groupbychange = function (value) {

            if (value && value != '') {
                tabulator.setGroupBy(value);
            } else {
                tabulator.setGroupBy(false);
            }
        }
    });

    FormGeneratorApp.controller('ClientPaymentHistoryController', function ($scope, DataService, $timeout) {
        $scope.paginationSizeFormRecords = 50;
        $scope.userForm = { fromdate: '', todate: '' };
        var tabulator;
        $scope.filterDate = function (myform) {
            if (myform.$valid) {
                $scope.invalid = false;
                var filter = { start: moment($scope.userForm.fromdate, 'DD-MM-YYYY').format("YYYY-MM-DD"), end: moment($scope.userForm.todate, 'DD-MM-YYYY').format("YYYY-MM-DD") };
                $scope.ClientPaymentHistory(filter);
            } else {
                $scope.invalid = true;
            }
        };
        $scope.ClientPaymentHistory = function (dateFilter) {
            var columns = [
                {
                    title: 'PRINT', field: 'ORDER_NO', formatter: function (cell, formatter) {
                        let ORDER_NO = cell.getData().ORDER_NO;
                        return `<a href='/report/printinvoice?orderno=${ORDER_NO}' target='_blank' class='btn btn-primary text-light'>Print</a>`;
                    }
                },
                { title: 'PAYMENT ID', field: 'ORDER_NO', headerFilter: "input" },
                { title: 'CLIENT NAME', field: 'CLIENT_NAME', headerFilter: "input" },
                { title: 'CALENDAR', field: 'CALENDAR_NAME', headerFilter: "input" },
                { title: 'TYPE', field: 'ORDER_TYPE', headerFilter: "input" },
                {
                    title: 'PACKAGE NAME', field: 'PACKAGE_NAME', formatter: function (cell, formatter) {

                        let ORDER_TYPE = cell.getData().ORDER_TYPE;
                        if (ORDER_TYPE == 'PACKAGE')
                            return cell.getData().PACKAGE_NAME;
                        if (ORDER_TYPE == 'COURSE')
                            return cell.getData().ACTIVITY_NAME;
                        if (ORDER_TYPE.toLowerCase().includes("slot"))
                            return "INDIVIDUAL";

                        return "___";
                    }, headerFilter: "input"
                },
                {
                    title: 'PAID DATE', field: 'PAYMENT_DATE', formatter: function (cell, formatter) {
                        return moment(cell.getData().PAYMENT_DATE).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input", headerFilterPlaceholder: "yyyy-mm-dd"
                },
                { title: 'METHOD', field: 'PAYMENT_TYPE', headerFilter: "input" },
                { title: 'CLIENT PAID HKD', field: 'ORDER_PRICE', headerFilter: "input", formatter: "money", formatterParams: { precision: 2 } },
                { title: 'STATUS', field: 'PAYMENT_STATUS', headerFilter: "input" },
                { title: 'PLATEFORM COMMISION', field: 'TOTAL_BARRWAY_PAYMENT', formatter: "money", formatterParams: { precision: 2 } },
                { title: 'ACTUAL RECEIVE HKD', field: 'TOTAL_COMPANY_PAYMENT', formatter: "money", formatterParams: { precision: 2 } },
            ];

            $timeout(function () {
                var options = {
                    placeholder: "No Data.",
                    tooltips: function (cell) {
                        return cell.getValue();
                    },
                    height: "530px",
                    layout: "fitDataFill",
                    // layout: "fitColumns",
                    responsiveLayout: false,
                    initialSort: [
                        { column: "PAYMENT_DATE", dir: "desc" }
                    ],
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
                    ajaxURL: BASE_URL + "report/GetClientPaymentHistory",
                    ajaxConfig: "POST", //ajax HTTP request type
                    ajaxContentType: "json",
                    ajaxParams: { COMPANY_CODE: localStorage.getItem("COMPANY_CODE") }, //ajax parameters
                    ajaxProgressiveLoad: "scroll",
                    ajaxProgressiveLoadScrollMargin: 75,
                    ajaxRequesting: function (url, params) {
                        if (dateFilter) {
                            params.start = dateFilter.start;
                            params.end = dateFilter.end;
                        }
                        var called = true;
                        if (params.sorters.length == 0) {
                            params.sorters.push({ field: "PAYMENT_DATE", dir: "desc" });
                        }
                        if (called)
                            $('#form-records').block({ message: '<h4>Getting Form Records...</h4>' });
                        return called; //abort ajax request
                    },
                    ajaxResponse: function (url, params, response) {
                        //url - the URL of the request
                        //params - the parameters passed with the request
                        //response - the JSON object returned in the body of the response.
                        $('#form-records').unblock();
                        $.unblockUI();

                        if (!DataService.isEmpty(response.data)) {
                            return response;
                        }
                        else {
                            return response;
                        }
                    },
                    paginationSize: $scope.paginationSizeFormRecords,
                    persistentLayout: false,
                    persistentSort: false, //Enable sort persistence
                    persistentFilter: false

                };
                tabulator = initTabulator('form-records', options);
                $('.form-builder-loader').hide();
            }, 150);

        };
        $scope.ClientPaymentHistory(null);

        $scope.groupbychange = function (value) {

            if (value && value != '') {
                tabulator.setGroupBy(value);
            } else {
                tabulator.setGroupBy(false);
            }
        }

    });
}(FormGeneratorApp));