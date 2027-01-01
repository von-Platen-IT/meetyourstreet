/* MeetYourStreet · A16 Gruppentreffpunkt (MYS-13-06, E-MYS-185).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  function leseId() {
    try {
      var parameter = new URLSearchParams(window.location.search);
      var id = parameter.get('id');
      return typeof id === 'string' ? id.trim() : '';
    } catch (e) {
      return '';
    }
  }

  function gueltigeId(id) {
    return /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(id);
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('gruppe', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        gruppeId: '',
        gruppe: null,
        beitraege: [],
        mitglieder: [],
        vor: null,
        hatMehr: false,
        zustand: 'laedt',
        fehlerText: '',
        aktionsFehler: '',
        laeuft: false,
        dunkel: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.gruppeId = leseId();
          await this.metaLaden();
          await this.kontoLaden();
          await this.laden();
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

        async laden() {
          if (!gueltigeId(this.gruppeId)) {
            this.zustand = 'fehler';
            this.fehlerText = 'Die Gruppe ist unbekannt.';
            return;
          }
          this.zustand = 'laedt';
          this.fehlerText = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen/' + encodeURIComponent(this.gruppeId),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 404) {
              this.zustand = 'privat';
              return;
            }
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.fehlerText = fehler.text;
              this.zustand = 'fehler';
              return;
            }
            this.gruppe = await antwort.json();
            this.zustand = 'gefuellt';
            await this.beitraegeLaden(true);
            await this.mitgliederLaden();
          } catch (e) {
            this.fehlerText = 'Die Gruppe konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.zustand = 'fehler';
          }
        },

        async beitraegeLaden(neu) {
          if (neu) {
            this.beitraege = [];
            this.vor = null;
            this.hatMehr = false;
          }
          var parameter = new URLSearchParams();
          parameter.set('limit', '20');
          if (!neu && this.vor) {
            parameter.set('vor_veroeffentlicht_am', this.vor.veroeffentlicht_am);
            parameter.set('vor_beitrag_id', this.vor.beitrag_id);
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen/' + encodeURIComponent(this.gruppeId) + '/beitraege?' + parameter.toString(),
              { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              return;
            }
            var daten = await antwort.json();
            var neue = Array.isArray(daten.beitraege) ? daten.beitraege : [];
            this.beitraege = neu ? neue : this.beitraege.concat(neue);
            this.vor = daten.vor || null;
            this.hatMehr = daten.hatMehr === true;
          } catch (e) {
            /* Liste bleibt, wie sie ist */
          }
        },

        async weitereLaden() {
          if (!this.hatMehr) {
            return;
          }
          await this.beitraegeLaden(false);
        },

        async mitgliederLaden() {
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen/' + encodeURIComponent(this.gruppeId) + '/mitglieder',
              { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              this.mitglieder = [];
              return;
            }
            var daten = await antwort.json();
            this.mitglieder = Array.isArray(daten.mitglieder) ? daten.mitglieder : [];
          } catch (e) {
            this.mitglieder = [];
          }
        },

        async beitreten() {
          if (this.laeuft) {
            return;
          }
          this.laeuft = true;
          this.aktionsFehler = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen/' + encodeURIComponent(this.gruppeId) + '/beitritt',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 201 || antwort.status === 200) {
              await this.laden();
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehler = fehler.text;
          } catch (e) {
            this.aktionsFehler = 'Der Beitritt hat nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.';
          } finally {
            this.laeuft = false;
          }
        },

        async verlassen() {
          if (this.laeuft) {
            return;
          }
          this.laeuft = true;
          this.aktionsFehler = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen/' + encodeURIComponent(this.gruppeId) + '/beitritt',
              { method: 'DELETE', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 204) {
              await this.laden();
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehler = fehler.text;
          } catch (e) {
            this.aktionsFehler = 'Das Verlassen hat nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.';
          } finally {
            this.laeuft = false;
          }
        },

        darfSchreiben() {
          if (!this.konto || !this.gruppe) {
            return false;
          }
          if (this.konto.zustand !== 'aktiv' || this.konto.ortszugehoerigkeit_status !== 'bestaetigt') {
            return false;
          }
          if (this.gruppe.sichtbarkeit === 'oeffentlich_kommentierbar') {
            return true;
          }
          return this.gruppe.mitglied === true;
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

        rollenSatz(rolle) {
          if (rolle === 'ersteller') {
            return 'Ersteller';
          }
          if (rolle === 'moderator') {
            return 'Moderator';
          }
          return 'Mitglied';
        },

        schreibenLink() {
          return Mys.PFADBASIS + 'schreiben.html?gruppe=' + encodeURIComponent(this.gruppeId);
        },

        beitragLink(id) {
          return Mys.PFADBASIS + 'beitrag.html?id=' + encodeURIComponent(id);
        },

        textAnfang(text) {
          return Mys.textAnfang(text);
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        },

        artAbzeichen(art) {
          return Mys.artAbzeichen(art);
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          await this.laden();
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
