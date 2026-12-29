/* MeetYourStreet · A1 Ankommen (U2, U3, E-MYS-06, E-MYS-56, E-MYS-58, E-MYS-59, E-MYS-62).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen.
   Passwort und Token werden nie im lokalen Speicher gehalten. */
(function () {
  'use strict';

  var GERAET_SCHLUESSEL = 'mys.geraet';

  function leseGeraet() {
    try {
      var wert = window.localStorage.getItem(GERAET_SCHLUESSEL);
      return typeof wert === 'string' && wert.length > 0 ? wert : null;
    } catch (e) {
      return null;
    }
  }

  function speichereGeraet(wert) {
    try {
      window.localStorage.setItem(GERAET_SCHLUESSEL, wert);
    } catch (e) {
      /* Speicher nicht verfuegbar */
    }
  }

  function geraetErzeugen() {
    if (window.crypto && typeof window.crypto.randomUUID === 'function') {
      return window.crypto.randomUUID();
    }
    var bytes = new Uint8Array(16);
    window.crypto.getRandomValues(bytes);
    bytes[6] = (bytes[6] & 0x0f) | 0x40;
    bytes[8] = (bytes[8] & 0x3f) | 0x80;
    var hex = [];
    for (var i = 0; i < 16; i++) {
      hex.push((bytes[i] + 0x100).toString(16).slice(1));
    }
    return hex[0] + hex[1] + hex[2] + hex[3] + '-'
      + hex[4] + hex[5] + '-'
      + hex[6] + hex[7] + '-'
      + hex[8] + hex[9] + '-'
      + hex[10] + hex[11] + hex[12] + hex[13] + hex[14] + hex[15];
  }

  function istEigenerPfad(pfad) {
    if (typeof pfad !== 'string' || pfad.length === 0) {
      return false;
    }
    if (pfad.charAt(0) !== '/') {
      return false;
    }
    if (pfad.charAt(1) === '/' || pfad.charAt(1) === '\\') {
      return false;
    }
    if (pfad.indexOf('\\') !== -1) {
      return false;
    }
    return true;
  }

  function weiterPfad() {
    try {
      var parameter = new URLSearchParams(window.location.search);
      var weiter = parameter.get('weiter');
      if (istEigenerPfad(weiter)) {
        return weiter;
      }
    } catch (e) {
      /* Vorgabe */
    }
    return './';
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('anmelden', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        dunkel: false,
        weg: 'anmelden',
        schritt: 'formular',
        laeuft: false,
        meldung: '',
        fehlerText: '',
        fehlerCode: '',
        letzteAktion: '',
        email: '',
        passwort: '',
        anzeigename: '',
        angemeldetBleiben: false,
        token: '',
        testLink: '',
        neuesPasswort: '',
        suchWert: '',
        suchErgebnis: [],
        suchFehler: '',
        gewaehlterOrt: null,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          try {
            var parameter = new URLSearchParams(window.location.search);
            var schritt = parameter.get('schritt');
            var token = parameter.get('token');
            if (schritt === 'bestaetigen') {
              this.weg = 'registrierung';
              this.schritt = 'bestaetigen';
              if (token) {
                this.token = token;
              }
            } else if (schritt === 'neu') {
              this.weg = 'passwort';
              this.schritt = 'neu';
              if (token) {
                this.token = token;
              }
            }
          } catch (e) {
            /* Adressparameter nicht lesbar */
          }
          await this.metaLaden();
          await this.kontoLaden();
        },

        async metaLaden() {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/meta', { headers: { 'Accept': 'application/json' } });
            if (antwort.ok) {
              var daten = await antwort.json();
              this.meta = { mys: daten.mys === true, rwi: daten.rwi === true };
            } else {
              this.meta = { mys: false, rwi: false };
            }
          } catch (e) {
            this.meta = { mys: false, rwi: false };
          }
        },

        async kontoLaden() {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto', { headers: { 'Accept': 'application/json' } });
            if (antwort.ok) {
              var daten = await antwort.json();
              this.konto = daten;
              if (daten.ort_id && daten.ort) {
                this.ort = { ort_id: daten.ort_id, name: daten.ort };
                Mys.speichereOrt(this.ort);
              }
            } else {
              this.konto = null;
            }
          } catch (e) {
            this.konto = null;
          }
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        wegWaehlen(weg) {
          this.weg = weg;
          this.schritt = weg === 'passwort' ? 'anfordern' : 'formular';
          this.testLink = '';
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          this.letzteAktion = '';
        },

        fehlerSetzen(text, code) {
          this.meldung = '';
          this.fehlerText = text;
          this.fehlerCode = code ? String(code) : '';
        },

        erfolgSetzen(text) {
          this.fehlerText = '';
          this.fehlerCode = '';
          this.letzteAktion = '';
          this.meldung = text;
        },

        async erneutVersuchen() {
          if (this.laeuft) {
            return;
          }
          var aktion = this.letzteAktion;
          if (aktion === 'anmelden') {
            await this.anmelden();
          } else if (aktion === 'registrieren') {
            await this.registrieren();
          } else if (aktion === 'bestaetigen') {
            await this.bestaetigen();
          } else if (aktion === 'passwortAnfordern') {
            await this.passwortAnfordern();
          } else if (aktion === 'passwortSpeichern') {
            await this.passwortSpeichern();
          } else if (aktion === 'abmelden') {
            await this.abmelden();
          }
        },

        async anmelden() {
          if (this.laeuft) {
            return;
          }
          this.letzteAktion = 'anmelden';
          this.laeuft = true;
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var koerper = {
              email: this.email,
              passwort: this.passwort
            };
            if (this.angemeldetBleiben) {
              var geraet = leseGeraet();
              if (!geraet) {
                geraet = geraetErzeugen();
                speichereGeraet(geraet);
              }
              koerper.geraeteKennung = geraet;
            }
            var antwort = await fetch(Mys.API_BASIS + '/konto/anmeldung', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify(koerper)
            });
            if (antwort.status === 200) {
              this.passwort = '';
              await this.kontoLaden();
              window.location.assign(weiterPfad());
              return;
            }
            if (antwort.status === 401) {
              this.fehlerSetzen('E-Mail oder Passwort ist falsch, oder das Konto ist gesperrt.', 401);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.fehlerSetzen('Die Anmeldung hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async registrieren() {
          if (this.laeuft) {
            return;
          }
          this.letzteAktion = 'registrieren';
          if (!this.gewaehlterOrt || !this.gewaehlterOrt.ort_id) {
            this.fehlerSetzen('Bitte wähle einen Ort.', 400);
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/registrierung', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                email: this.email,
                passwort: this.passwort,
                anzeigename: this.anzeigename,
                ortId: this.gewaehlterOrt.ort_id
              })
            });
            if (antwort.status === 201) {
              this.passwort = '';
              this.schritt = 'bestaetigen';
              this.testLink = '';
              try {
                var daten = await antwort.json();
                if (daten && typeof daten.bestaetigungsLink === 'string') {
                  this.testLink = daten.bestaetigungsLink;
                }
              } catch (e) {
                /* Kein Testbetrieb-Link */
              }
              this.erfolgSetzen('Wir haben dir eine E-Mail geschickt.');
              return;
            }
            if (antwort.status === 409) {
              this.fehlerSetzen('Für diese E-Mail besteht bereits ein Konto.', 409);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.fehlerSetzen('Das Konto konnte nicht angelegt werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async bestaetigen() {
          if (this.laeuft) {
            return;
          }
          this.letzteAktion = 'bestaetigen';
          this.laeuft = true;
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/bestaetigung', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ token: this.token })
            });
            if (antwort.status === 204) {
              this.token = '';
              this.testLink = '';
              this.weg = 'anmelden';
              this.schritt = 'formular';
              this.erfolgSetzen('Deine E-Mail ist bestätigt. Du kannst dich jetzt anmelden.');
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.fehlerSetzen('Die Bestätigung hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async passwortAnfordern() {
          if (this.laeuft) {
            return;
          }
          this.letzteAktion = 'passwortAnfordern';
          this.laeuft = true;
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/passwort-reset', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ email: this.email })
            });
            if (antwort.status === 202) {
              this.schritt = 'neu';
              this.testLink = '';
              try {
                var daten = await antwort.json();
                if (daten && typeof daten.resetLink === 'string') {
                  this.testLink = daten.resetLink;
                }
              } catch (e) {
                /* Kein Testbetrieb-Link */
              }
              this.erfolgSetzen('Wenn die E-Mail zu einem Konto gehört, haben wir dir einen Link geschickt.');
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.fehlerSetzen('Die Anfrage hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async passwortSpeichern() {
          if (this.laeuft) {
            return;
          }
          this.letzteAktion = 'passwortSpeichern';
          this.laeuft = true;
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/passwort-reset/bestaetigen', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                token: this.token,
                neuesPasswort: this.neuesPasswort
              })
            });
            if (antwort.status === 204) {
              this.token = '';
              this.testLink = '';
              this.neuesPasswort = '';
              this.weg = 'anmelden';
              this.schritt = 'formular';
              this.erfolgSetzen('Dein Passwort ist gespeichert. Bitte melde dich an.');
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.fehlerSetzen('Das Passwort konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async abmelden() {
          if (this.laeuft) {
            return;
          }
          this.letzteAktion = 'abmelden';
          this.laeuft = true;
          this.meldung = '';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/abmeldung', {
              method: 'POST',
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 204 || antwort.status === 401) {
              this.konto = null;
              this.erfolgSetzen('Du bist abgemeldet.');
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.fehlerSetzen('Das Abmelden hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async ortSuchen() {
          this.suchFehler = '';
          this.suchErgebnis = [];
          var wert = (this.suchWert || '').trim();
          if (!wert) {
            this.suchFehler = 'Bitte gib eine Postleitzahl oder einen Ortsnamen ein.';
            return;
          }
          var parameter = new URLSearchParams();
          parameter.set('land', 'DE');
          if (/^[0-9 ]+$/.test(wert)) {
            parameter.set('plz', wert.replace(/ /g, ''));
          } else {
            parameter.set('name', wert);
          }
          try {
            var antwort = await fetch(Mys.API_BASIS + '/orte?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.suchFehler = fehler.text;
              return;
            }
            var daten = await antwort.json();
            this.suchErgebnis = Array.isArray(daten.orte) ? daten.orte : [];
            if (this.suchErgebnis.length === 0) {
              this.suchFehler = 'Dazu haben wir keinen Ort gefunden. Bitte versuche eine andere Schreibweise.';
            }
          } catch (e) {
            this.suchFehler = 'Die Ortssuche hat gerade nicht geklappt. Bitte versuche es noch einmal.';
          }
        },

        ortWaehlen(ort) {
          if (!ort || !ort.ort_id) {
            return;
          }
          this.gewaehlterOrt = { ort_id: ort.ort_id, name: ort.name || '' };
          this.suchErgebnis = [];
          this.suchWert = '';
          this.suchFehler = '';
        },

        ortAnzeige(ort) {
          return Mys.ortAnzeige(ort);
        }
      };
    });
  });
})();
