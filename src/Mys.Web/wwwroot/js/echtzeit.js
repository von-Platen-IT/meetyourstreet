/* MeetYourStreet · Echtzeitanschluss im Browser (M43–M45, E-MYS-96).
   Eine Verbindung je Fenster, nur mit bestehender Sitzung; Hinweise tragen
   keine Inhalte und keine Kennungen. REST bleibt massgeblich. */
(function () {
  'use strict';

  if (window.MysEchtzeit && window.MysEchtzeit.gestartet) {
    return;
  }

  var API_BASIS = (window.Mys && window.Mys.API_BASIS)
    ? window.Mys.API_BASIS
    : (function () {
        var p = window.location.pathname;
        var basis = p.substring(0, p.lastIndexOf('/') + 1) || '/';
        return basis + 'api/mys/v1';
      })();
  var REALTIME_PFAD = API_BASIS + '/realtime';
  var ABSTAENDE = [1000, 2000, 4000, 8000, 16000];
  var HINWEIS_BUENDELUNG_MS = 250;
  var ABGLEICH_BUENDELUNG_MS = 100;

  var zustand = {
    gestartet: false,
    verbindung: null,
    versuchLaeuft: false,
    versuchIndex: 0,
    timer: null,
    abgleichTimer: null,
    manuellBeendet: false,
    statusElement: null,
    hinweisTimer: {}
  };

  window.MysEchtzeit = {
    gestartet: false,
    beenden: beenden,
    erneutVersuchen: erneutVersuchen
  };

  function statusAnlegen() {
    if (zustand.statusElement) {
      return;
    }
    var box = document.createElement('div');
    box.className = 'alert alert-secondary';
    box.setAttribute('role', 'status');
    box.setAttribute('id', 'echtzeit-status');
    box.hidden = true;
    var text = document.createElement('span');
    text.textContent = 'Neue Hinweise kommen gerade nicht an.';
    var knopf = document.createElement('button');
    knopf.type = 'button';
    knopf.className = 'btn btn-outline-secondary btn-sm ms-2';
    knopf.textContent = 'Erneut versuchen';
    knopf.addEventListener('click', function () {
      erneutVersuchen();
    });
    box.appendChild(text);
    box.appendChild(knopf);
    var ziel = document.querySelector('main') || document.body;
    ziel.insertBefore(box, ziel.firstChild);
    zustand.statusElement = box;
  }

  function statusZeigen() {
    statusAnlegen();
    zustand.statusElement.hidden = false;
  }

  function statusVerbergen() {
    if (zustand.statusElement) {
      zustand.statusElement.hidden = true;
    }
  }

  function abgleichMelden() {
    if (zustand.abgleichTimer) {
      return;
    }
    zustand.abgleichTimer = setTimeout(function () {
      zustand.abgleichTimer = null;
      document.dispatchEvent(new CustomEvent('mys:abgleich'));
    }, ABGLEICH_BUENDELUNG_MS);
  }

  function hinweisMelden(bereich) {
    if (zustand.hinweisTimer[bereich]) {
      return;
    }
    zustand.hinweisTimer[bereich] = setTimeout(function () {
      delete zustand.hinweisTimer[bereich];
      document.dispatchEvent(new CustomEvent('mys:hinweis', { detail: { bereich: bereich } }));
    }, HINWEIS_BUENDELUNG_MS);
  }

  function naechsterVersuch() {
    if (zustand.manuellBeendet) {
      return;
    }
    if (zustand.versuchIndex >= ABSTAENDE.length) {
      return;
    }
    var abstand = ABSTAENDE[zustand.versuchIndex];
    zustand.versuchIndex += 1;
    zustand.timer = setTimeout(function () {
      zustand.timer = null;
      starten();
    }, abstand);
  }

  function verbinden() {
    if (zustand.manuellBeendet || zustand.verbindung) {
      return;
    }
    if (!window.signalR || !window.signalR.HubConnectionBuilder) {
      statusZeigen();
      return;
    }
    var verbindung = new window.signalR.HubConnectionBuilder()
      .withUrl(REALTIME_PFAD)
      .withAutomaticReconnect(ABSTAENDE)
      .build();
    verbindung.on('Changed', function (hinweis) {
      var bereich = hinweis && typeof hinweis.bereich === 'string' ? hinweis.bereich : '';
      if (bereich) {
        hinweisMelden(bereich);
      }
    });
    verbindung.onreconnecting(function () {
      statusZeigen();
    });
    verbindung.onreconnected(function () {
      statusVerbergen();
      abgleichMelden();
    });
    verbindung.onclose(function () {
      statusZeigen();
    });
    zustand.verbindung = verbindung;
    starten();
  }

  function starten() {
    if (zustand.manuellBeendet || zustand.versuchLaeuft || !zustand.verbindung) {
      return;
    }
    if (zustand.verbindung.state !== 'Disconnected') {
      return;
    }
    zustand.versuchLaeuft = true;
    zustand.verbindung.start().then(function () {
      zustand.versuchLaeuft = false;
      zustand.versuchIndex = 0;
      statusVerbergen();
      abgleichMelden();
    }).catch(function () {
      zustand.versuchLaeuft = false;
      statusZeigen();
      naechsterVersuch();
    });
  }

  function sitzungPruefen() {
    fetch(API_BASIS + '/konto', {
      headers: { 'Accept': 'application/json' },
      credentials: 'same-origin'
    }).then(function (antwort) {
      if (antwort.ok) {
        verbinden();
      } else if (antwort.status === 401 || antwort.status === 403) {
        beenden();
      }
    }).catch(function () {
      /* Gast oder kein Netz: keine Verbindung ohne bestaetigte Sitzung */
    });
  }

  function beenden() {
    zustand.manuellBeendet = true;
    if (zustand.timer) {
      clearTimeout(zustand.timer);
      zustand.timer = null;
    }
    if (zustand.abgleichTimer) {
      clearTimeout(zustand.abgleichTimer);
      zustand.abgleichTimer = null;
    }
    for (var bereich in zustand.hinweisTimer) {
      if (Object.prototype.hasOwnProperty.call(zustand.hinweisTimer, bereich)) {
        clearTimeout(zustand.hinweisTimer[bereich]);
      }
    }
    zustand.hinweisTimer = {};
    if (zustand.verbindung) {
      try {
        zustand.verbindung.stop();
      } catch (e) {
        /* Verbindung war bereits geschlossen */
      }
      zustand.verbindung = null;
    }
    zustand.versuchLaeuft = false;
    statusVerbergen();
  }

  function erneutVersuchen() {
    if (zustand.manuellBeendet || zustand.versuchLaeuft) {
      return;
    }
    if (zustand.timer) {
      clearTimeout(zustand.timer);
      zustand.timer = null;
    }
    zustand.versuchIndex = 0;
    if (!zustand.verbindung) {
      sitzungPruefen();
      return;
    }
    starten();
  }

  function beiFokus() {
    if (zustand.manuellBeendet) {
      return;
    }
    abgleichMelden();
    fetch(API_BASIS + '/konto', {
      headers: { 'Accept': 'application/json' },
      credentials: 'same-origin'
    }).then(function (antwort) {
      if (antwort.status === 401 || antwort.status === 403) {
        beenden();
      }
    }).catch(function () {
      /* kein Netz: REST bleibt massgeblich */
    });
  }

  document.addEventListener('visibilitychange', function () {
    if (document.visibilityState === 'visible') {
      beiFokus();
    }
  });
  window.addEventListener('focus', beiFokus);
  window.addEventListener('pagehide', beenden);

  zustand.gestartet = true;
  window.MysEchtzeit.gestartet = true;
  sitzungPruefen();
})();
