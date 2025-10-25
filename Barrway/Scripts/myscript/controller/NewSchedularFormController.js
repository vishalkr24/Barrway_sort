
(function () {
    'use strict';

    FormGeneratorApp.controller('NewSchedularFormController', function ($scope, $rootScope, $filter, $http, $location, $window, mainService, adminService, $state, $stateParams, DataService, $timeout, notifierService, CookiesPersistenceService, $ngBootbox, translationService) {
        checkLogin();       
        var queueList = [];
        var dataList = [];
        var sessionList = [];
        var createdCalendarCode = localStorage.getItem("CALENDAR_CODE");
        var createdCompanyCode = localStorage.getItem("COMPANY_CODE");
        $scope.SchedularId = null;
        $scope.isQueue = -1;

        $rootScope.safeApply = function (fn) {
            var phase = this.$root.$$phase;
            if (phase == '$apply' || phase == '$digest') {
                if (fn && (typeof (fn) === 'function')) {
                    fn();
                }
            } else {
                this.$apply(fn);
            }
        };

        $scope.init = function () {
            $scope.isCopyOperation = false;
            if ($stateParams.operation && $stateParams.operation.toString() == "copy") {
               
                $scope.isCopyOperation = true;
                
            }
            $scope.scheduleList = {
                "Mon": [],
                "Tue": [],
                "Wed": [],
                "Thu": [],
                "Fri": [],
                "Sat": [],
                "Sun": []
            };

            $scope.scheduleEventsList = [];
            $scope.serviceDetails = null;            

            $scope.mastersData = [{ formid: 2306, id: 'SCH_LOCATION', name: 'Location', url: '/Calendar/GetLocationMasterList/', key: 'locationList', save:'/Calendar/AddLocationMaster/' },
                { formid: 2303, id: 'SCH_ACTIVITY', name: 'Service', url: '/Calendar/GetServiceMasterList/', key: 'serviceList' },
                { formid: 2304, id: 'SCH_RESOURCE', name: 'ServiceProvider', url: '/Calendar/GetServiceProviderMasterList/', key: 'serviceProviderList', save:'/Calendar/AddServiceProviderMaster/' }];
            $scope.bindMasterData(2306);
            $scope.bindMasterData(2303);
            $scope.bindMasterData(2304);
            setTimeout(function () {
                $scope.CalendarData = getSingleCalendar(localStorage.getItem("CALENDAR_CODE"));
                $scope.ConfigData = JSON.parse(getScheduleTypeJson());
                $scope.BindView();

                if (localStorage.getItem("CALENDAR_CATEGORY_ID") == "2" && localStorage.getItem("CALENDAR_TYPE") == "1") {
                    $("#SCH_SESSION_DURATION").removeClass("disabled")
                    $("#SCH_SESSION_DURATION").removeAttr("disabled")

                    $("#SCH_REST_PERIOD").removeClass("disabled")
                    $("#SCH_REST_PERIOD").removeAttr("disabled")
                }

                $scope.isEdit = false;
                //debugger;
                if ($stateParams.Id != null && $stateParams.Id != "" && $stateParams.Id != 0) {
                    try {
                        $scope.SchedularId = parseInt($stateParams.Id);
                        $scope.isEdit = true;
                    } catch (ex) {
                        $scope.SchedularId = 0;
                        $scope.isEdit = false;
                    }
                }


                if ($scope.isEdit) {

                    

                    adminService.postAsync('/Calendar/GetSchedule/', { ScheduleId: $scope.SchedularId }).then(function (response) {
                        debugger;
                        $scope.ScheduleData = response.data.data[0];
                        $scope.scheduleList = JSON.parse($scope.ScheduleData.SCH_SCHEDULE_TABLE);
                        $scope.executeScheduleList();

                        $("#SCH_LOCATION").val($scope.ScheduleData.SCH_LOCATION)
                        $("#SCH_ACTIVITY").val($scope.ScheduleData.SCH_ACTIVITY)
                        $("#SCH_RESOURCE").val($scope.ScheduleData.SCH_RESOURCE)
                        if (!$scope.isCopyOperation) {
                            $("#SCH_FROM_DATE").val($scope.ScheduleData.SCH_FROM_DATE);
                           
                            $("#SCH_TO_DATE").val($scope.ScheduleData.SCH_TO_DATE);
                        } else {
                            $('#SCH_FROM_DATE').focus();
                            $scope.validateSchedularForm();
                        }                      
                        $scope.serviceDetails = $scope.serviceList.find(x => x.Id == $scope.ScheduleData.SCH_ACTIVITY);

                        //$scope.BindServiceById($scope.ScheduleData.SCH_ACTIVITY);

                        $("#SCH_SESSION_DURATION").val($scope.ScheduleData.DURATION_FIELD)
                        $("#SCH_REST_PERIOD").val($scope.ScheduleData.REST_PERIOD_BETWEEN_SESSION)
                        $("#SCH_CAPACITY").val($scope.ScheduleData.MAXIMUM_NO_OF_PARTICIPANTS)

                        $("input[name='alternate-week'][value='" + $scope.ScheduleData.SCH_ALTERNATIVE_WEEK + "']").attr("checked", true)
                        //debugger;
                        if ($scope.ScheduleData.IS_UPLOAD_REQUIRED == "Y" || $scope.ScheduleData.IS_UPLOAD_REQUIRED == "N") {
                            $("input[name='IS_UPLOAD_REQUIRED'][value='" + $scope.ScheduleData.IS_UPLOAD_REQUIRED + "']").prop("checked", true)
                            $("input[name='IS_UPLOAD_REQUIRED']").trigger("change");

                            if ($scope.ScheduleData.IS_UPLOAD_REQUIRED == "Y") {
                                $("#UPLOAD_TIME").val($scope.ScheduleData.UPLOAD_TIME);
                            }
                        }

                        $scope.DOWNLOADABLE_ATTACHMENT_FILES = JSON.parse($scope.ScheduleData.DOWNLOAD_FILE_LIST);
                        $rootScope.safeApply();
                        $scope.DOWNLOADABLE_ATTACHMENT = $scope.ScheduleData.DOWNLOADABLE_ATTACHMENT;
                        $scope.DOWNLOAD_FILE_LIST = $scope.ScheduleData.DOWNLOAD_FILE_LIST;
                        $scope.UPLOAD_TIME = $scope.ScheduleData.UPLOAD_TIME;
                    })
                } else {
                    $scope.addFormElement("Mon");
                    $scope.addFormElement("Tue");
                    $scope.addFormElement("Wed");
                    $scope.addFormElement("Thu");
                    $scope.addFormElement("Sat");
                    $scope.addFormElement("Sun");
                    $scope.addFormElement("Fri");
                }

            }, 1000);

        };

        $scope.bindMasterData = function (formid,id=0) {
            var masterCall = $scope.mastersData.find(x => x.formid == formid);

            if (formid == 2303) {
                $.ajax({
                    url: masterCall.url,
                    type: "POST",
                    async: false,
                    data: { companyCode: localStorage.getItem("COMPANY_CODE"), filters: [{ field: "CALENDAR_CODE", type: "=", value: localStorage.getItem("CALENDAR_CODE") }] },
                    success: function (res) {
                       
                        $scope.serviceList = res.data;
                        $scope[masterCall.key] = res.data;
                    },
                    error: function () {

                    }
                })
            } else {
                adminService.postAsync(masterCall.url, { companyCode: localStorage.getItem("COMPANY_CODE"), filters: [{ field: "CALENDAR_CODE", type: "=", value: localStorage.getItem("CALENDAR_CODE") }] }).then(function (res) {
                    $scope[masterCall.key] = res.data.data;
                    if (id > 0) {
                        $('#' + masterCall.id).val(id.toString());
                    }
                }, function (err) {
                    $scope[masterCall.key] = [];
                });
            }

            
        }

        $scope.AddScheduleEvent = function () {

            let Id = getMaxIdScheduleEventsList();

            $scope.scheduleEventsList.push({
                Id: Id
            });
        }

        $scope.removeScheduleEvent = function (Id) {
            $scope.scheduleEventsList.splice($scope.scheduleEventsList.findIndex(x => x.Id == Id), 1);
        }

        function getMaxIdScheduleEventsList(abbr) {

            let maxValue = 0;

            if ($scope.scheduleEventsList.length > 0) {
                $scope.scheduleEventsList.forEach(x => {
                    if (x => x.Id > maxValue) maxValue = x.Id;
                });
            }

            return parseInt(maxValue) + 1;
        }

        $scope.BindView = function () {
            //debugger;
            $scope.ViewName = "";

            if ($scope.ConfigData["Type" + $scope.CalendarData.Data.CALENDAR_CATEGORY_ID].Is_Category_Based == true) {
                $scope.ViewName = $scope.ConfigData["Type" + $scope.CalendarData.Data.CALENDAR_CATEGORY_ID].Category["Category" + $scope.CalendarData.Data.CALENDAR_TYPE].View_Name;
            } else {
                $scope.ConfigData["Type" + $scope.CalendarData.Data.CALENDAR_CATEGORY_ID].View_Name;
            }

            if ($scope.ViewName == "S3A") {
                $scope.isQueue = 0;
                $("#duration-area").show();
                $("#sub-heading-helper").text("")
                $("#duration-helper").text("");
                $("#schedule-name-helper").text("Class schedule");
                $("#staff-ddl-area").show();
            } else if ($scope.ViewName == "S3B") {
                $scope.isQueue = 0;
                $("#duration-area").show();
                $("#sub-heading-helper").text("Please set the business schedule for each service and staff")
                $("#duration-helper").text("System will divide your business hours into booking sessions.")
                $("#schedule-name-helper").text("Business hours");
                $("#staff-ddl-area").show();
            }
            else if ($scope.ViewName == "S3D") {
                $scope.isQueue = 0;
                $("#duration-area").show();
                $("#sub-heading-helper").text("Please set the business schedule for each service and location")
                $("#duration-helper").text("System will divide your business hours into booking sessions.")
                $("#schedule-name-helper").text("Business hours");
                $("#staff-ddl-area").hide();
            }
            else if ($scope.ViewName == "S3E") {
                $scope.isQueue = 0;
                $("#duration-area").show();
                $("#sub-heading-helper").text("Please set the business schedule for each service and location")
                $("#duration-helper").text("")
                $("#schedule-name-helper").text("Business hours");
                $("#staff-ddl-area").hide();
            }
            else if ($scope.ViewName == "S3F") {
                $scope.isQueue = 1;
                bindQueueSchedule();
            }
            else if ($scope.ViewName == "S3G") {
                $scope.isQueue = 0;
                $("#duration-area").hide();
                $("#sub-heading-helper").text("")
                $("#duration-helper").text("")
                $("#schedule-name-helper").text("Class schedule");
                $("#staff-ddl-area").hide();
            }
            else if ($scope.ViewName == "S3H") {
                $scope.isQueue = 2;
                bindSessionSchedule();
            }
            $scope.$apply();

        }

        $scope.addFormElement = function (abbr, startTime = "", endTime = "") {
            let id = getMaxId(abbr);
            console.log($scope.scheduleList[abbr]);

            if ($scope.scheduleList[abbr].length >= 5) {
                notifierService.notifyMessage("error", "Limit Reached!", "Can not add more than 5 slots.")
                return false;
            }

            $scope.scheduleList[abbr].push({ "Id": id, "start": startTime, "end": endTime });

            $("#elements-row-" + abbr).append(`<div class="schedular-element form-element"  data-element-id="SCH_${id}">
                                        <div>
                                            ${(abbr == "Mon") ? "<b>From</b>" : ""}
                                            <input type="time" class="form-control" id="schedular_From_${abbr}"  onchange="angular.element(this).scope().SetFromtime('${abbr}')"   name="form-time-input" data-input-day="${abbr}" value="${startTime}" data-input-type="start" data-input-id="${id}" />
                                        </div>
                                        <div> <b>--</b> </div>
                                        <div>
                                            ${(abbr == "Mon") ? "<b>To</b>" : ""}
                                            <input type="time" class="form-control" id="schedular_To_${abbr}" name="form-time-input" data-input-day="${abbr}" value="${endTime}" data-input-type="end" data-input-id="${id}" />
                                        </div>
                                        <div class="delete-element">
                                            <button class="btn btn-primary" onclick="angular.element(this).scope().deleteFormElement('${abbr}', ${id})"><i class="fa fa-times" aria-hidden="true"></i></button>
                                        </div>
                                    </div>`);
        }

        $scope.executeScheduleList = function () {
            let dayList = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
            dayList.forEach(abbr => {
                $scope.scheduleList[abbr].forEach(evt => {
                    $("#elements-row-" + abbr).append(`<div class="schedular-element form-element"  data-element-id="SCH_${evt.Id}">
                                        <div>
                                            ${(abbr == "Mon") ? "<b>From</b>" : ""}
                                            <input type="time" class="form-control" name="form-time-input"  data-input-day="${abbr}" value="${evt.start}" data-input-type="start" data-input-id="${evt.Id}" />
                                        </div>
                                        <div> <b>--</b> </div>
                                        <div>
                                            ${(abbr == "Mon") ? "<b>To</b>" : ""}
                                            <input type="time" class="form-control" name="form-time-input" data-input-day="${abbr}" value="${evt.end}" data-input-type="end" data-input-id="${evt.Id}" />
                                        </div>
                                        <div class="delete-element">
                                            <button class="btn btn-primary" onclick="angular.element(this).scope().deleteFormElement('${abbr}', ${evt.Id})"><i class="fa fa-times" aria-hidden="true"></i></button>
                                        </div>
                                    </div>`);
                })

            })


        }

        $scope.deleteFormElement = function (abbr, id) {
            if ($scope.scheduleList[abbr].length <= 1) {
                //notifierService.notifyMessage("error", "Warning", "Can not delete all slots!");
                $(`[data-input-day="${abbr}"][data-input-type="start"][data-input-id="${id}"]`).val('');
                $(`[data-input-day="${abbr}"][data-input-type="end"][data-input-id="${id}"]`).val('');
                return false;
            }

            $scope.scheduleList[abbr].splice($scope.scheduleList[abbr].findIndex(x => x.Id == id), 1);
            $("#elements-row-" + abbr + " .form-element[data-element-id=SCH_" + id + "]").remove();

        }

        $scope.SetFromtime = function (abbr) {

            if ($scope.serviceDetails != null) {
                var fromTime = $("#schedular_From_" + abbr).val();
                var min = $scope.serviceDetails.DURATION_FIELD;
                let endTime = moment(fromTime, "HH:mm").add(min, 'minutes').format("HH:mm");
                $("#schedular_To_" + abbr).val(endTime);
                $scope.scheduleList[abbr].find(x => x.Id == 1)['end'] = endTime;
                $scope.scheduleList[abbr].find(x => x.Id == 1).IsOverlapped = false;

            }
            else {
                alert("Please select Course / Service !");

            }

        }



        function getMaxId(abbr) {
            $scope.scheduleList[abbr];

            let maxValue = 0;

            if ($scope.scheduleList[abbr].length > 0) {
                $scope.scheduleList[abbr].forEach(x => {
                    if (x => x.Id > maxValue) maxValue = x.Id;
                });
            }

            return parseInt(maxValue) + 1;
        }



        $scope.validateSchedularForm = function () {
            let finalStatus = true;

            if ($scope.ViewName == "S3A" || $scope.ViewName == "S3G") {
                if ($("#SCH_ACTIVITY option:selected").val() == "-1") {
                    $("#SCH_ACTIVITY_ERROR").show();
                    finalStatus = false;
                } else {
                    $("#SCH_ACTIVITY_ERROR").hide();
                }
            }

            let arr = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

            let slotError = true;

            arr.forEach(x => {
                let data = $scope.scheduleList[x];

                data.forEach(y => {
                    if (y.start != "" && y.end != "" && y.start != null && y.end != null) {
                        slotError = false;
                    }
                });
            })

            if (slotError) {
                $("#SCH_SLOT_ERROR").show();
                finalStatus = false;
            } else {
                $("#SCH_SLOT_ERROR").hide();
            }

            if ($("#SCH_FROM_DATE").val() == "") {
                $("#SCH_FROM_DATE_ERROR").show();
                finalStatus = false;
            } else {
                $("#SCH_FROM_DATE_ERROR").hide();
            }

            if ($("#SCH_TO_DATE").val() == "") {
                $("#SCH_TO_DATE_ERROR").show();
                finalStatus = false;
            } else {
                $("#SCH_TO_DATE_ERROR").hide();
            }

            return finalStatus
        }

        $(document).on("change", "input[name=form-time-input]", function () {           
            let type = $(this).attr("data-input-type");
            let id = $(this).attr("data-input-id");
            let day = $(this).attr("data-input-day");
            let val = this.value;

            $scope.scheduleList[day].find(x => x.Id == id)[type] = val;
            $scope.scheduleList[day].find(x => x.Id == id).IsOverlapped = false;

            $("div[data-element-id=SCH_" + id + "]").removeClass("error")

        })

        $scope.saveSchedularForm = function (isCopy = false) {

            var data = {
                Id: $scope.SchedularId,
                COMPANY_CODE: localStorage.getItem("COMPANY_CODE"),
                CALENDAR_CODE: localStorage.getItem("CALENDAR_CODE"),
                SCH__NAME: "",
                SCH_LOCATION: $("#SCH_LOCATION option:selected").val(),
                SCH_ACTIVITY: $("#SCH_ACTIVITY option:selected").val(),
                SCH_RESOURCE: $("#SCH_RESOURCE option:selected").val(),
                SCH_MEDIUM: "ZOOM",
                DURATION_FIELD: $("#SCH_SESSION_DURATION").val(),
                REST_PERIOD_BETWEEN_SESSION: $("#SCH_REST_PERIOD").val(),
                MAXIMUM_NO_OF_PARTICIPANTS: $("#SCH_CAPACITY").val(),
                SCH_DESCRIPTION: "",
                SCH_FROM_DATE: $("#SCH_FROM_DATE").val(),
                SCH_TO_DATE: $("#SCH_TO_DATE").val(),
                SCH_ALTERNATIVE_WEEK: $("#SCH_ALTERNATE_WEEK option:selected").val(),
                IF_SLOT_EXIST: "SKIP",
                IF_SLOT_DOES_NOT_EXIST: "INSERT",
                table: $scope.scheduleList,
                CREATION_TYPE: "AUTOMATIC",
                DOWNLOADABLE_ATTACHMENT: $scope.DOWNLOADABLE_ATTACHMENT,
                DOWNLOAD_FILE_LIST: $scope.DOWNLOAD_FILE_LIST,
                IS_UPLOAD_REQUIRED: $scope.IS_UPLOAD_REQUIRED,
                UPLOAD_TIME: $scope.UPLOAD_TIME
            }
            
            if ($scope.validateSchedularForm() && $scope.validateForm('DOWNLOADABLE_ATTACHMENT')) {
                //data = JSON.stringify(data);

                if ($scope.ViewName == "S3D" || $scope.ViewName == "S3E" || $scope.ViewName == "S3G") {
                    data.SCH_RESOURCE = -1;
                }

                if ($scope.ViewName == "S3H") {
                    data.SCHEDULAR_TYPE = "QUEUE_2";
                } else if ($scope.ViewName == "S3F") {
                    data.SCHEDULAR_TYPE = "QUEUE_1";
                } else {
                    data.SCHEDULAR_TYPE = "CALENDAR";
                }
                $rootScope.$emit("ShowLoading");
                $('#final-submit-button').prop('disabled', true);
             
               
                adminService.postAsync(((isCopy) ? '/Calendar/CopyToNewSchedule' : '/Calendar/AddSchedule/'), { dataList: [data] }).then(function (res) {
                    if (!res.data.Status) {
                        $rootScope.$emit("HideLoading");
                        $('#final-submit-button').prop('disabled', false);

                        let buttonsWrap = {
                            confirm: "Ok"
                        }

                        if (res.data.Code == 1001) {
                            buttonsWrap = {
                                confirm: "Upgrade Subscription",
                                cancel: "Cancel"
                            }
                        }

                        swal({
                            icon: "error",
                            title: "Error",
                            text: res.data.Message,
                            buttons: buttonsWrap
                        }).then(function (swalCheck) {
                            //debugger;

                            if (res.data.Code == 1001 && swalCheck) {
                                window.location.href = '/BusinessAdmin/SubscriptionPlan';
                            }

                            if (res.data.Message == "Slots Overlaping!") {
                                let arr = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

                                arr.forEach(x => {
                                    let data = res.data.Data.Data.table[x];

                                    data.forEach(y => {
                                        if (y.IsOverlapped == "true") {
                                            $("#elements-row-" + x + " div[data-element-id=SCH_" + y.Id + "]").addClass("error")
                                        } else {
                                            $("#elements-row-" + x + " div[data-element-id=SCH_" + y.Id + "]").removeClass("error")
                                        }
                                    });
                                })
                            }
                        });

                    } else {
                        swal({
                            icon: "success",
                            title: "Success",
                            text: res.data.Message
                        }).then(function (check) {
                            $scope.SchedularId = 0;
                            window.location.replace("/calendar/index#/calender/2305");
                        })
                        $rootScope.$emit("HideLoading");
                        $('#final-submit-button').prop('disabled', false);
                        //window.location.reload();
                    }

                }, function (err) {
                    $rootScope.$emit("HideLoading");
                    $('#final-submit-button').prop('disabled', false);
                    alert("something went wrong!!");
                });
            } else {
                $rootScope.$emit("HideLoading");
                $('#final-submit-button').prop('disabled', false);
                alert("Please recheck the form");
            }


        }

        $scope.deleteSchedule = function () {
            swal({
                icon: "warning",
                title: "Comfirm delete!",
                text: "Deleting the schedule will also delete all the slots which have 0 bookings.\nAre you sure to delete the schedule?",
                buttons: {
                    confirm: "Yes",
                    cancel: "No"
                }
            }).then(function (check) {
                if (check) {
                    adminService.postAsync('/Calendar/DeleteSchedule/', { ScheduleId: $scope.SchedularId }).then(function (res) {
                        if (!res.data.Status) {
                            swal({
                                icon: "error",
                                title: "Error",
                                text: res.data.Message
                            }).then(function () {

                            });

                        } else {
                            swal({
                                icon: "success",
                                title: "Deleted Sucessfully",
                                text: res.data.Message
                            }).then(function () {
                                window.location.replace("/calendar/index#/calendar/schedular-form-table/2311");
                            });
                        }

                    }, function (err) {
                        alert("something went wrong!!");
                    });
                }
            })


        }

        $scope.copyToNewSchedule = function () {
            swal({
                icon: "warning",
                title: "Comfirm Copy?",
                text: "Are you sure to create a copy schedule?",
                buttons: {
                    confirm: "Yes",
                    cancel: "No"
                }
            }).then(function (check) {
                if (check) {
                    $state.go("schedular_form_copy", { Id: $stateParams.Id, operation:"copy" });
                }
            })


        }



        //



        $(document).on("change", "#exampleFormControlSelect1", function () {
            addQueueRow();
        });

        $(document).on("change", "#exampleFormControlSelect2", function () {
            addSessionRow();
        });

        function bindQueueSchedule() {
            $(document).on("change paste", "#queue-schedular-form-section #booking-queue-table tbody input, select", function () {

                let name = ($(this).attr("type") == "radio") ? $(this).attr("name").split("-") : $(this).attr("id").split("-");

                queueList.find(x => x.rowId == name[1])[name[0]] = this.value;

            });

            $(document).on("change paste", "#queue-schedular-form-section #booking-session-table tbody input, select", function () {

                let name = ($(this).attr("type") == "radio") ? $(this).attr("name").split("-") : $(this).attr("id").split("-");

                sessionList.find(x => x.rowId == name[1])[name[0]] = this.value;

            });

            var data = getQueueAndSession(localStorage.getItem("COMPANY_CODE"), localStorage.getItem("CALENDAR_CODE"));

            if (!data.Status) {
                addQueueRow();
                addSessionRow();
                return;
            } else {
                var response = data.Data;

                let queue = response.queue
                //debugger;
                let session = response.session

                if (queue.length > 0) {
                    $("#exampleFormControlSelect1").val(queue.length);
                    for (var i = 0; i < queue.length; i++) {
                        addQueueRow(queue[i]);
                    }
                } else {
                    addQueueRow();
                }

                if (session.length) {
                    $("#exampleFormControlSelect2").val(session.length);
                    for (var i = 0; i < session.length; i++) {
                        addSessionRow(session[i]);
                    }
                } else {
                    addSessionRow();
                }
            }

        }

        function bindSessionSchedule() {

        }




        $scope.AddQueueSession = function () {
            //debugger;
            // add validations
            if (true) {
                $.ajax({
                    url: "/Calendar/AddQueueSession/",
                    method: "POST",
                    data: {
                        data: {
                            "QueueList": queueList,
                            "SessionList": sessionList
                        },
                        ScheduleId: null
                    },
                    success: function (response) {
                        if (!response.Status) {
                            swal({
                                icon: "error",
                                title: "Error",
                                text: response.Message
                            });
                        } else {
                            swal({
                                icon: "success",
                                title: "Success",
                                text: "Queue and session updated/created successfully!"
                            }).then(function (check) {
                                window.location.replace("/calendar/index#/queue-manager");
                            });
                        }
                    }
                })


            }
        }

        function addQueueRow(dataElement = null) {
            let binderString = "";

            if (dataElement != null) {
                let queueElement = {
                    Id: dataElement.Id,
                    rowId: dataElement.Id,
                    QUEUE_NAME: dataElement.QUEUE_NAME,
                    QUEUE_PREFIX: dataElement.QUEUE_PREFIX,
                    QUEUE_START_NUMBER: dataElement.QUEUE_START_NUMBER,
                    QUEUE_END_NUMBER: dataElement.QUEUE_END_NUMBER,
                    QUEUE_RESET_NUMBER: dataElement.QUEUE_RESET_NUMBER,
                    QUEUE_TYPE: "RESTAURANT",
                    CALENDAR_CODE: createdCalendarCode,
                    COMPANY_CODE: createdCompanyCode
                };

                queueList.push(queueElement);

                binderString += `<tr id="queue-table-row-${queueElement.rowId}">
                                                    <td>
                                                        <input type="text" class="form-control" id="QUEUE_NAME-${queueElement.Id}" value="${queueElement.QUEUE_NAME}"/>
                                                    </td>
                                                    <td>
                                                        <input type="text" class="form-control" id="QUEUE_PREFIX-${queueElement.Id}" value="${queueElement.QUEUE_PREFIX}"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <input type="number" class="form-control" id="QUEUE_START_NUMBER-${queueElement.Id}"  value="${queueElement.QUEUE_START_NUMBER}" min="0"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <input type="number" class="form-control" id="QUEUE_END_NUMBER-${queueElement.Id}"  value="${queueElement.QUEUE_END_NUMBER}"/>
                                                    </td>
                                                    <td style="width:160px;">
                                                        <select class="form-control" id="QUEUE_RESET_NUMBER-${queueElement.Id}" value="${queueElement.QUEUE_RESET_NUMBER}">
                                                            <option value="AFTER SESSION">After Session</option>
                                                            <option value="PER DAY">Per Day</option>
                                                            <option value="PER MONTH">Per Month</option>
                                                            <option value="NO RESET">No Reset</option>
                                                        </select>
                                                    </td>
                                                </tr>`;
            } else {
                let rowCount = parseInt($("#exampleFormControlSelect1 option:selected").val());
                //debugger;
                if (isNaN(rowCount)) {
                    $("#exampleFormControlSelect1").val("1")
                    rowCount = 1;
                }

                rowCount = (rowCount > 5) ? 5 : rowCount;

                if (rowCount < queueList.length) {
                    swal({
                        icon: "warning",
                        title: "Warning",
                        text: "Already Sesion can not be removed",
                        confirm: "Ok"
                    }).then(function (check) {
                        if (check) {
                            //debugger;
                            let elementsToDelete = queueList.length - rowCount;
                            for (var i = 0; i < elementsToDelete; i++) {
                                if (queueList[queueList.length - 1].Id == undefined || queueList[queueList.length - 1].Id == null) {
                                    $("#queue-table-row-" + queueList[queueList.length - 1].rowId).remove();
                                    queueList.pop();
                                }
                            }

                        }
                    })
                } else {
                    let counter = rowCount - queueList.length;
                    for (var i = 0; i < counter; i++) {
                        let queueElement = {
                            Id: null,
                            rowId: (queueList.length == 0) ? 1 : parseInt(queueList[queueList.length - 1].rowId) + 1,
                            QUEUE_NAME: "",
                            QUEUE_PREFIX: "",
                            QUEUE_START_NUMBER: "1",
                            QUEUE_END_NUMBER: "100",
                            QUEUE_RESET_NUMBER: "AFTER SESSION",
                            CALENDAR_CODE: createdCalendarCode,
                            COMPANY_CODE: createdCompanyCode
                        };

                        queueList.push(queueElement);

                        binderString += `<tr id="queue-table-row-${queueElement.rowId}">
                                                    <td>
                                                        <input type="text" class="form-control" id="QUEUE_NAME-${queueElement.rowId}" value="${queueElement.QUEUE_NAME}"/>
                                                    </td>
                                                    <td>
                                                        <input type="text" class="form-control" id="QUEUE_PREFIX-${queueElement.rowId}" value="${queueElement.QUEUE_PREFIX}"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <input type="number" class="form-control" id="QUEUE_START_NUMBER-${queueElement.rowId}"  value="${queueElement.QUEUE_START_NUMBER}" min="0"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <input type="number" class="form-control" id="QUEUE_END_NUMBER-${queueElement.rowId}"  value="${queueElement.QUEUE_END_NUMBER}"/>
                                                    </td>
                                                    <td style="width:160px;">
                                                        <select class="form-control" id="QUEUE_RESET_NUMBER-${queueElement.rowId}">
                                                            <option selected value="AFTER SESSION">After Session</option>
                                                            <option value="PER DAY">Per Day</option>
                                                            <option value="PER MONTH">Per Month</option>
                                                            <option value="NO RESET">No Reset</option>
                                                        </select>
                                                    </td>
                                                </tr>`;
                    }
                }



            }

            $("#queue-schedular-form-section #booking-queue-table tbody").append(binderString);
        }

        function addSessionRow(dataElement = null) {
            let binderString = "";

            if (dataElement != null) {
                let sessionElement = {
                    Id: dataElement.Id,
                    rowId: dataElement.Id,
                    SESSION_NAME: dataElement.SESSION_NAME,
                    SESSION_START_TIME: dataElement.SESSION_START_TIME,
                    SESSION_END_TIME: dataElement.SESSION_END_TIME,
                    TICKETING_TYPE: dataElement.TICKETING_TYPE,
                    QUEUE_OPEN_TIME: dataElement.QUEUE_OPEN_TIME,
                    CALENDAR_CODE: createdCalendarCode,
                    COMPANY_CODE: createdCompanyCode
                };

                sessionList.push(sessionElement);

                binderString += `<tr id="session-table-row-${sessionElement.rowId}">
                                                    <td>
                                                        <input type="text" class="form-control" id="SESSION_NAME-${dataElement.Id}" value="${sessionElement.SESSION_NAME}"/>
                                                    </td>
                                                    <td>
                                                        <input type="time" class="form-control" id="SESSION_START_TIME-${dataElement.Id}" value="${sessionElement.SESSION_START_TIME.substring(11, sessionElement.SESSION_START_TIME.length)}"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <input type="time" class="form-control" id="SESSION_END_TIME-${dataElement.Id}" value="${sessionElement.SESSION_END_TIME.substring(11, sessionElement.SESSION_START_TIME.length)}"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <div class="booking_queue_radio">
                                                            <input type="radio" name="TICKETING_TYPE-${dataElement.Id}" id="TICKETING_TYPE-Auto-${dataElement.Id}" value="Auto" ${(sessionElement.TICKETING_TYPE == "Auto") ? "checked" : ""}>
                                                            <label for="TICKETING_TYPE-Auto-${dataElement.Id}">Auto</label>
                                                            <input type="radio" name="TICKETING_TYPE-${dataElement.Id}" id="TICKETING_TYPE-Manual-${dataElement.Id}" value="Manual" ${(sessionElement.TICKETING_TYPE == "Auto") ? "checked" : ""}>
                                                            <label for="TICKETING_TYPE-Manual-${dataElement.Id}">Manual</label>
                                                        </div>
                                                    </td>
                                                    <td style="width:160px;">
                                                        <input type="time" class="form-control" id="QUEUE_OPEN_TIME-${dataElement.Id}" value="${sessionElement.QUEUE_OPEN_TIME}"/>
                                                    </td>
                                                </tr>`;
            } else {
                let rowCount = parseInt($("#exampleFormControlSelect2 option:selected").val());

                rowCount = (rowCount > 5) ? 5 : rowCount;

                if (rowCount < sessionList.length) {
                    swal({
                        icon: "warning",
                        title: "Warning",
                        text: "Already Sesion can not be removed",
                        confirm: "Ok"
                    }).then(function (check) {
                        if (check) {
                            let elementsToDelete = sessionList.length - rowCount;
                            for (var i = 0; i < elementsToDelete; i++) {
                                if (sessionList[sessionList.length - 1].Id == undefined || sessionList[sessionList.length - 1].Id == null) {
                                    $("#session-table-row-" + sessionList[sessionList.length - 1].rowId).remove();
                                    sessionList.pop();
                                }

                            }

                        }
                    })
                } else {
                    let counter = rowCount - sessionList.length;
                    for (var i = 0; i < counter; i++) {

                        let sessionElement = {
                            Id: null,
                            rowId: (sessionList.length == 0) ? 1 : parseInt(sessionList[sessionList.length - 1].rowId) + 1,
                            SESSION_NAME: "",
                            SESSION_START_TIME: "",
                            SESSION_END_TIME: "",
                            TICKETING_TYPE: "Auto",
                            QUEUE_OPEN_TIME: "",
                            CALENDAR_CODE: createdCalendarCode,
                            COMPANY_CODE: createdCompanyCode,
                        };

                        sessionList.push(sessionElement);

                        binderString += `<tr id="session-table-row-${sessionElement.rowId}">
                                                    <td>
                                                        <input type="text" class="form-control" id="SESSION_NAME-${sessionElement.rowId}" value="${sessionElement.SESSION_NAME}"/>
                                                    </td>
                                                    <td>
                                                        <input type="time" class="form-control" id="SESSION_START_TIME-${sessionElement.rowId}" value="${sessionElement.SESSION_START_TIME}"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <input type="time" class="form-control" id="SESSION_END_TIME-${sessionElement.rowId}" value="${sessionElement.SESSION_END_TIME}"/>
                                                    </td>
                                                    <td style="width:100px;">
                                                        <div class="booking_queue_radio">
                                                            <input type="radio" name="TICKETING_TYPE-${sessionElement.rowId}" id="TICKETING_TYPE-Auto-${sessionElement.rowId}" value="Auto" ${(sessionElement.TICKETING_TYPE == "Auto") ? "checked" : ""}>
                                                            <label for="TICKETING_TYPE-Auto-${sessionElement.rowId}">Auto</label>
                                                            <input type="radio" name="TICKETING_TYPE-${sessionElement.rowId}" id="TICKETING_TYPE-Manual-${sessionElement.rowId}" value="Manual" ${(sessionElement.TICKETING_TYPE == "Manual") ? "checked" : ""}>
                                                            <label for="TICKETING_TYPE-Manual-${sessionElement.rowId}">Manual</label>
                                                        </div>
                                                    </td>
                                                    <td style="width:160px;">
                                                        <input type="time" class="form-control" id="QUEUE_OPEN_TIME-${sessionElement.rowId}" value="${sessionElement.QUEUE_OPEN_TIME}"/>
                                                    </td>
                                                </tr>`;
                    }
                }



                //$("#booking-session-table tbody").empty();
            }

            $("#booking-session-table tbody").append(binderString);
        }

        $scope.BindSessionsByService = function () {
            let serviceId = $("#SCH_ACTIVITY option:selected").val();
            if (serviceId == "-1") {
                $scope.serviceDetails = null;
            } else {
                $scope.serviceDetails = $scope.serviceList.find(x => x.Id == serviceId);
            }
            $rootScope.safeApply();
        }

        $scope.createSessions = function (day = null) {
           
            //debugger;
            //if ($scope.serviceDetails != null && !(localStorage.getItem("CALENDAR_CATEGORY_ID") == "2" && localStorage.getItem("CALENDAR_TYPE") == "3") && !(localStorage.getItem("CALENDAR_CATEGORY_ID") == "2" && localStorage.getItem("CALENDAR_TYPE") == "1")) {
            if ($scope.serviceDetails != null) {
                let tempList = $scope.scheduleList[day];

                if (tempList[tempList.length - 1].start != "" && tempList[tempList.length - 1].end != "") {
                    if (tempList.length < 5) {
                        let startTime = moment(tempList[tempList.length - 1].end, "HH:mm").add($scope.serviceDetails.REST_PERIOD_BETWEEN_SESSION, 'minutes').format("HH:mm");
                        let endTime = moment(startTime, "HH:mm").add($scope.serviceDetails.DURATION_FIELD, 'minutes').format("HH:mm");
                        $scope.addFormElement(day, startTime, endTime);
                    } else {
                        notifierService.notifyMessage("error", "Limit Reached!", "Can not add more than 5 slots.");
                        return false;
                    }
                } else {
                    notifierService.notifyMessage("error", "Warning", "Add start and end time of previous slot.");
                    return false;
                }
            } else {
                alert("Please select Course / Service !");
               // $scope.addFormElement(day);
            }





        }

        /* copy slots */

        $scope.copyslots = function () {
            if ($('#copy_slots_cheb').is(":checked")) {
                //debugger;
                let start = [];
                let end = [];
                $('[data-input-day="Mon"][data-input-type="start"][data-input-id]').each(function (index, el) {
                    start.push({ index: $(el).data("input-id"), value: $(el).val() });
                });
                $('[data-input-day="Mon"][data-input-type="end"][data-input-id]').each(function (index, el) {
                    end.push({ index: $(el).data("input-id"), value: $(el).val() });
                });
                // $scope.scheduleList

                $.each($scope.scheduleList, function (value) {
                    if (value != "Mon") {
                        start.forEach((x, index) => {
                            if ($(`[data-input-day="${value}"][data-input-type="start"][data-input-id="${x.index}"]`).length == 0) {
                                $scope.addFormElement(value);
                            }

                            $(`[data-input-day="${value}"][data-input-type="start"][data-input-id="${x.index}"]`).val(x.value);
                            $scope.scheduleList[value].find(y => y.Id == x.index)["start"] = x.value;
                            $(`[data-input-day="${value}"][data-input-type="end"][data-input-id="${x.index}"]`).val(end[index].value);
                            $scope.scheduleList[value].find(y => y.Id == x.index)["end"] = end[index].value;
                        });
                    }
                });

            }
        }


        // add file upload code 02-04-24 developer deepak

        $scope.validateForm = function (_fileInput, isrequired = false, isEvent = false) {
            var fileInput = document.getElementById(_fileInput);
            var fileError = document.getElementById((isEvent ? "fileError2" : "fileError"));
            var EventUploadBtn = $((isEvent ? "#EventUploadBtn2" : "#EventUploadBtn"));
            var allowedExtensions = ['image/jpeg', 'image/png', 'application/pdf', 'application/msword', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', 'application/vnd.ms-excel', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'];
            var maxSize = 5 * 1024 * 1024; // 5MB
            if (fileInput.files.length === 0 && isrequired) {
                fileError.textContent = 'Please select a file.';
                EventUploadBtn.attr("disabled", "disabled");
                EventUploadBtn.addClass("disabled");
                return false;
            }

            for (var i = 0; i < fileInput.files.length; i++) {
                if (!allowedExtensions.includes(fileInput.files[i].type)) {
                    fileError.textContent = 'Invalid file type. Allowed types are: image, PDF, Word document, Excel.';
                    EventUploadBtn.attr("disabled", "disabled");
                    EventUploadBtn.addClass("disabled");
                    return false;
                }

                var fileSize = fileInput.files[i].size; // in bytes


                if (fileSize > maxSize) {
                    fileError.textContent = 'File size exceeds the maximum limit of 5MB.';
                    return;
                }
            }

            EventUploadBtn.removeAttr("disabled");
            EventUploadBtn.removeClass("disabled");
            fileError.textContent = '';
            return true;
        }


        $scope.uploadFiles = function (isEvent = false) {

            let inputfileName = isEvent ? "SELECT_DOWNLOADABLE_ATTACHMENT" : "DOWNLOADABLE_ATTACHMENT";

            var fileInput = $('#' + inputfileName)[0].files;



            if ($scope.validateForm(inputfileName, true, isEvent)) {
                var formData = new FormData();
                $.each(fileInput, function (key, value) {
                    formData.append('files', value);
                });

                // You can add additional form fields here if needed
                formData.append('clrcode', localStorage.getItem("CALENDAR_CODE"));
                if (isEvent) {
                    formData.append('eventid', $scope.selectEventDetails.Id);
                } else {
                    formData.append('eventid', '');
                }


                // AJAX post request
                $.ajax({
                    url: BASE_URL + 'UserAdmin/UploadDownloadAttachment',
                    type: 'POST',
                    data: formData,
                    processData: false,
                    contentType: false,
                    success: function (response) {
                        if (response.Status) {
                            notifierService.notifyMessage('success', 'Calender', 'File Uploaded Successfully');
                            if (!isEvent) {
                                $scope.DOWNLOADABLE_ATTACHMENT_FILES = response.Data;
                                $rootScope.safeApply();
                                let filepaths = response.Data.map(x => x.path).join(",");
                                $scope.DOWNLOADABLE_ATTACHMENT = filepaths;
                                $scope.DOWNLOAD_FILE_LIST = JSON.stringify(response.Data);
                            } else {

                                $scope.DOWNLOADABLE_ATTACHMENT_FILES = response.Data;
                                $rootScope.safeApply();
                                let filepaths = response.Data.map(x => x.path).join(",");
                                $scope.DOWNLOADABLE_ATTACHMENT = filepaths;
                                $scope.DOWNLOAD_FILE_LIST = JSON.stringify(response.Data);
                            }



                            $('#' + inputfileName).val(null);
                            var EventUploadBtn = $('#EventUploadBtn,#EventUploadBtn2');
                            EventUploadBtn.attr("disabled", "disabled");
                            EventUploadBtn.addClass("disabled");
                        } else {
                            alert(response.Message);
                        }
                        // Handle successful upload
                    },
                    error: function (xhr, status, error) {
                        console.error('Upload failed: ' + error);
                        // Handle upload failure
                    }
                });
            }
        }

        function uploadfilesDelete(filePath, eventid = '', downloadable_attachment = '', download_file_list = '') {
            var formData = new FormData();
            formData.append("filePath", filePath);
            formData.append("eventid", eventid);
            formData.append("downloadable_attachment", downloadable_attachment);
            formData.append("download_file_list", download_file_list);

            $.ajax({
                url: BASE_URL + 'UserAdmin/DeleteEventUploadFiles',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false,
                success: function (response) {
                    if (response.Status) {
                        $(".calendar").fullCalendar('refetchEvents');
                        notifierService.notifyMessage('success', 'Calender', 'File Deleted Successfully');
                    } else {
                        alert(response.Message);
                    }
                    // Handle successful upload
                },
                error: function (xhr, status, error) {
                    console.error('delete failed: ' + error);
                    // Handle upload failure
                }
            });

        }



        $scope.removeFiles = function (index) {

            if (!confirm("Are you sure delete this file?")) {
                return;
            }
            if ($scope.DOWNLOADABLE_ATTACHMENT_FILES.length > index) {
                let filepath = $scope.DOWNLOADABLE_ATTACHMENT_FILES[index].path;
                $scope.DOWNLOADABLE_ATTACHMENT_FILES.splice(index, 1);
                $scope.DOWNLOAD_FILE_LIST = JSON.stringify($scope.DOWNLOADABLE_ATTACHMENT_FILES);
                $scope.DOWNLOADABLE_ATTACHMENT = $scope.DOWNLOADABLE_ATTACHMENT_FILES.map(x => x.path).join(",");
                uploadfilesDelete(filepath);
            }
        }

        $scope.changeUploadFileType = function (isEvent) {
            if (isEvent) {
                let DOWNLOADABLE_ATTACHMENT_FILES = $scope.DOWNLOADABLE_ATTACHMENT_FILES;
                let eventId = $scope.Id;
                let DOWNLOAD_FILE_LIST = JSON.stringify(DOWNLOADABLE_ATTACHMENT_FILES);
                $scope.DOWNLOAD_FILE_LIST = DOWNLOAD_FILE_LIST;
                var formData = new FormData();
                formData.append("field", "DOWNLOAD_FILE_LIST");
                formData.append("value", DOWNLOAD_FILE_LIST);
                formData.append("eventid", eventId);
                updateOtherFields(formData);
            } else {
                let DOWNLOADABLE_ATTACHMENT_FILES = $scope.DOWNLOADABLE_ATTACHMENT_FILES;
                let DOWNLOAD_FILE_LIST = JSON.stringify(DOWNLOADABLE_ATTACHMENT_FILES);
                $scope.DOWNLOAD_FILE_LIST = DOWNLOAD_FILE_LIST;
            }
        }

        $scope.openPopupForm = function (formid) {
            $scope.renderAdditionalDetailsForm(formid);
        }

        //var myModal = new bootstrap.Modal(document.getElementById('staticBackdrop'), {
        //    keyboard: false
        //});
        $scope.oldFormId = "customFormNew";
        $scope.customFormNew = "customFormNew";
        function newformIdgenerate() {
            //let newId = "customFormNew" + create_UUID();
            //$('#' + $scope.oldFormId).attr('id', newId);
            //$scope.oldFormId = newId;
            //$scope.customFormNew = newId;
        }
        $scope.openFormPopup = function (formid) {
            $scope.showPopupForm = false; 
            dataList = [];
            setTimeout(function () {
                $scope.htmlContentData = "";
                $rootScope.safeApply();
            }, 500);
            
            
           
            setTimeout(function () {
                newformIdgenerate();
                $scope.renderAdditionalDetailsForm(formid);
            }, 500);

            $timeout(function () {
                var dialog = $ngBootbox.customDialog({
                    templateUrl: 'myform.html',
                    scope: $scope,
                    title: '',
                    size: "large"
                    //  buttons: $scope.customDialogButtons
                });
                debugger;
            }, 200);

           // myModal.show();
        }
        $scope.renderAdditionalDetailsForm = function (formid) {

            $scope.entryFormId = formid;
            $.ajax({
                url: "/FormAPI/ManageForm",
                method: "POST",
                async: false,
                data: {
                    data: {
                        action: 7,
                        formId: formid
                    }
                },
                success: function (response) {
                    if (response.length > 0) {

                        var data = JSON.parse(JSON.parse(response[0].fields)["Page 1"]);
                        $scope.importFormSettings = response[0];

                        let dataModel = {
                            CALENDAR_CODE: localStorage.getItem('CALENDAR_CODE'),
                            COMPANY_CODE: localStorage.getItem('COMPANY_CODE')
                        };
                        
                        $scope.htmlContentData = $scope.importFormSettings.formContentHTMLTemp;
                        $rootScope.safeApply();

                        setTimeout(function () {
                            customEntryElementsValidation();
                            var dataModelList = $('#' + $scope.customFormNew).serializeArray().map(x => x.name);
                            dataModelList.forEach(x => {
                                if (!data.find(y => y.name == x && y.required == true)) {
                                    $(`#${$scope.customFormNew} .border-${x}`).hide();
                                } else {
                                    //if ($(`#customFormNew .border-${x}`).hasClass("col-sm-4") || $(`#customFormNew .border-${x}`).hasClass("col-sm-6")) {

                                    //}
                                    $(`#${$scope.customFormNew} .border-${x}`).addClass("col-sm-12");
                                }
                                if (dataModel[x]) {
                                    $(`#${$scope.customFormNew} input[name=${x}]`).val(dataModel[x]);
                                }
                            });
                            $scope.showPopupForm = true;
                            $rootScope.safeApply();
                        }, 500);

                    }


                },
                error: function (error) {

                }
            })
        }

        $scope.existButtonFunc = function () {
            $('button.bootbox-close-button').click();
            //myModal.toggle();
        }

        function customEntryElementsValidation() {
            // imageless captcha varification
            var $submit = $('#' + $scope.customFormNew).find('button.btn[type="submit"]');
            // $submit.attr('disabled', 'disabled'); $submit.addClass('disabled');
            $(document).on('keyup', 'input.cp_text',
                function () {
                    imagelessCaptchaVerification($(this), $submit);
                });
            var newWindow = null, validationCount = 0, validattfrm = '';
            $(document).on('click', '.btn-edit', function (e) {
                //$('.btn-edit').click(function (e){
                e.preventDefault();
                $('#FormBody .form-group select,input[type=text],input[type=number],textarea').removeAttr('readonly');
                $('#FormBody .form-group select,input[type=text],input[type=number],textarea,.date').removeClass('editable-area')
                $('#FormBody .form-group select').removeAttr(('disabled'));
                $('#FormBody .form-group .date input[type=text]').removeClass('disabled');
                $('#FormBody .form-group  input[type=email]').removeAttr('disabled');
                $('#FormBody .form-group  input[type=password]').removeAttr('disabled');
                $('#btn_save').attr('value', '@Resources.Resource.Submit');
                $('#btn_save').removeClass('btn-edit').addClass('btn-success');
            });
            $(document).on('click', '#btn_exit', function (e) {
                var IsPopUp = $("#hfIsPopUp").val();
                if (IsPopUp == 1) {
                    window.close();
                }
                else {
                    //var FormId = $("#hfFormId").val();
                    var url = '@Url.Action("FormMasterTabulator", "FormMaster", new {FormId = "__FormId__"})';
                    window.location.href = url.replace('__FormId__', 4040).replace("&amp;", "&");
                }
            });
            var uploadPath = "", popupTabulator, tabulators;
            $(document).on('click', '.btn-success', function (e) {
                //$('#btn_save').click(function (e) {
                if (getParameterByName('optid') != null) {
                    e.preventDefault();
                    if ($(this).attr('value') == 'Edit')
                        return false;
                    updateFormData();
                }
                else {

                    var arrCtrl = [];
                    var arrRelationCtrl = [];
                    var objCtrl = {};
                    //Push FormName To Array
                    objCtrl["Name"] = "TableName";
                    objCtrl["Value"] = $("#lblFormName").val();
                    arrCtrl.push(objCtrl);
                    //For main Form Controls
                    $("#customForm :input").each(function () {
                        var objCtrl = {};

                        if ($(this).attr('type') == 'text' || $(this).is("textarea") || $(this).attr('type') == 'email' || $(this).attr('type') == 'password') {
                            objCtrl["Name"] = $(this).attr('name');
                            if ($(this).parent().hasClass('date')) {
                                objCtrl["DataType"] = "Date";
                                objCtrl["Value"] = (jQuery.isEmptyObject($(this).val()) != true ? $(this).val() : '');
                            }
                            else {
                                objCtrl["DataType"] = "Text";
                                objCtrl["Value"] = (jQuery.isEmptyObject($(this).val()) != true ? $(this).val() : '');
                            }
                            arrCtrl.push(objCtrl);
                        }
                        else if ($(this).attr('type') == 'number') {
                            objCtrl["Name"] = $(this).attr('name');
                            objCtrl["Value"] = (jQuery.isEmptyObject($(this).val()) != true ? $(this).val() : '0');
                            objCtrl["DataType"] = "Number";
                            arrCtrl.push(objCtrl);
                        }
                        else if ($(this).attr('type') == 'date') {
                            objCtrl["Name"] = $(this).attr('name');
                            objCtrl["Value"] = (jQuery.isEmptyObject($(this).val()) != true ? Date.parse($(this).val(), "yyyy-MM-dd HH:mm:ss") : '');
                            objCtrl["DataType"] = "Date";
                            arrCtrl.push(objCtrl);
                            // alert(objCtrl["Value"]);
                        }
                        else if ($(this).attr('type') == 'checkbox' || $(this).attr('type') == 'radio') {
                            objCtrl["Name"] = $(this).attr('name');
                            objCtrl["Value"] = $(this).prop("checked");
                            objCtrl["DataType"] = "Bool";
                            arrCtrl.push(objCtrl);
                        }
                    });
                    $("#customForm").find('select').not('#ddlLanguage').each(function () {
                        var objCtrl = {};
                        objCtrl["Name"] = $(this).attr('name');
                        objCtrl["Value"] = (jQuery.isEmptyObject($(this).val()) != true ? $(this).val() : '0');
                        objCtrl["DataType"] = "Text";
                        arrCtrl.push(objCtrl);
                    });
                    //For Tabulator

                    $('.tab-content .tab-pane .tabulator').each(function () {
                        var tableIds = [];
                        //console.log($(this).find('.tabulator-tableHolder .tabulator-row [tabulator-field="tableid"]').length)
                        $(this).find('.tabulator-tableHolder .tabulator-row [tabulator-field="tableid"]').each(function () {
                            tableIds.push({ "Name": 'TableId', "Value": $.trim($(this).text()), "DataType": 'Number' });
                        })
                        //var id = $(this).attr('id');
                        //console.log(id)
                        //var lbl = $('label[for="' + id + '"]').clone(true);
                        //lbl.find('a').remove();
                        //var tabulatorName = lbl.text().split(' ');
                        //var TabulatorId = $.trim(tabulatorName[0]);
                        //tabulators[TabulatorId] = tableIds;
                        ////For Persistent Column Layout
                        //var columnLayout = localStorage.getItem('tabulator-' + TabulatorId.toLowerCase());// +$.toString(TabulatorId).toLocaleLowerCase()// $("#" + TabulatorId).tabulator("getColumnLayout");
                        //var columnSort = localStorage.getItem('tabulator-' + TabulatorId.toLowerCase() + "-sort");
                        //$.cookie(TabulatorId.toLowerCase() + "_ColumnLayout", columnLayout);
                        //$.cookie(TabulatorId.toLowerCase() + "_ColumnSort", columnSort);
                    })
                    if (tabulators != undefined)
                        arrRelationCtrl.push(tabulators);
                    $("#hfJsonContent").val(JSON.stringify(arrCtrl));
                    $("#hfJsonRelationContent").val(JSON.stringify(arrRelationCtrl));
                }
            });
            var checkValue = setInterval(function () {
                if (newWindow != null) {
                    if (newWindow.closed) {
                        newWindow = null;
                        location.reload(true);
                        reloadTabulator();


                    }
                }
            }, 1000);
            $('button[type="submit"], button[type="submitexcel"]').unbind("click");
            $('button[type="submit"], button[type="submitexcel"]').on('click', function (elementButton) {


                let $this = $(this),
                    currentType = $this.attr('type');
                localStorage.setItem("submitType", currentType);
                
                if (validationCount == 0) {
                    validattfrm = $('#' + $scope.customFormNew).formValidation({
                        framework: 'bootstrap',
                        excluded: [':disabled'],
                        icon: {
                            valid: '',
                            invalid: '',
                            validating: 'fa fa-sync fa-pulse'
                        }
                    })
                        .on('success.form.fv', function (e, data) {
                            e.preventDefault();

                            var invalid = 0;
                            if ($("input.cp_text").length) {
                                var $submit = $('#' + $scope.customFormNew).find('button.btn[type="submit"]');
                                $("input.cp_text").each(function () {
                                    let status = imagelessCaptchaVerification($(this), $submit);
                                    invalid = invalid + status;
                                });

                                if (invalid > 0) {
                                    return false;
                                } else {
                                    angular.element(this).scope().onEntryFormSubmit();
                                }
                            }
                            else {

                                if (localStorage.getItem("submitType") != null) {
                                    currentType = localStorage.getItem("submitType")
                                }
                                if (currentType == "submitexcel") {

                                    textBoxLoader(true);
                                    if ($scope.formFieldExcelParam.listOfInput.length > 0) {
                                        angular.forEach($scope.formFieldExcelParam.listOfOutput, function (item) {
                                            $("#" + item.id).val(item.value);
                                            $("#" + item.id).addClass("loader");
                                        })
                                        updateExcel(false);
                                    }
                                    $this.closest('form').find('button[type="submit"]').removeAttr('disabled');
                                    $this.closest('form').find('button[type="submit"]').removeClass('disabled');

                                }
                                else {
                                    $scope.onEntryFormSubmit();
                                }
                                localStorage.removeItem("submitType")
                            }
                        });

                    validationCount = 1;
                }
            });
        };


        $scope.onEntryFormSubmit = function (formFields) {
            modifyFormData();
        }


        function modifyFormData() {
            var isCapchaVerified = window["capcha"];
            if (!DataService.isEmpty(isCapchaVerified))
                if (!isCapchaVerified) {
                    notifierService.notifySweetAlertMessage('error', '', 'capcha is not verified');
                    $rootScope.$emit("HideLoading");
                    return;
                }
            if ($scope.myForm.$invalid) return false;
            var temp = $("#" + $scope.customFormNew).serializeArray();
            var names = {};
            names = (function () {
                var n = [],
                    l = temp.length - 1;
                for (; l >= 0; l--) {
                    n.push(temp[l].name);
                }
                return n;
            })();
            var isDropdownCalenderControl = "";
            var referrrenceFormGroupKey = "";
            var listOfHidden = $("input[type='hidden']");
            _.each(listOfHidden, function (item) {
                if (item.id.contains('isDropdownCalender')) {
                    isDropdownCalenderControl = item.value;
                }
            });
            if (isDropdownCalenderControl != "") {
                var exists = _.findWhere(temp, { name: isDropdownCalenderControl });
                if (!DataService.isEmpty(exists)) {
                    referrrenceFormGroupKey = $("#" + exists.name + " option[value='" + exists.value + "']").data("formgroupkey");
                    if (referrrenceFormGroupKey == undefined)
                        referrrenceFormGroupKey = "";
                }
            }
            var chkListTemp = [];
            $('#' + $scope.customFormNew).find($('input[type="checkbox"]:not(:checked)')).each(function () {
                if ($.inArray(this.name, names) === -1) {
                    //temp.push({ name: this.name, value: '' });
                    chkListTemp.push({ name: this.name, value: '' });
                }
            });
            if (chkListTemp.length > 0) {
                chkListTemp = _.uniq(chkListTemp, "name");
                _.each(chkListTemp, function (itcheck, keyck) {
                    temp.push({ name: itcheck.name, value: '' });
                });
            }
            var frm = $('#' + $scope.customFormNew).find(":input:not(:hidden)").serialize();
            // console.log(temp);
            var param = {};
            if (!$scope.isEdit) {
                param.action = 1;
                param.formGroupKey = uuidv4();
                if (referrrenceFormGroupKey != "") {
                    param.formGroupKey = referrrenceFormGroupKey;
                }
                temp.push({ "formGroupKey": $scope.freshEntryformGroupKey, "name": "formGroupKey", "value": $scope.freshEntryformGroupKey });
            }
            else {
                param.action = 2;
                param.formGroupKey = $scope.formGroupKey;
                param.Id = $scope.rowId;
                if (referrrenceFormGroupKey != "") {
                    param.formGroupKey = referrrenceFormGroupKey;
                }
                temp.push({ "formGroupKey": $scope.formGroupKey, "name": "formGroupKey", "value": $scope.formGroupKey });
            }

            var listAllFields = [];
            angular.forEach($scope.formFields, function (pageData, pageKey) {
                angular.forEach(pageData, function (item, key) {
                    listAllFields.push(item);
                });
            });


            var compareableControls = _.filter(listAllFields, function (item) {
                return !DataService.isEmpty(item.compare_value_with_control)
                    && !DataService.isEmpty(item.compare_operation)
            });
            if (compareableControls.length > 0) {
                var temp1 = angular.copy(temp);
                var compareResult = compareValues(compareableControls, temp1, listAllFields);
                if (compareResult.length > 2) {
                    notifierService.notifySweetAlertMessage('error', 'Compare Field', compareResult);
                    return false;
                }

            }

            $timeout(function () {

                $rootScope.$emit("ShowLoading");
                var checkboxGroup = [];
                var namecheckbox = "";
                var removeIndexGroup = [];
                var groupByData = _.groupBy(temp, "name");
                var newList = [];
                angular.forEach(groupByData, function (item, key) {
                    //console.log(item)
                    //console.log(key)
                    if (item.length == 1) {
                        if (key.contains("[]") && item[0].value == "") {
                        } else {
                            newList.push({ "name": key, "value": item[0].value });
                        }
                        var exists = _.findWhere(listAllFields, { name: key });
                        if (!DataService.isEmpty(exists)) {
                            if (!DataService.isEmpty(exists.Referral_Form_Fields)) {
                                var exists1 = {};
                                exists1 = _.findWhere(temp, {
                                    name: exists.Referral_Form_Fields + "_hidden"
                                });
                                var exists2 = {}
                                exists2 = _.findIndex(newList, {
                                    name: key
                                });
                                if (!DataService.isEmpty(exists1))
                                    if (!DataService.isEmpty(exists2)) {
                                        newList[exists2].value = exists1.value;
                                        $scope.strReferenceForm = exists.Referral_Forms;
                                    }
                            }
                        }
                    }
                    else if (item.length > 1) {
                        var tmp = _.map(item, function (t) { return t.value }).join(',');
                        newList.push({ "name": key, "value": tmp });
                    }
                });

                //param.formfieldDataListTemp = JSON.stringify(newList);
                dataList = newList;
                $scope.createDynamicFormEntry();
            }, 180);
        }
        function create_UUID() {
            var dt = new Date().getTime();
            var uuid = 'xxxxxxxxyxxx'.replace(/[xy]/g, function (c) {
                var r = (dt + Math.random() * 12) % 12 | 0;
                dt = Math.floor(dt / 12);
                return (c == 'x' ? r : (r & 0x3 | 0x8)).toString(12);
            });
            return uuid;
        }
        $scope.createDynamicFormEntry = function () {


            var obj = {};
            dataList.forEach(x => {
                obj[x.name] = x.value;
            });

            let dataCollection = [];

            $.each(obj, function (k,v) {
                dataCollection.push({ name: k, value: v });
            });

            let postData = {
                "action": 1,
                "formGroupKey": create_UUID(),
                "formfieldDataListTemp": JSON.stringify(dataCollection),
                "formId": $scope.entryFormId,
                "currentFormType": 0
            };
            let saveUrl = $scope.mastersData.find(x => x.formid == $scope.entryFormId).save;
            //console.log(postData);
            $.ajax({
                url: saveUrl,
                method: "POST",
                data: postData,
                success: function (response) {
                    $rootScope.$emit("HideLoading");

                    // after success response
                    //debugger;
                    $('button.bootbox-close-button').click();
                    if (response.res == 1) {
                        
                        $scope.bindMasterData($scope.entryFormId, response.Id);
                        notifierService.notifyMessage('success', 'FormEntry', response.Message);

                        //alert('success');
                    } else {
                        notifierService.notifyMessage('error', 'FormEntry', response.Message);
                    }

                    $rootScope.safeApply();

                },
                error: function (er) {
                    $('button.bootbox-close-button').click();
                    swal({
                        icon: "error",
                        title: "Error",
                        text: "Some internal error"
                    });
                    //debugger;
                    $rootScope.$emit("HideLoading");
                }
            });

        }

        $scope.init();

    });

    FormGeneratorApp.controller('NewIndividualSchedularFormController', function ($scope, $sce, $rootScope, $filter, $http, $location, $window, mainService, adminService, $state, $stateParams, DataService, $timeout, notifierService, CookiesPersistenceService, $ngBootbox, translationService) {
        checkLogin();

        var queueList = [];
        var sessionList = [];
        var createdCalendarCode = localStorage.getItem("CALENDAR_CODE");
        var createdCompanyCode = localStorage.getItem("COMPANY_CODE");
        $scope.SchedularId = null;
        $scope.isQueue = -1;
        $scope.showStaff = true;

        $rootScope.safeApply = function (fn) {
            var phase = this.$root.$$phase;
            if (phase == '$apply' || phase == '$digest') {
                if (fn && (typeof (fn) === 'function')) {
                    fn();
                }
            } else {
                this.$apply(fn);
            }
        };

        $scope.init = function () {


            $scope.scheduleEventsList = [];

            $scope.serviceDetails = null;

            adminService.postAsync('/Calendar/GetLocationMasterList/', { companyCode: localStorage.getItem("COMPANY_CODE"), filters: [{ field: "CALENDAR_CODE", type: "=", value: localStorage.getItem("CALENDAR_CODE") }] }).then(function (res) {

                $scope.locationList = res.data.data;

            }, function (err) {

            });

            adminService.postAsync('/Calendar/GetServiceMasterList/', { companyCode: localStorage.getItem("COMPANY_CODE"), filters: [{ field: "CALENDAR_CODE", type: "=", value: localStorage.getItem("CALENDAR_CODE") }] }).then(function (res) {

                $scope.serviceList = res.data.data;

            }, function (err) {

            });

            adminService.postAsync('/Calendar/GetServiceProviderMasterList/', { companyCode: localStorage.getItem("COMPANY_CODE"), filters: [{ field: "CALENDAR_CODE", type: "=", value: localStorage.getItem("CALENDAR_CODE") }] }).then(function (res) {

                $scope.serviceProviderList = res.data.data;

            }, function (err) {

            });

            setTimeout(function () {
                $scope.CalendarData = getSingleCalendar(localStorage.getItem("CALENDAR_CODE"));
                $scope.ConfigData = JSON.parse(getScheduleTypeJson());
                $scope.BindView();

                $scope.isEdit = false;
                //debugger;
                if ($stateParams.Id != null && $stateParams.Id != "" && $stateParams.Id != 0) {
                    try {
                        $scope.SchedularId = parseInt($stateParams.Id);
                        $scope.isEdit = true;
                    } catch (ex) {
                        $scope.SchedularId = 0;
                        $scope.isEdit = false;
                    }
                }


                if ($scope.isEdit) {
                    adminService.postAsync('/Calendar/GetSchedule/', { ScheduleId: $scope.SchedularId }).then(function (response) {

                        $scope.ScheduleData = response.data.data[0];
                        $scope.scheduleList = JSON.parse($scope.ScheduleData.SCH_SCHEDULE_TABLE);
                        $scope.executeScheduleList();

                        $("#SCH_LOCATION").val($scope.ScheduleData.SCH_LOCATION)
                        $("#SCH_ACTIVITY").val($scope.ScheduleData.SCH_ACTIVITY)
                        $("#SCH_RESOURCE").val($scope.ScheduleData.SCH_RESOURCE)

                        $scope.serviceDetails = $scope.serviceList.find(x => x.Id == $scope.ScheduleData.SCH_ACTIVITY);

                        $("#SCH_FROM_DATE").val($scope.ScheduleData.SCH_FROM_DATE)
                        $("#SCH_TO_DATE").val($scope.ScheduleData.SCH_TO_DATE)

                        $("#SCH_SESSION_DURATION").val($scope.ScheduleData.DURATION_FIELD)
                        $("#SCH_REST_PERIOD").val($scope.ScheduleData.REST_PERIOD_BETWEEN_SESSION)
                        $("#SCH_CAPACITY").val($scope.ScheduleData.MAXIMUM_NO_OF_PARTICIPANTS)

                        $("input[name='alternate-week'][value='" + $scope.ScheduleData.SCH_ALTERNATIVE_WEEK + "']").attr("checked", true)
                        //debugger;
                        if ($scope.ScheduleData.IS_UPLOAD_REQUIRED == "Y" || $scope.ScheduleData.IS_UPLOAD_REQUIRED == "N") {
                            $("input[name='IS_UPLOAD_REQUIRED'][value='" + $scope.ScheduleData.IS_UPLOAD_REQUIRED + "']").prop("checked", true)
                            $("input[name='IS_UPLOAD_REQUIRED']").trigger("change");

                            if ($scope.ScheduleData.IS_UPLOAD_REQUIRED == "Y") {
                                $("#UPLOAD_TIME").val($scope.ScheduleData.UPLOAD_TIME);
                            }
                        }

                        $scope.DOWNLOADABLE_ATTACHMENT_FILES = JSON.parse($scope.ScheduleData.DOWNLOAD_FILE_LIST);
                        $rootScope.safeApply();
                        $scope.DOWNLOADABLE_ATTACHMENT = $scope.ScheduleData.DOWNLOADABLE_ATTACHMENT;
                        $scope.DOWNLOAD_FILE_LIST = $scope.ScheduleData.DOWNLOAD_FILE_LIST;
                        $scope.UPLOAD_TIME = $scope.ScheduleData.UPLOAD_TIME;
                    })
                } else {
                    $scope.AddScheduleEvent();
                }

            }, 500);

        };

        $scope.AddScheduleEvent = function () {
            //debugger;
            let Id = getMaxIdScheduleEventsList();

            let dataModel = angular.copy($scope.scheduleEventModel);

            dataModel.Id = Id;

            $scope.scheduleEventsList.push(dataModel);

            $scope.BindView();

        }

        $scope.scheduleEventModel = {
            Id: 0,
            SCH_FROM_DATE: "",
            SCH_TO_DATE: "",
            SCH_LOCATION: "-1",
            SCH_RESOURCE: -1,
            SCH_ACTIVITY: -1,
            SCH_DESCRIPTION: ""
        };

        $scope.removeScheduleEvent = function (Id) {
            if ($scope.scheduleEventsList.length <= 1) {
                notifierService.notifyMessage("error", "Error", "Can't remove all items.")
                return;
            }
            $scope.scheduleEventsList.splice($scope.scheduleEventsList.findIndex(x => x.Id == Id), 1);
        }

        function getMaxIdScheduleEventsList(abbr) {

            let maxValue = 0;

            if ($scope.scheduleEventsList.length > 0) {
                $scope.scheduleEventsList.forEach(x => {
                    if (x => x.Id > maxValue) maxValue = x.Id;
                });
            }

            return parseInt(maxValue) + 1;
        }

        $scope.BindView = function () {
            //debugger;
            $scope.ViewName = "";

            if ($scope.ConfigData["Type" + $scope.CalendarData.Data.CALENDAR_CATEGORY_ID].Is_Category_Based == true) {
                $scope.ViewName = $scope.ConfigData["Type" + $scope.CalendarData.Data.CALENDAR_CATEGORY_ID].Category["Category" + $scope.CalendarData.Data.CALENDAR_TYPE].View_Name;
            } else {
                $scope.ViewName = $scope.ConfigData["Type" + $scope.CalendarData.Data.CALENDAR_CATEGORY_ID].View_Name;
            }

            if ($scope.ViewName == "S3A") {
                $scope.isQueue = 0;
                $scope.showStaff = true;
            } else if ($scope.ViewName == "S3B") {
                $scope.isQueue = 0;
                $scope.showStaff = true;
            }
            else if ($scope.ViewName == "S3D") {
                $scope.isQueue = 0;
                $scope.showStaff = false;
            }
            else if ($scope.ViewName == "S3E") {
                $scope.isQueue = 0;
                $scope.showStaff = false;
            }
            else if ($scope.ViewName == "S3F") {
                $scope.isQueue = 1;
                bindQueueSchedule();
            }
            else if ($scope.ViewName == "S3G") {
                $scope.isQueue = 0;
                $scope.showStaff = false;
            }
            else if ($scope.ViewName == "S3H") {
                $scope.isQueue = 2;
                bindSessionSchedule();
            }
            $scope.$apply();

        }

        $scope.executeScheduleList = function () {

            let dayList = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

            dayList.forEach(abbr => {
                $scope.scheduleList[abbr].forEach(evt => {
                    $("#elements-row-" + abbr).append(`<div class="schedular-element form-element"  data-element-id="SCH_${evt.Id}">
                                        <div>
                                            ${(abbr == "Mon") ? "<b>From</b>" : ""}
                                            <input type="time" class="form-control" name="form-time-input" data-input-day="${abbr}" value="${evt.start}" data-input-type="start" data-input-id="${evt.Id}" />
                                        </div>
                                        <div> <b>--</b> </div>
                                        <div>
                                            ${(abbr == "Mon") ? "<b>To</b>" : ""}
                                            <input type="time" class="form-control" name="form-time-input" data-input-day="${abbr}" value="${evt.end}" data-input-type="end" data-input-id="${evt.Id}" />
                                        </div>
                                        <div class="delete-element">
                                            <button class="btn btn-primary" onclick="angular.element(this).scope().deleteFormElement('${abbr}', ${evt.Id})"><i class="fa fa-times" aria-hidden="true"></i></button>
                                        </div>
                                    </div>`);
                })

            })


        }

        $scope.validateSchedularForm = function () {
            let finalStatus = true;

            $scope.scheduleEventsList.forEach(sch_event => {
                if ($scope.ViewName == "S3A" || $scope.ViewName == "S3G") {
                    if (sch_event.SCH_ACTIVITY == "-1" || sch_event.SCH_ACTIVITY == "") {
                        $("#SCH_ACTIVITY_ERROR-" + sch_event.Id).show();
                        finalStatus = false;
                    } else {
                        $("#SCH_ACTIVITY_ERROR-" + sch_event.Id).hide();
                    }

                    if (sch_event.SCH_RESOURCE == "-1" || sch_event.SCH_RESOURCE == "") {
                        $("#SCH_RESOURCE_ERROR-" + sch_event.Id).show();
                        finalStatus = false;
                    } else {
                        $("#SCH_RESOURCE_ERROR-" + sch_event.Id).hide();
                    }
                }

                if (sch_event.SCH_FROM_DATE == "" || sch_event.SCH_FROM_DATE == null) {
                    $("#SCH_FROM_DATE_ERROR-" + sch_event.Id).show();
                    finalStatus = false;
                } else {
                    $("#SCH_FROM_DATE_ERROR-" + sch_event.Id).hide();
                }

                if (sch_event.SCH_TO_DATE == "" || sch_event.SCH_TO_DATE == null) {
                    $("#SCH_TO_DATE_ERROR-" + sch_event.Id).show();
                    finalStatus = false;
                } else {
                    $("#SCH_TO_DATE_ERROR-" + sch_event.Id).hide();
                }

            });


            return finalStatus
        }

        $scope.saveSchedularForm = function (isCopy = false) {

            var temp = angular.copy($scope.scheduleEventsList);

            temp.forEach(x => {
                x.SCH_FROM_DATE = moment(x.SCH_FROM_DATE).format("YYYY-MM-DD HH:mm");
                x.SCH_TO_DATE = moment(x.SCH_TO_DATE).format("YYYY-MM-DD HH:mm");
            });

            var data = {
                SCH_SCHEDULE_TABLE: JSON.stringify(temp),
                COMPANY_CODE: localStorage.getItem("COMPANY_CODE"),
                CALENDAR_CODE: localStorage.getItem("CALENDAR_CODE"),
                SCH__NAME: "",
                SCH_LOCATION: "",
                SCH_ACTIVITY: "",
                SCH_RESOURCE: "",
                SCH_MEDIUM: "ZOOM",
                DURATION_FIELD: "",
                REST_PERIOD_BETWEEN_SESSION: "",
                MAXIMUM_NO_OF_PARTICIPANTS: "",
                SCH_DESCRIPTION: "",
                SCH_FROM_DATE: moment($scope.scheduleEventsList[0].SCH_FROM_DATE).format("YYYY-MM-DD HH:mm"),
                SCH_TO_DATE: moment($scope.scheduleEventsList[$scope.scheduleEventsList.length - 1].SCH_TO_DATE).format("YYYY-MM-DD HH:mm"),
                SCH_ALTERNATIVE_WEEK: "EVERY-WEEK",
                IF_SLOT_EXIST: "SKIP",
                IF_SLOT_DOES_NOT_EXIST: "INSERT",
                table: null,
                CREATION_TYPE: "AUTOMATIC"
            };
            console.log(data);
            //debugger;
            if ($scope.validateSchedularForm()) {
                //data = JSON.stringify(data);

                if ($scope.ViewName == "S3D" || $scope.ViewName == "S3E" || $scope.ViewName == "S3G") {
                    data.SCH_RESOURCE = null;
                }

                data.SCHEDULAR_TYPE = "INDIVIDUAL";

                adminService.postAsync(((isCopy) ? '/Calendar/CopyToNewSchedule' : '/Calendar/AddSchedule/'), { dataList: [data] }).then(function (res) {
                    if (!res.data.Status) {

                        let buttonsWrap = {
                            confirm: "Ok"
                        }

                        if (res.data.Code == 1001) {
                            buttonsWrap = {
                                confirm: "Upgrade Subscription",
                                cancel: "Cancel"
                            }
                        }

                        swal({
                            icon: "error",
                            title: "Error",
                            text: res.data.Message,
                            buttons: buttonsWrap
                        }).then(function (swalCheck) {
                            //debugger;

                            if (res.data.Code == 1001 && swalCheck) {
                                window.location.href = "/BusinessAdmin/SubscriptionPlan"
                            }

                            if (res.data.Message == "Slots Overlaping!") {
                                let arr = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

                                arr.forEach(x => {
                                    let data = res.data.Data.Data.table[x];

                                    data.forEach(y => {
                                        if (y.IsOverlapped == "true") {
                                            $("#elements-row-" + x + " div[data-element-id=SCH_" + y.Id + "]").addClass("error")
                                        } else {
                                            $("#elements-row-" + x + " div[data-element-id=SCH_" + y.Id + "]").removeClass("error")
                                        }
                                    });
                                })
                            }
                        });

                    } else {
                        swal({
                            icon: "success",
                            title: "Success",
                            text: res.data.Message
                        }).then(function (check) {
                            $scope.SchedularId = 0;
                            window.location.replace("/calendar/index#/calender/2305");
                        })

                        //window.location.reload();
                    }

                }, function (err) {
                    alert("something went wrong!!");
                });
            } else {
                notifierService.notifyMessage("error", "Alert", "Please re-check the form")
            }


        }


        $scope.UploadSchedular = function () {

            var formData = new FormData();
            formData.append('file', $('#ScheduleUpload')[0].files[0]);
            formData.append('COMPANY_CODE', localStorage.getItem("COMPANY_CODE"));
            formData.append('CALENDAR_CODE', localStorage.getItem("CALENDAR_CODE"));
            $.ajax({
                url: 'Calendar/UploadSchedule',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false,
                success: function (response) {

                },
                error: function (xhr, status, error) {
                    $('#uploadStatus').text('Error: ' + error);
                }
            });

        }


        // add file upload code 02-04-24 developer deepak

        $scope.validateForm = function (_fileInput, isrequired = false, isEvent = false) {
            var fileInput = document.getElementById(_fileInput);
            var fileError = document.getElementById((isEvent ? "fileError2" : "fileError"));
            var EventUploadBtn = $((isEvent ? "#EventUploadBtn2" : "#EventUploadBtn"));
            var allowedExtensions = ['image/jpeg', 'image/png', 'application/pdf', 'application/msword', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', 'application/vnd.ms-excel', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'];
            var maxSize = 5 * 1024 * 1024; // 5MB
            if (fileInput.files.length === 0 && isrequired) {
                fileError.textContent = 'Please select a file.';
                EventUploadBtn.attr("disabled", "disabled");
                EventUploadBtn.addClass("disabled");
                return false;
            }

            for (var i = 0; i < fileInput.files.length; i++) {
                if (!allowedExtensions.includes(fileInput.files[i].type)) {
                    fileError.textContent = 'Invalid file type. Allowed types are: image, PDF, Word document, Excel.';
                    EventUploadBtn.attr("disabled", "disabled");
                    EventUploadBtn.addClass("disabled");
                    return false;
                }

                var fileSize = fileInput.files[i].size; // in bytes


                if (fileSize > maxSize) {
                    fileError.textContent = 'File size exceeds the maximum limit of 5MB.';
                    return;
                }
            }

            EventUploadBtn.removeAttr("disabled");
            EventUploadBtn.removeClass("disabled");
            fileError.textContent = '';
            return true;
        }

        $scope.init();
    });

}(FormGeneratorApp));


