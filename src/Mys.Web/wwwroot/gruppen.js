/* MeetYourStreet · A16 Gruppen (MYS-13-06, E-MYS-185).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  document.addEventListener('alpine:init', function () {
    Alpine.data('gruppen', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        gruppen: [],
        zustand: 'laedt',
        fehlerText: '',
        dunkel: false,
        name: '',
        sichtbarkeit: 'oeffentlich_kommentierbar',
        nameFehler: '',
        laeuft: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          await this.metaLaden();
          await this.kontoLaden();
          if (this.ort) {
            await this.gruppenLaden();
          }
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
              this.konto = await antwort.json();
            } else {
              this.konto = null;
            }
          } catch (e) {
            this.konto = null;
          }
        },

        async gruppenLaden() {
          if (!this.ort) {
            return;
          }
          this.zustand = 'laedt';
          this.fehlerText = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen?ort_id=' + encodeURIComponent(this.ort.ort_id),
              { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.fehlerText = fehler.text;
              this.zustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            this.gruppen = Array.isArray(daten.gruppen) ? daten.gruppen : [];
            this.zustand = this.gruppen.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Gruppen konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.zustand = 'fehler';
          }
        },

        get oeffentliche() {
          return this.gruppen.filter(function (g) {
            return g.sichtbarkeit !== 'privat';
          });
        },

        get meine() {
          return this.gruppen.filter(function (g) {
            return g.mitglied === true;
          });
        },

        darfAnlegen() {
          return !!(this.konto
            && this.konto.zustand === 'aktiv'
            && this.konto.ortszugehoerigkeit_status === 'bestaetigt');
        },

        sichtbarkeitSatz(wert) {
          if (wert === 'oeffentlich_kommentierbar') {
            return 'Öffentlich, jede Nachbarin und jeder Nachbar kann mitschreiben';
          }
          if (wert === 'oeffentlich_lesbar') {
            return 'Öffentlich, nur Mitglieder schreiben';
          }
          return 'Privat, nur Mitglieder sehen die Gruppe';
        },

        gruppeLink(id) {
          return Mys.PFADBASIS + 'gruppe.html?id=' + encodeURIComponent(id);
        },

        async anlegen() {
          if (this.laeuft) {
            return;
          }
          this.nameFehler = '';
          this.fehlerText = '';
          var name = (this.name || '').trim();
          if (name.length < 3 || name.length > 80) {
            this.nameFehler = 'Der Name muss 3 bis 80 Zeichen lang sein.';
            return;
          }
          this.laeuft = true;
          try {
            var antwort = await fetch(Mys.API_BASIS + '/gruppen', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                name: name,
                sichtbarkeit: this.sichtbarkeit,
                ortId: this.ort ? this.ort.ort_id : null
              })
            });
            if (antwort.status === 201) {
              var daten = await antwort.json();
              this.name = '';
              window.location.href = this.gruppeLink(daten.gruppeId);
              return;
            }
            if (antwort.status === 409) {
              this.nameFehler = 'Eine öffentliche Gruppe mit diesem Namen gibt es schon. Bitte wähle einen anderen Namen.';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerText = fehler.text;
          } catch (e) {
            this.fehlerText = 'Die Gruppe konnte nicht angelegt werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
          } finally {
            this.laeuft = false;
          }
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        }
      };
    });
  });
})();
