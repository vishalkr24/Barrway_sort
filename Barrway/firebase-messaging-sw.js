// Import and configure the Firebase SDK
// These scripts are made available when the app is served or deployed on Firebase Hosting
// If you do not serve/host your project using Firebase Hosting see https://firebase.google.com/docs/web/setup
importScripts('https://www.gstatic.com/firebasejs/7.14.5/firebase-app.js');
importScripts('https://www.gstatic.com/firebasejs/7.14.5/firebase-messaging.js');


/*<script type="text/javascript" src="~/assets/js/jquery-3.4.1.min.js"></script>*/


var config = {
    apiKey: "AIzaSyDLRGuFaguvrPEKEkNjAYjINEIu3wyj8Nc",
    authDomain: "barrway-b1b6f.firebaseapp.com",
    databaseURL: "https://barrway-b1b6f-default-rtdb.firebaseio.com",
    projectId: "barrway-b1b6f",
    storageBucket: "barrway-b1b6f.appspot.com",
    messagingSenderId: "435457852789",
    appId: "1:435457852789:web:0a90bdc61b79384621bf3c",
    measurementId: "G-DN7HB9105Y"
};
firebase.initializeApp(config);

//firebase.initializeApp({
//    'messagingSenderId': '763565267103'
//});
const messaging = firebase.messaging();

/**
 * Here is is the code snippet to initialize Firebase Messaging in the Service
 * Worker when your app is not hosted on Firebase Hosting.

 // [START initialize_firebase_in_sw]
 // Give the service worker access to Firebase Messaging.
 // Note that you can only use Firebase Messaging here, other Firebase libraries
 // are not available in the service worker.
 

 // Initialize the Firebase app in the service worker by passing in the
 // messagingSenderId.
 

 // Retrieve an instance of Firebase Messaging so that it can handle background
 // messages.
 const messaging = firebase.messaging();
 // [END initialize_firebase_in_sw]
 **/


// If you would like to customize notifications that are received in the
// background (Web app is closed or not in browser focus) then you should
// implement this optional method.
// [START background_handler]

//messaging.onMessage((payload) => {
//    console.log('Message received.onMessage ', payload);
//    //alert('message recived' + payload.data.key);
//    //alert(payload.data.senderName);
//    //document.getElementById(payload.data.senderName).innerHTML = payload.notification.body;
//});

messaging.setBackgroundMessageHandler(function(payload) {
  console.log('[firebase-messaging-sw.js] Received background message sw', payload);
    // Customize notification here

    const notificationTitle = payload.data.senderName +' says';
  //const notificationOptions = {
  //    body: payload.data.body,
  //    click_action: "http://localhost:44302/Home/Index/" + payload.data.key,
  //    icon: "http://url-to-an-icon/icon.png"
    
  //  };

    var listener = new BroadcastChannel('listener');
    //listener.postMessage('working to post');
    listener.postMessage(payload.data.senderName + ';' + payload.data.body_msg + ";" + payload.data.key);

  //return self.registration.showNotification(notificationTitle,
  //  notificationOptions);
});

//var listener = new BroadcastChannel('listener');
//listener.postMessage(payload.data.senderName + ';' + payload.data.body);

//var listener = new BroadcastChannel('listener');
//listener.postMessage('working to post');

// [END background_handler]


//<script>
//    alert(payload);
    
//</script>
