/* WIRT-SW · eigener Hintergrunddienst des Verbraucherwirts (Geltungsbereich /).
   Gehoert dem Wirt, nicht mys. mys bringt seinen eigenen Dienst unter
   /verein/mys/sw.js mit eigenem Geltungsbereich /verein/mys/ mit. */
var WIRT_KENNZEICHEN = 'WIRT-SW';

self.addEventListener('install', function () {
  self.skipWaiting();
});

self.addEventListener('activate', function (ereignis) {
  ereignis.waitUntil(self.clients.claim());
});

self.addEventListener('fetch', function () {
  /* Der Wirt uebernimmt keine Anfragen; der Browser bleibt nutzbar. */
});
