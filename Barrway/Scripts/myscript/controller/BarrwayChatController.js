
(function () {
    'use strict';

    FormGeneratorApp.controller('BusinessChatController', function ($scope, $rootScope, $filter, $http, $location, $window, mainService, adminService, $state, $stateParams, DataService, $timeout, notifierService, CookiesPersistenceService, $ngBootbox, translationService) {
        checkLogin();       
        
        var CalendarCode = localStorage.getItem("CALENDAR_CODE");
        var CompanyCode = localStorage.getItem("COMPANY_CODE");
        $scope.SchedularId = null;
        $scope.isQueue = -1;
        $scope.inboxList = [];
        $scope.InboxId = 0;
        $scope.inboxObject = {
            Id: 1,
            PROFILE_PHOTO: "",
            USERNAME: "Alberto del Rio",
            LAST_MESSAGE: "Hello, mate",
            READ_STATUS: true
        }

        $scope.currentChat = {};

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
            if (window.screen.width <= 800) {
                $scope.showInboxList();
            }

            $scope.bindInboxList();
            
            if ($stateParams.inboxId == null || $stateParams.inboxId == undefined || $stateParams.inboxId == "" || $stateParams.inboxId == 0) {
            } else {
                $scope.InboxId = $stateParams.inboxId;
                $scope.bindInboxMessages();
            }

            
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

        $scope.bindInboxMessages = function () {

            $scope.currentChat = $scope.inboxList.find(x => x.Id == $scope.InboxId)

        }

        $scope.bindInboxList = function () {
            $scope.inboxList.push(angular.copy($scope.inboxObject));
        }
        

        $scope.init();

    });
    
}(FormGeneratorApp));


