
(function () {
    'use strict';

    FormGeneratorApp.controller('BusinessChatController', function ($scope, $rootScope, $filter, $http, $location, $window, mainService, adminService, $state, $stateParams, DataService, $timeout, notifierService, CookiesPersistenceService, $ngBootbox, translationService) {
        checkLogin();
        // Initiallizations
        var CompanyName = localStorage.getItem("COMPANY_NAME_ENGLISH");
        var CompanyCode = localStorage.getItem("COMPANY_CODE");
        $scope.SchedularId = null;
        $scope.isQueue = -1;
        $scope.inboxUnreadCounter = 0;
        var intervalMessageLoader = 0;
        var fcmtoken = "";
        $scope.chatFileSelectorDisplay = false;
        $scope.selectedFiles = [];

        $scope.currentMessage = {
            text: ""
        };

        $scope.currentChat = {};
        $scope.chatList = [];
        $scope.chatObject = {
            date: "24 august, 2024",
            chats: [{
                id: 1,
                myMessage: true, // true of false
                message: "This is my message",
                time: moment(new Date()).format("hh:mm A"),
                seen: false,
                message_type: "text", // text, attachment
                attachment_url: "",
                attachment_type: "",
                attachment_name: "",
                attachment_size: "",
                username: "",
                user_id: ""
            }]
        };

        $scope.Username = "";
        $scope.inboxList = [];

        $scope.config = {
            apiKey: "AIzaSyDLRGuFaguvrPEKEkNjAYjINEIu3wyj8Nc",
            authDomain: "barrway-b1b6f.firebaseapp.com",
            databaseURL: "https://barrway-b1b6f-default-rtdb.firebaseio.com",
            projectId: "barrway-b1b6f",
            storageBucket: "barrway-b1b6f.appspot.com",
            messagingSenderId: "435457852789",
            appId: "1:435457852789:web:0a90bdc61b79384621bf3c",
            measurementId: "G-DN7HB9105Y"
        };

        if (firebase.apps.length === 0) {
            firebase.initializeApp($scope.config);
        }

        const messaging = firebase.messaging();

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

        $scope.showFileSelector = function () {
            $scope.chatFileSelectorDisplay = true;
            $rootScope.safeApply();
        }

        $scope.hideFileSelector = function () {
            $scope.chatFileSelectorDisplay = false;
            $rootScope.safeApply();
        }


        // -------------- create and delete messages ---------------------- //
        {
            $scope.createMessage = function (data) {

                if ($scope.chatList != null && $scope.chatList.length > 0) {

                    if ($scope.chatList.find(x => moment(x.date, "DD MMMM, YYYY").format("DD MMMM, YYYY") == moment(data.time).format("DD MMMM, YYYY")) != null) {

                        let tempTime = data.time;
                        data["time"] = moment(tempTime).format("hh:mm A");
                        data["myMessage"] = (CompanyCode == data.user_id) ? true : false;

                        $scope.chatList.find(x => moment(x.date, "DD MMMM, YYYY").format("DD MMMM, YYYY") == moment(tempTime).format("DD MMMM, YYYY")).chats.push(data);

                    } else {
                        let obj = angular.copy($scope.chatObject);

                        let tempTime = data.time;

                        obj.date = moment(data.time).format("DD MMMM, YYYY");
                        obj.chats = [];

                        data["time"] = moment(tempTime).format("hh:mm A");
                        data["myMessage"] = (CompanyCode == data.user_id) ? true : false;

                        obj.chats.push(data);

                        $scope.chatList.push(obj);

                    }

                } else {

                    let obj = angular.copy($scope.chatObject);

                    let tempTime = data.time;

                    obj.date = moment(data.time).format("DD MMMM, YYYY");
                    obj.chats = [];

                    data["time"] = moment(tempTime).format("hh:mm A");
                    data["myMessage"] = (CompanyCode == data.user_id) ? true : false;

                    obj.chats.push(data);

                    $scope.chatList.push(obj);

                }

                $scope.currentMessage.text = "";
                $scope.hideMessageLoader();
                $rootScope.safeApply();
                $scope.scrollToBottom();

                $scope.bindInboxList();
            };
            $scope.removeMessageFromView = function (messageId) {
                $scope.chatList.foreach(x => {
                    if (x.chats.find(y => y.id == messageId)) {
                        let temp = x.chats.filter(y => y.id != messageId);
                        $scope.chatList = temp;
                        $scope.bindInboxList();
                    }
                });


            }
        }



        // -------------- Message Loaders ---------------------- //
        $scope.showMessageLoader = function () {
            const progressBar = document.getElementById('progress-bar');

            let width = 0;

            intervalMessageLoader = setInterval(() => {
                if (width >= 100) {
                    $scope.hideMessageLoader();
                } else {
                    width++;
                    progressBar.style.width = width + '%';
                }
            }, 50);

        }
        $scope.hideMessageLoader = function () {
            clearInterval(intervalMessageLoader);
            const progressBar = document.getElementById('progress-bar');
            progressBar.style.width = '0%';

        }



        // -------------- Interface Actions ---------------------- //
        $scope.scrollToBottom = function () {
            var div = document.getElementById('msgs-overlay-scroll');
            div.scrollTop = div.scrollHeight + 60;
        }
        $scope.showInboxList = function () {
            $("#inbox-list-container").addClass("inb-show");
            $("#inbox-list-container").removeClass("inb-hide");

            $("#inbox-playground-container").addClass("inb-hide");
            $("#inbox-playground-container").removeClass("inb-show");
        }

        $scope.hideInboxList = function () {
            $("#inbox-playground-container").addClass("inb-show");
            $("#inbox-playground-container").removeClass("inb-hide");

            $("#inbox-list-container").addClass("inb-hide");
            $("#inbox-list-container").removeClass("inb-show");
        }


        $scope.SendMessage = function () {

            if ($scope.selectedFiles.length > 0) {
                $scope.uploadFiles();
                return;
            }

            if ($scope.currentMessage.text == "" || $scope.currentMessage.text == null) {
                return;
            }

            // call api to send the message to user
            $.ajax({
                url: "/Chat/SendMessage",
                type: "POST",
                data: {
                    Message: $scope.currentMessage.text,
                    Contact: $scope.Username,
                    CompanyCode: CompanyCode,
                    CompanyName: CompanyName
                },
                beforeSend: function (xhr) {
                    xhr.ignoreGlobal = true;
                    ajaxStop();
                    $scope.showMessageLoader();
                },
                success: function (response) {
                    $scope.currentMessage.text = "";
                    $scope.hideMessageLoader();
                    $rootScope.safeApply();
                }
            })
        }
        $scope.deleteMessage = function (messageId) {

            // call api to send the message to user
            $.ajax({
                url: "/Chat/DeleteMessage",
                type: "POST",
                data: {
                    MessageId: messageId,
                    Contact: $scope.Username,
                    CompanyCode: CompanyCode
                },
                beforeSend: function (xhr) {
                    xhr.ignoreGlobal = true;
                    ajaxStop();
                    $scope.showMessageLoader();
                },
                success: function (response) {

                }
            });
        };
        $scope.uploadFiles = function () {
            
            if ($scope.selectedFiles.length <= 0) {
                return;
            }
            
            var formData = new FormData();

            formData.append('CompanyCode', CompanyCode);
            formData.append('CompanyName', CompanyName);
            formData.append('Contact', $scope.Username);
            //debugger;
            // Append each file to the FormData object

            for (var i = 0; i < $scope.selectedFiles.length; i++) {
                let file = $scope.selectedFiles[i];
                delete file["file_url"];
                formData.append('files', file);
            }
            
            $.ajax({
                url: '/Chat/SendImages',
                type: 'POST',
                data: formData,
                contentType: false,
                processData: false,
                success: function (response) {
                    debugger;
                    if (response.Status) {
                        $scope.selectedFiles = [];
                        $rootScope.safeApply();
                        $scope.hideFileSelector();
                        $rootScope.safeApply();
                    } else {
                        swal({
                            icon: "info",
                            title: "Alert",
                            text: "Images are not uploaded. Please refresh the page and try again."
                        });
                    }
                },
                error: function (xhr, status, error) {
                }
            });
        }


        $scope.readURL = function (input) {
            debugger;
            if (input.files && input.files.length > 0) {
                var reader = new FileReader();
                reader.onload = function (e) {
                    $scope.selectedFiles[$scope.selectedFiles.length - 1]["file_url"] = e.target.result;
                    $rootScope.safeApply();
                }

                $scope.selectedFiles.push(input.files[0]);
                reader.readAsDataURL(input.files[0]);

                $rootScope.safeApply();
            }
        }

        $scope.init = function () {
            $("#businessInboxMegaMenu").addClass("active");

            document.addEventListener('click', function (event) {
                if (!event.target.closest('.inb-plg-footer') && !event.target.closest('.attachment-input-block')) {
                    $scope.hideFileSelector();
                }
            });

            $(document).on("change", "#attachment-input", function () {
                $scope.readURL(this);
            });

            if (window.screen.width <= 800) {
                $scope.showInboxList();
            }

            $scope.bindInboxList(false);

            if ($stateParams.Username == null || $stateParams.Username == undefined || $stateParams.Username == "" || $stateParams.Username == 0) {
                $scope.Username = "";
            } else {

                $scope.Username = $stateParams.Username;

                if ($scope.inboxList.find(x => x.CHAT_USER_ID == $scope.Username) != null) {

                    if (window.screen.width < 800) {
                        $scope.hideInboxList();
                    }

                    $scope.currentChat = $scope.inboxList.find(x => x.CHAT_USER_ID == $scope.Username);

                    const database = firebase.database();
                    const messagesRef = database.ref('messages/' + CompanyCode + "/" + $scope.Username);

                    messagesRef.on('child_added', (snapshot) => {
                        ajaxStop();
                        let newMessage = snapshot.val();
                        newMessage["id"] = snapshot.key;
                        $scope.createMessage(newMessage);
                        $scope.bindInboxList();
                    });

                    messagesRef.on('child_removed', (snapshot) => {
                        ajaxStop();
                        let key = snapshot.Key;
                        $scope.removeMessageFromView(key);
                    });


                } else {
                    $state.go('company_inbox');
                }
            }


        }



        $scope.bindInboxList = function (Async = true) {
            // call api and get chat list from database

            $.ajax({
                url: "/Chat/GetInboxList",
                type: "POST",
                data: {
                    CompanyCode: CompanyCode
                },
                async: Async,
                success: function (response) {
                    $scope.inboxList = [];

                    if (response.Status) {
                        $scope.inboxList = response.Data;

                        $scope.inboxUnreadCounter = $scope.inboxList.filter(x => x.READ_STATUS == "N").length;
                        $rootScope.safeApply();
                    }

                }
            })
        }


        $scope.init();

    });

}(FormGeneratorApp));


