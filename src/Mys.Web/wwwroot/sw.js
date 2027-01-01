/* MeetYourStreet · Service Worker fuer Netzausfall und Versionswechsel
   (E-MYS-101, E-MYS-102, WP-06d).
   Speichert nur die Positivliste eigener Programmdateien und offline.html.
   Keine HTML-Ansichtsseiten, keine /api-Antworten, keine SignalR-Aushandlung,
   keine Anmeldeantworten, keine fremden Quellen.
   Regel (E-MYS-127): Bei jeder Aenderung an einer gelisteten Programmdatei
   FASSUNG erhoehen; sonst liefert der Browser die alten Dateien aus. */

var FASSUNG = 'v31';
var SPEICHER_PRAEFIX = 'mys-app-';
var CACHE_NAME = SPEICHER_PRAEFIX + FASSUNG;

var POSITIVLISTE = [
  'offline.html',
  'app.css',
  'lib/bootstrap/bootstrap.min.css',
  'lib/bootstrap/bootstrap.bundle.min.js',
  'lib/alpinejs/alpine.min.js',
  'lib/signalr/signalr.min.js',
  'app.js',
  'js/echtzeit.js',
  'js/pwa.js',
  'icons/icon-192.png',
  'icons/icon-512.png',
  'icons/maskable-192.png',
  'icons/maskable-512.png',
  'icons/apple-touch-icon.png',
  'icons/icon.svg',
  'manifest.webmanifest',
  'anmelden.js',
  'beitrag.js',
  'thema.html',
  'thema.js',
  'person.html',
  'person.js',
  'ort.html',
  'ort.js',
  'gruppen.html',
  'gruppen.js',
  'kontakte.html',
  'kontakte.js',
  'gruppe.html',
  'gruppe.js',
  'blockierungen.js',
  'gespraeche.js',
  'initiative.js',
  'konto.js',
  'kontaktanfragen.js',
  'moderation.js',
  'schreiben.js',
  'termine.js',
  'terminwahl.js'
];

var POSITIV = {};
POSITIVLISTE.forEach(function (pfad) {
  POSITIV[pfad] = true;
});

function pfadImScope(url) {
  var scope = self.registration.scope;
  if (url.indexOf(scope) !== 0) {
    return null;
  }
  var rest = url.substring(scope.length);
  var frage = rest.indexOf('?');
  if (frage >= 0) {
    rest = rest.substring(0, frage);
  }
  return rest;
}

self.addEventListener('install', function (ereignis) {
  ereignis.waitUntil(
    caches.open(CACHE_NAME).then(function (speicher) {
      return Promise.all(POSITIVLISTE.map(function (pfad) {
        return fetch(pfad).then(function (antwort) {
          if (!antwort || !antwort.ok) {
            return;
          }
          var steuerung = antwort.headers.get('Cache-Control') || '';
          if (steuerung.toLowerCase().indexOf('no-store') >= 0) {
            return;
          }
          return speicher.put(pfad, antwort);
        }).catch(function () {
          /* Einzelne Datei nicht erreichbar: Vorladen fortsetzen. */
        });
      }));
    })
  );
});

self.addEventListener('activate', function (ereignis) {
  ereignis.waitUntil(
    caches.keys().then(function (namen) {
      return Promise.all(namen.map(function (name) {
        if (name.indexOf(SPEICHER_PRAEFIX) === 0 && name !== CACHE_NAME) {
          return caches.delete(name);
        }
      }));
    }).then(function () {
      return self.clients.claim();
    })
  );
});

self.addEventListener('message', function (ereignis) {
  if (ereignis.data && ereignis.data.typ === 'skipWaiting') {
    self.skipWaiting();
  }
});

self.addEventListener('fetch', function (ereignis) {
  var anfrage = ereignis.request;
  if (anfrage.method !== 'GET') {
    return;
  }

  if (anfrage.mode === 'navigate') {
    ereignis.respondWith(
      fetch(anfrage).catch(function () {
        return caches.match('offline.html');
      })
    );
    return;
  }

  var pfad = pfadImScope(anfrage.url);
  if (pfad && POSITIV[pfad]) {
    ereignis.respondWith(
      caches.match(anfrage).then(function (treffer) {
        return treffer || fetch(anfrage);
      })
    );
  }
});
