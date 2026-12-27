/* MeetYourStreet · freiwillige Installationshilfe (E-MYS-100, WP-06c).
   Kein erzwungener Hinweis, kein eigener Anwendungsladen, keine zweite Oberflaeche.
   Der normale Link funktioniert ohne Hinweis und ohne Installation vollstaendig.
   Kein Einfuegen von Auszeichnung, keine absolute Adresse, keine fremde Quelle. */
(function () {
  'use strict';

  var MERKER = 'mys.installhinweis';
  var installationsAngebot = null;

  function hinweisGesehen() {
    try {
      return window.localStorage.getItem(MERKER) === 'gesehen';
    } catch (e) {
      return false;
    }
  }

  function merkeGesehen() {
    try {
      window.localStorage.setItem(MERKER, 'gesehen');
    } catch (e) {
      /* Speicher nicht verfuegbar */
    }
  }

  function istIosSafari() {
    var ua = window.navigator.userAgent || '';
    var ios = /iPad|iPhone|iPod/.test(ua);
    var safari = /Safari/.test(ua) && !/CriOS|FxiOS|EdgiOS/.test(ua);
    return ios && safari;
  }

  function istStandalone() {
    var anzeige = window.matchMedia && window.matchMedia('(display-mode: standalone)').matches;
    return anzeige || window.navigator.standalone === true;
  }

  function schliesseHinweis(box) {
    if (box && box.parentNode) {
      box.parentNode.removeChild(box);
    }
  }

  function zeigeHinweis(text, knopfText, beiKnopf) {
    if (hinweisGesehen() || istStandalone()) {
      return;
    }
    if (document.getElementById('mys-installhinweis')) {
      return;
    }
    var box = document.createElement('div');
    box.id = 'mys-installhinweis';
    box.className = 'alert alert-info d-flex flex-wrap align-items-center gap-2 mt-2';
    box.setAttribute('role', 'status');

    var span = document.createElement('span');
    span.className = 'flex-grow-1';
    span.textContent = text;
    box.appendChild(span);

    if (knopfText && typeof beiKnopf === 'function') {
      var knopf = document.createElement('button');
      knopf.type = 'button';
      knopf.className = 'btn btn-sm btn-primary';
      knopf.textContent = knopfText;
      knopf.addEventListener('click', function () {
        try {
          beiKnopf();
        } catch (e) {
          if (window.console && console.warn) {
            console.warn('Installation nicht moeglich', e);
          }
        }
        merkeGesehen();
        schliesseHinweis(box);
      });
      box.appendChild(knopf);
    }

    var schliessen = document.createElement('button');
    schliessen.type = 'button';
    schliessen.className = 'btn btn-sm btn-outline-secondary';
    schliessen.setAttribute('aria-label', 'Hinweis schliessen');
    schliessen.textContent = 'Schliessen';
    schliessen.addEventListener('click', function () {
      merkeGesehen();
      schliesseHinweis(box);
    });
    box.appendChild(schliessen);

    var ziel = document.querySelector('main') || document.body;
    if (ziel) {
      ziel.insertBefore(box, ziel.firstChild);
    }
  }

  window.addEventListener('beforeinstallprompt', function (ereignis) {
    ereignis.preventDefault();
    installationsAngebot = ereignis;
    zeigeHinweis('Diese Seite als Nachbarschaft auf dem Geraet ablegen?', 'Installieren', function () {
      if (installationsAngebot && typeof installationsAngebot.prompt === 'function') {
        installationsAngebot.prompt();
      }
      installationsAngebot = null;
    });
  });

  window.addEventListener('appinstalled', function () {
    installationsAngebot = null;
    merkeGesehen();
  });

  function start() {
    if (istIosSafari()) {
      zeigeHinweis('Zum Home-Bildschirm: Teilen, dann Zum Home-Bildschirm', null, null);
    }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', start);
  } else {
    start();
  }
})();
