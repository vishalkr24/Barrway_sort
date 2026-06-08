
(function () {
    'use strict';

    FormGeneratorApp.controller('UserChatController', function ($scope, $element, $rootScope, $filter, $http, $location, $window, mainService, adminService, $state, $stateParams, DataService, $timeout, notifierService, CookiesPersistenceService, $ngBootbox, translationService) {
        checkLogin();

        function onExit() {
            $scope.MessageCompanyCode = "";
            
            $scope.inboxRef.off();
            $scope.inboxRef = null;

            if ($scope.contactRef != null && $scope.contactRef != undefined) {
                $scope.contactRef.off();
                $scope.contactRef = null;
            }

            if ($scope.messagesRef != null && $scope.messagesRef != undefined) {
                $scope.messagesRef.off();
                $scope.messagesRef = null;
            }
            
        }

        // Call the function when the scope is destroyed (leaving the state)
        $scope.$on('$destroy', function () {
            onExit();
        });

        // Initiallizations
        var CompanyName = localStorage.getItem("USER_FIRST_NAME") + " " + localStorage.getItem("USER_LAST_NAME");

        var UserId = $("#userUidHidden").val();
        $scope.SchedularId = null;
        $scope.isQueue = -1;
        $scope.inboxUnreadCounter = 0;
        var intervalMessageLoader = 0;
        var intervaldltMessageLoader = 0;
        var fcmtoken = "";
        $scope.chatFileSelectorDisplay = false;
        $scope.disableTextInput = false;
        $scope.selectedFiles = [];
        $scope.selectedMessageId = "";
        $scope.DisplayTab = 1;

        $scope.currentMessage = {
            text: "",
            searchTerm: "",
            inboxSearchTerms: ""
        };
        $scope.searchResults = [];
        $scope.scrollToMessageIndex = 0;

        $scope.searchInboxResults = [];
        $scope.scrollToInboxIndex = 0;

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

        $scope.MessageCompanyCode = "";
        $scope.inboxList = [];

        $scope.companyList = [];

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

        $scope.ChangeTab = function (tId) {
            $scope.DisplayTab = tId;
        }

        $scope.readURL = function (input) {
            debugger;
            if (input.files && input.files.length > 0) {
                if ($scope.selectedFiles.length >= 5) {
                    swal({
                        icon: "warning",
                        title: "Warning",
                        text: "Max. 5 files can be sent at once."
                    });
                    return;
                }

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
        



        // -------------- show hide section -------------- //
        $scope.showMessageLoader = function () {
            const progressBar = document.getElementById('progress-bar');

            $scope.disableTextInput = true;

            $(progressBar).show();

            let width = 0;

            intervalMessageLoader = setInterval(() => {
                if (width >= 100) {
                    /*$scope.hideMessageLoader();*/
                    clearInterval(intervalMessageLoader);
                } else {
                    width++;
                    progressBar.style.width = width + '%';
                }
            }, 150);

        }

        $scope.hideMessageLoader = function () {
            clearInterval(intervalMessageLoader);
            const progressBar = document.getElementById('progress-bar');
            $(progressBar).hide();
            $scope.disableTextInput = false;
            progressBar.style.width = '0%';
        }

        $scope.showDeleteMessageLoader = function () {
            const progressBar = document.getElementById('dlt-progress-bar');

            $(progressBar).show();

            let width = 0;

            intervaldltMessageLoader = setInterval(() => {
                if (width >= 100) {
                    /*$scope.hideMessageLoader();*/
                    clearInterval(intervaldltMessageLoader);
                } else {
                    width++;
                    progressBar.style.width = width + '%';
                }
            }, 20);

        }

        $scope.hideDeleteMessageLoader = function () {
            clearInterval(intervaldltMessageLoader);
            const progressBar = document.getElementById('dlt-progress-bar');
            $(progressBar).hide();
            progressBar.style.width = '0%';
        }

        $scope.showMessageOptionsModal = function (messageId) {
            $scope.selectedMessageId = messageId;
            
            $scope.chatList.forEach(x => {
                
                if ($scope.selectedMessage == null && $scope.selectedMessage == undefined) {
                    $scope.selectedMessage = x.chats.find(y => y.id == messageId);
                }
            });
            
            $("#messageOptionsModal").modal("show");
        }

        $scope.hideMessageOptionsModal = function () {
            $scope.selectedMessageId = "";
            $scope.selectedMessage = null;
            $("#messageOptionsModal").modal("hide");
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

        $scope.showFileSelector = function () {
            $scope.chatFileSelectorDisplay = true;
            $rootScope.safeApply();
        }

        $scope.hideFileSelector = function () {
            $scope.chatFileSelectorDisplay = false;
            $rootScope.safeApply();
        }





        // -------------- Update DOM Elements ---------------------- //
        $scope.createMessage = function (data) {
            let a = $scope.MessageCompanyCode;
            if ($scope.chatList != null && $scope.chatList.length > 0) {

                if ($scope.chatList.find(x => moment(x.date, "DD MMMM, YYYY").format("DD MMMM, YYYY") == moment(data.time).format("DD MMMM, YYYY")) != null) {

                    let tempTime = data.time;

                    if (data.seen_time > 0) {
                        let tempTime2 = data.seen_time;
                        data["seen_time"] = moment(tempTime2).format("hh:mm A");
                    } else {
                        data["seen_time"] = "--"
                    }

                    data["time"] = moment(tempTime).format("hh:mm A");

                    data["myMessage"] = (UserId == data.user_id) ? true : false;

                    $scope.chatList.find(x => moment(x.date, "DD MMMM, YYYY").format("DD MMMM, YYYY") == moment(tempTime).format("DD MMMM, YYYY")).chats.push(data);

                } else {
                    let obj = angular.copy($scope.chatObject);

                    let tempTime = data.time;

                    obj.date = moment(data.time).format("DD MMMM, YYYY");
                    obj.chats = [];

                    data["time"] = moment(tempTime).format("hh:mm A");

                    if (data.seen_time > 0) {
                        let tempTime2 = data.seen_time;
                        data["seen_time"] = moment(tempTime2).format("hh:mm A");
                    } else {
                        data["seen_time"] = "--"
                    }

                    data["myMessage"] = (UserId == data.user_id) ? true : false;

                    obj.chats.push(data);

                    $scope.chatList.push(obj);

                }

            } else {

                let obj = angular.copy($scope.chatObject);

                let tempTime = data.time;

                obj.date = moment(data.time).format("DD MMMM, YYYY");
                obj.chats = [];

                data["time"] = moment(tempTime).format("hh:mm A");

                if (data.seen_time > 0) {
                    let tempTime2 = data.seen_time;
                    data["seen_time"] = moment(tempTime2).format("hh:mm A");
                } else {
                    data["seen_time"] = "--"
                }

                data["myMessage"] = (UserId == data.user_id) ? true : false;

                obj.chats.push(data);

                $scope.chatList.push(obj);

            }

            if (data.message_type == "text") {
                $scope.currentMessage.text = "";
            }
            
            $rootScope.safeApply();
            setTimeout(function () {
                $scope.scrollToBottom();
            }, 500)

            $timeout(function () {
                document.getElementById('s04-m8sg').focus();
            }, 0);


            if (data.user_id == $scope.MessageCompanyCode && !data.seen) {
                $scope.updateSeenStatus(data.id);
            }

            /*$scope.bindInboxList();*/
        };
        $scope.removeMessageFromView = function (messageId) {
            $scope.chatList.forEach(x => {
                debugger;

                var index = x.chats.indexOf(x.chats.find(y => y.id == messageId));
                if (index !== -1) {
                    x.chats.splice(index, 1);
                }

                if (x.chats.length == 0) {
                    index = $scope.chatList.indexOf(x);
                    $scope.chatList.splice(index, 1)
                }

                $rootScope.safeApply();
            });


        }
        $scope.scrollToBottom = function () {
            var div = document.getElementById('msgs-overlay-scroll');
            div.scrollTo({
                top: div.scrollHeight + 60,
                behavior: 'auto'
            });
        }





        // -------------- Search message module -------------- //
        $scope.initializeSearching = function () {

            let searchBtn = document.getElementById('searchBtn');
            let searchInput = document.getElementById('searchInput');
            let searchContainer = document.getElementById('searchContainer');

            // Event listener to toggle the input field on button click
            searchBtn.addEventListener('click', () => {
                searchContainer.classList.toggle('active');
                if (searchContainer.classList.contains('active')) {
                    searchInput.focus(); // Focus the input when it opens
                } else {
                    searchInput.value = ''; // Clear the input when closing (optional)
                }
            });

            // Optional: Close the input when clicking outside the container
            document.addEventListener('click', (event) => {
                if (!searchContainer.contains(event.target)) {
                    searchContainer.classList.remove('active');
                }
            });
        }

        $scope.searchMessage = function () {
            $scope.searchResults = [];
            $scope.scrollToMessageIndex = 0;
            $(".inb-usr-msg").removeClass("current-search-msg");

            if ($scope.currentMessage.searchTerm == "") {
                $rootScope.safeApply();
                return;
            }

            $scope.chatList.forEach(x => {
                let tempList = angular.copy(x.chats);
                let temp = tempList.filter(y => y.message.toLowerCase().includes($scope.currentMessage.searchTerm.toLowerCase()) && y.message_type == 'text');
                if (temp.length > 0) {
                    temp.forEach(y => {
                        $scope.searchResults.push(y);
                    })
                }

            });

            if ($scope.searchResults.length > 0) {
                $scope.scrollToMessageIndex = 0;
                $scope.scrollThroughSearchResults();
            }

        }

        $scope.scrollThroughSearchResults = function () {

            if ($scope.scrollToMessageIndex == $scope.searchResults.length) {
                $scope.scrollToMessageIndex = 0;
            }

            if ($scope.searchResults.length == 0) {
                $scope.scrollToMessageIndex = 0;
                notifierService.notifyMessage('error', "", "0 Results found");
            } else {
                debugger;
                $scope.scrollToMessage($scope.searchResults[($scope.searchResults.length - $scope.scrollToMessageIndex)-1].id);
                $scope.scrollToMessageIndex++;
            }
        }

        $scope.scrollToMessage = function (messageId) {
            const container = document.getElementById('msgs-overlay-scroll');

            const targetElement = container.querySelector(`[data-message-id="${messageId}"]`);

            $(".inb-usr-msg").removeClass("current-search-msg");

            $(targetElement).addClass('current-search-msg');

            if (targetElement) {
                targetElement.scrollIntoView({ behavior: 'smooth', block: 'center' });
            } else {
                console.log(`Element with data-message-id="${messageId}" not found.`);
            }
        }


        // -------------- Search Inbox List Module ------------ //
        
        $scope.searchInboxList = function () {
            $scope.searchInboxResults = [];
            $scope.scrollToInboxIndex = 0;

            $(".user-wrapper").removeClass("current-search-msg");

            if ($scope.currentMessage.inboxSearchTerms == "") {
                $rootScope.safeApply();
                return;
            }

            if ($scope.DisplayTab == 1) {
                // search in inbox list
                let tempList = angular.copy($scope.inboxList);
                let temp = tempList.filter(y => y.name.toLowerCase().includes($scope.currentMessage.inboxSearchTerms.toLowerCase()));
                if (temp.length > 0) {
                    temp.forEach(y => {
                        $scope.searchInboxResults.push(y);
                    })
                }
            } else {
                // search in company list
                let tempList = angular.copy($scope.companyList);
                let temp = tempList.filter(y => y.name.toLowerCase().includes($scope.currentMessage.inboxSearchTerms.toLowerCase()));
                if (temp.length > 0) {
                    temp.forEach(y => {
                        $scope.searchInboxResults.push(y);
                    })
                }
            }
            

            if ($scope.searchInboxResults.length > 0) {
                $scope.scrollToInboxIndex = 0;
                $scope.scrollThroughInboxSearchResults();
            }

        }

        $scope.scrollThroughInboxSearchResults = function () {

            if ($scope.scrollToInboxIndex == $scope.searchInboxResults.length) {
                $scope.scrollToInboxIndex = 0;
            }

            if ($scope.searchInboxResults.length == 0) {
                $scope.scrollToInboxIndex = 0;
                notifierService.notifyMessage('error', "", "0 Results found");
            } else {
                $scope.scrollToInbox($scope.searchInboxResults[$scope.scrollToInboxIndex].name);
                $scope.scrollToInboxIndex++;
            }
        }

        $scope.scrollToInbox = function (messageId) {
            
            if ($scope.DisplayTab == 1) {
                
                const targetElement = $(`.inb-ul .user-wrapper[data-unb-nm="${messageId}"]`);

                $(".user-wrapper").removeClass("current-search-msg");

                targetElement.addClass('current-search-msg');

                if (targetElement) {
                    targetElement[0].scrollIntoView({ behavior: 'smooth', block: 'center' });
                } else {
                    console.log(`Element with data-message-id="${messageId}" not found.`);
                }
            } else {
                
                const targetElement = $(`.cmp-ul .user-wrapper[data-unb-nm="${messageId}"]`);

                $(".user-wrapper").removeClass("current-search-msg");

                targetElement.addClass('current-search-msg');

                if (targetElement) {
                    targetElement[0].scrollIntoView({ behavior: 'smooth', block: 'center' });
                } else {
                    console.log(`Element with data-message-id="${messageId}" not found.`);
                }
            }

            
        }



        // -------------- Functions to send request to server -------------- //
        $scope.SendMessage = function () {
            debugger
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
                    Contact: $scope.MessageCompanyCode,
                    UserId: UserId,
                    CompanyName: CompanyName
                },
                beforeSend: function (xhr) {
                    xhr.ignoreGlobal = true;

                    $scope.showMessageLoader();
                },
                success: function (response) {
                    $scope.currentMessage.text = "";
                    $scope.hideMessageLoader();
                    $rootScope.safeApply();
                }
            })
        }
        $scope.deleteMessage = function () {
            if ($scope.selectedMessageId == "" || $scope.selectedMessageId == null) {
                swal({
                    icon: "error",
                    text: "Select a message to delete",
                    title: "Delete Message"
                });
            } else {
                swal({
                    icon: "warning",
                    text: "Are you sure to delete this message?",
                    title: "Delete Message",
                    buttons: {
                        confirm: "Yes",
                        cancel: "No"
                    }
                }).then(function (check) {
                    if (check) {
                        // call api to send the message to user
                        $.ajax({
                            url: "/Chat/DeleteMessage",
                            type: "POST",
                            data: {
                                MessageId: $scope.selectedMessageId,
                                Contact: $scope.MessageCompanyCode,
                                UserId: UserId
                            },
                            beforeSend: function (xhr) {
                                xhr.ignoreGlobal = true;

                                $scope.showDeleteMessageLoader();
                            },
                            success: function (response) {
                                $scope.selectedMessageId = "";
                                $scope.hideDeleteMessageLoader();
                                setTimeout(function () {
                                    $scope.hideMessageOptionsModal();
                                }, 100);

                            }
                        });
                    }
                });
            }

        }
        $scope.uploadFiles = function () {

            if ($scope.selectedFiles.length <= 0) {
                return;
            }

            var formData = new FormData();

            formData.append('UserId', UserId);
            formData.append('CompanyName', CompanyName);
            formData.append('Contact', $scope.MessageCompanyCode);
            formData.append('Message', $scope.currentMessage.text);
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
                beforeSend: function () {

                    $scope.showMessageLoader();
                },
                success: function (response) {
                    debugger;
                    if (response.Status) {
                        $scope.selectedFiles = [];

                        if ($scope.currentMessage.text != "") $scope.currentMessage.text = "";

                        $rootScope.safeApply();
                        $scope.hideMessageLoader();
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
        
        $scope.updateSeenStatus = function (messageId) {
            
            let database = firebase.database();

            $scope.contactRef = database.ref(`messages/${UserId}/${$scope.MessageCompanyCode}`);

            $scope.contactRef.child(messageId).update({ seen_time: moment().valueOf(), seen: true })
                .then(() => {
                    console.log(`Time updated for message with key: ${messageId}`);
                })
                .catch((error) => {
                    alert();
                });

            $scope.contactRef = database.ref(`messages/${$scope.MessageCompanyCode}/${UserId}`);

            $scope.contactRef.child(messageId).update({ seen_time: moment().valueOf(), seen: true })
                .then(() => {
                    console.log(`Time updated for message with key: ${messageId}`);
                })
                .catch((error) => {
                    alert();
                });

            // set recent chat seen status true
            $scope.contactRef = database.ref(`recent_chat/${$scope.MessageCompanyCode}`);

            $scope.contactRef.child(UserId).update({ seen_time: moment().valueOf(), seen: true })
                .then(() => {
                    console.log(`Time updated for message with key: ${messageId}`);
                })
                .catch((error) => {
                    alert();
                });

            $scope.contactRef = database.ref(`recent_chat/${UserId}`);

            $scope.contactRef.child($scope.MessageCompanyCode).update({ seen_time: moment().valueOf(), seen: true })
                .then(() => {
                    console.log(`Time updated for message with key: ${messageId}`);
                })
                .catch((error) => {
                    alert();
                });

            //$.ajax({
            //    url: "/Chat/UpdateMessageSeenStatus",
            //    type: "POST",
            //    data: {
            //        Contact: $scope.MessageCompanyCode,
            //        UserId: UserId,
            //        MessageId: messageId
            //    },
            //    beforeSend: function (xhr) {
            //        xhr.ignoreGlobal = true;

            //    },
            //    success: function (response) {
            //        // nothing to do
            //    }
            //});
        };




        // -------------- Functions to catch response server -------------- //
        
        $scope.pushInboxItem = function (response) {
            let tmpTime = angular.copy(response.time)
            tmpTime = moment(tmpTime).format("hh:mm A")
            response["display_time"] = tmpTime;
            $scope.inboxList.push(response);
            $scope.inboxList.sort((a, b) => moment(b.time).valueOf() - moment(a.time).valueOf());
            $scope.inboxUnreadCounter = $scope.inboxList.filter(x => !x.seen).length;
            $rootScope.safeApply();

            const listItems = document.querySelectorAll('.draggable');
            listItems.forEach((item) => {
                $scope.initDrag(item);
            });
        };

        $scope.GetCompanyList = function () {
            // call api and get chat list from database

            $.ajax({
                url: "/Chat/GetCompanyList",
                type: "POST",
                async: false,
                success: function (response) {
                    $scope.companyList = [];

                    if (response.Status) {
                        $scope.companyList = response.Data;
                        $rootScope.safeApply();
                    }

                }
            })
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

            /*$scope.bindInboxList(false);*/

            const database = firebase.database();
            $scope.inboxRef = database.ref('recent_chat/' + UserId);
            $scope.inboxRef.on('child_added', (snapshot) => {
                let newMessage = snapshot.val();
                newMessage["id"] = String(snapshot.key);
                $scope.pushInboxItem(newMessage);

                $(`.user-wrapper`).removeClass("inb-active-chat")

                if ($scope.currentChat != null) {

                    if ($scope.currentChat.user_id == newMessage.user_id) {
                        
                        if (!newMessage.seen) {
                            $scope.inboxRef.child($scope.currentChat.user_id).update({ seen_time: moment().valueOf(), seen: true })
                                .then(() => {
                                    
                                })
                                .catch((error) => {
                                    alert();
                                });
                        }
                        
                    }

                    $(`.user-wrapper[data-unb-uid=${$scope.currentChat.user_id}]`).addClass("inb-active-chat")
                }
                //$scope.bindInboxList();
            });

            $scope.inboxRef.on('child_changed', (snapshot) => {
                let a = $scope.MessageCompanyCode;
                let newMessage = snapshot.val();

                let tmpTime = angular.copy(newMessage.time)
                tmpTime = moment(tmpTime).format("hh:mm A")
                newMessage["display_time"] = tmpTime;

                $scope.inboxList.find(x => x.user_id == snapshot.key).time = newMessage.time;
                $scope.inboxList.find(x => x.user_id == snapshot.key).seen = newMessage.seen;
                $scope.inboxList.find(x => x.user_id == snapshot.key).display_time = newMessage.display_time;
                $scope.inboxList.sort((a, b) => moment(b.time).valueOf() - moment(a.time).valueOf());
                $scope.inboxList.find(x => x.user_id == snapshot.key).message = newMessage.message;
                debugger;
                $scope.inboxUnreadCounter = $scope.inboxList.filter(x => !x.seen).length;
                $rootScope.safeApply();
            });

            $scope.GetCompanyList();

            if ($stateParams.CompanyCode == null || $stateParams.CompanyCode == undefined || $stateParams.CompanyCode == "" || $stateParams.CompanyCode == 0) {
                
                $scope.MessageCompanyCode = "";

                if (window.screen.width <= 800) {
                    $scope.showInboxList();
                }

            } else {

                $scope.MessageCompanyCode = $stateParams.CompanyCode;

                if (window.screen.width < 800) {
                    $scope.hideInboxList();
                }

                $scope.currentChat = $scope.inboxList.find(x => x.user_id == $scope.MessageCompanyCode);

                if ($scope.currentChat == null) {
                    $scope.currentChat = $scope.companyList.find(x => x.user_id == $scope.MessageCompanyCode);
                }

                

                if ($scope.currentChat == null) {
                    $state.go("user_inbox")
                } else {
                                        
                }


                $scope.messagesRef = database.ref('messages/' + UserId + "/" + $scope.MessageCompanyCode);


                /*const $scope.messagesRef2 = database.ref('messages/' + UserId + "/" + $scope.MessageCompanyCode);*/

                $scope.messagesRef.on('child_added', (snapshot) => {

                    let newMessage = snapshot.val();
                    newMessage["id"] = String(snapshot.key);
                    $scope.createMessage(newMessage);
                    //$scope.bindInboxList();
                });
                
                $scope.messagesRef.on('child_changed', (snapshot) => {

                    let updatedMessage = snapshot.val();

                    $scope.chatList.forEach(x => {
                        if (x.chats.find(y => y.id == snapshot.key) != null) {
                            x.chats.find(y => y.id == snapshot.key).seen = updatedMessage.seen;
                            x.chats.find(y => y.id == snapshot.key).seen_time = moment(updatedMessage.seen_time).format("hh:mm A");
                        }
                    });

                    $rootScope.safeApply();
                });

                $scope.messagesRef.on('child_removed', (snapshot) => {

                    let key = snapshot.key;
                    $scope.removeMessageFromView(key);
                });

                setTimeout(function () {
                    $scope.initializeSearching();
                    $(`.user-wrapper`).removeClass("inb-active-chat")
                    $(`.user-wrapper[data-unb-uid=${$scope.currentChat.user_id}]`).addClass("inb-active-chat")
                }, 1000)

            }
            
        }


        $scope.initDrag = function (element) {
            let startX = 0; // Starting X position
            let currentX = 0; // Current X position
                        
            element.addEventListener('mousedown', (e) => {
                startX = e.clientX; // Store initial mouse position
                element.style.cursor = 'grabbing'; // Change cursor to grabbing

                const onMouseMove = (moveEvent) => {
                    const deltaX = moveEvent.clientX - startX; // Calculate the movement

                    // Check if movement is within the left limit of 20px
                    if (deltaX < 0 && Math.abs(deltaX) <= 60) { // Allow movement only if dragging left and within 20px
                        currentX = deltaX; // Update the current X position
                        element.style.transform = `translateX(${currentX}px)`; // Apply the movement
                    }
                };

                const onMouseUp = () => {
                    document.removeEventListener('mousemove', onMouseMove);
                    document.removeEventListener('mouseup', onMouseUp);
                    element.style.transform = `translateX(0px)`;
                    element.style.cursor = 'grab'; // Reset cursor
                };

                document.addEventListener('mousemove', onMouseMove);
                document.addEventListener('mouseup', onMouseUp);
            });
        };
        
        $scope.init();
        
    });

    

}(FormGeneratorApp));


