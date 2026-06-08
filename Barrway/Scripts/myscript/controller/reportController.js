(function () {
    'use strict';
    FormGeneratorApp.controller('SettlementFromCompanyController', function ($scope, DataService, $timeout) {

        $scope.userForm = { fromdate: '', todate: '' };
        var tabulator;
        $scope.filterDate =function (myform) {
            if (myform.$valid) {
                $scope.invalid = true;
            } else {
                $scope.invalid = true;
            }
        };
        $scope.SettlementFromCompany = function () {
            var columns = [
                { title: 'CLIENT NAME', field: 'STUDENT_NAME', headerFilter: "input" },
                { title: 'ATTENDANCE', field: 'ATTENDANCE', headerFilter: "input" },
                { title: 'CALENDAR', field: 'CALENDAR_NAME', headerFilter: "input" },
                { title: 'SERVICE', field: 'SERVICE_NAME'},
                { title: 'SERVICE PROVIDER', field: 'SERVICE_PROVIDER' },
                { title: 'LOCATION', field: 'LOCATION_NAME' },
                {
                    title: 'FROM TIME', field: 'start', formatter: function (cell, formatter) {
                        return moment(cell.getData().start).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input"
                },
                {
                    title: 'TO TIME', field: 'end', formatter: function (cell, formatter) {
                        return moment(cell.getData().end).format("DD-MM-YYYY HH:mm:ss")
                    }, headerFilter: "input"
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
                    ajaxParams: {}, //ajax parameters
                    ajaxProgressiveLoad: "scroll",
                    ajaxProgressiveLoadScrollMargin: 75,
                    ajaxRequesting: function (url, params) {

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

                };
                tabulator = initTabulator('form-records', options);
                $('.form-builder-loader').hide();
            }, 150);

        };
        $scope.SettlementFromCompany();

    });

    FormGeneratorApp.controller('ServiceProWorkRecordController', function ($scope, $compile, $rootScope, $http, $location, $window, mainService, adminService, DataService, notifierService, $state, $stateParams) {


    });

    FormGeneratorApp.controller('ClientBookingActivityController', function ($scope, DataService, $timeout) {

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

    FormGeneratorApp.controller('ClientPaymentHistoryController', function ($scope, $compile, $rootScope, $http, $location, $window, mainService, adminService, DataService, notifierService, $state, $stateParams, $timeout) {


    });
}(FormGeneratorApp));