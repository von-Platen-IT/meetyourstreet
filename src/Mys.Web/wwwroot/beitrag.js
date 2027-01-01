/* MeetYourStreet · A3 Beitrag (U2, U3, E-MYS-55, E-MYS-59).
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
    Alpine.data('beitrag', function () {
      return Object.assign({
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        beitragId: '',
        beitrag: null,
        antworten: [],
        verlauf: [],
        vorlaeufig: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        adresse: '',
        adresseZeigen: false,
        kopiert: false,
        antwortText: '',
        antwortLaeuft: false,
        antwortErfolg: false,
        antwortAusfall: false,
        antwortFehlerText: '',
        antwortFehlerCode: '',
        antwortSchluessel: null,
        kontaktLaeuft: false,
        kontaktErfolg: false,
        kontaktFehlerText: '',
        kontaktFehlerCode: '',
        meldungGrund: '',
        meldungLaeuft: false,
        meldungErfolg: false,
        meldungFehlerText: '',
        meldungFehlerCode: '',
        zugesagt: false,
        dankeGesagt: false,
        zusageLaeuft: false,
        zusageMeldung: '',
        zusageFehlerText: '',
        zusageFehlerCode: '',
        beitrittLaeuft: false,
        beitrittMeldung: '',
        beitrittFehlerText: '',
        beitrittFehlerCode: '',
        initiativeOffen: false,
        initiativeTitel: '',
        initiativeZiel: '',
        initiativeLaeuft: false,
        initiativeMeldung: '',
        initiativeFehlerText: '',
        initiativeFehlerCode: '',
        zusagen: [],
        zusagelisteSichtbar: false,
        bearbeitenOffen: false,
        bearbeitenText: '',
        bearbeitenArt: 'nicht_bestimmt',
        bearbeitenKreis: 'nachbarschaft',
        bearbeitenZeit: '',
        bearbeitenLaeuft: false,
        bearbeitenErfolg: false,
        bearbeitenFehlerText: '',
        bearbeitenFehlerCode: '',
        loeschenFrage: false,
        loeschenLaeuft: false,
        loeschenFehlerText: '',
        loeschenFehlerCode: '',
        blockierenFrage: false,
        blockierenLaeuft: false,
        blockierenErfolg: false,
        blockierungAufgehoben: false,
        blockierenFehlerText: '',
        blockierenFehlerCode: '',
        sperreId: '',
        absageOffen: false,
        absageGrund: '',
        absageLaeuft: false,
        absageFehlerText: '',
        absageFehlerCode: '',
        terminBearbeitenOffen: false,
        terminTitel: '',
        terminBeginn: '',
        terminEnde: '',
        terminGanztaegig: false,
        terminBearbeitenLaeuft: false,
        terminBearbeitenFehlerText: '',
        terminBearbeitenFehlerCode: '',
        leihangebotLaeuft: false,
        leihangebotFehlerText: '',
        leihangebotFehlerCode: '',
        echtzeitLaeuft: false,
        echtzeitAusstehend: false,
        lesungGemerkt: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.beitragId = leseId();
          this.echtzeitEinrichten();
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.beitragId || !gueltigeId(this.beitragId)) {
            this.unbekannt();
            return;
          }
          await this.verlaufLaden();
        },

        echtzeitEinrichten() {
          var self = this;
          this.hinweisZuhörer = function (ereignis) {
            var bereich = ereignis && ereignis.detail ? ereignis.detail.bereich : '';
            if (bereich === 'board' || bereich === 'inbox') {
              self.echtzeitNachladen();
            }
          };
          this.abgleichZuhörer = function () {
            self.echtzeitNachladen();
          };
          document.addEventListener('mys:hinweis', this.hinweisZuhörer);
          document.addEventListener('mys:abgleich', this.abgleichZuhörer);
        },

        async echtzeitNachladen() {
          if (this.echtzeitLaeuft) {
            this.echtzeitAusstehend = true;
            return;
          }
          this.echtzeitLaeuft = true;
          try {
            await this.verlaufLaden(true);
          } finally {
            this.echtzeitLaeuft = false;
            if (this.echtzeitAusstehend) {
              this.echtzeitAusstehend = false;
              await this.echtzeitNachladen();
            }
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

        async verlaufLaden(ohneLaedt) {
          if (!ohneLaedt) {
            this.zustand = 'laedt';
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 404) {
              this.unbekannt();
              return;
            }
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.fehlerText = fehler.text;
              this.fehlerCode = fehler.code;
              this.zustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            this.beitrag = daten.beitrag || null;
            this.antworten = Array.isArray(daten.antworten) ? daten.antworten : [];
            this.verlauf = this.verlaufMitTrennern(this.antworten);
            if (!this.beitrag) {
              this.unbekannt();
              return;
            }
            this.zustand = 'gefuellt';
            await this.lesungVermerken();
            await this.zusagelisteLaden();
          } catch (e) {
            this.fehlerText = 'Der Beitrag konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        unbekannt() {
          this.fehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
          this.fehlerCode = 'nicht_gefunden';
          this.zustand = 'unbekannt';
        },

        async lesungVermerken() {
          // MYS-13-05, E-MYS-180: genau eine Lesung je Seitenaufruf, nur angemeldet und nie
          // fuer den eigenen Beitrag; 401, 404 und Netzfehler werden still verworfen.
          if (this.lesungGemerkt || !this.konto || !this.beitrag) {
            return;
          }
          if (!this.beitrag.verfasser_konto_id
            || this.beitrag.verfasser_konto_id === this.konto.konto_id) {
            return;
          }
          this.lesungGemerkt = true;
          try {
            await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId) + '/lesung',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
          } catch (e) {
            /* still verwerfen */
          }
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.beitragId || !gueltigeId(this.beitragId)) {
            this.unbekannt();
            return;
          }
          await this.verlaufLaden();
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        istFremderOrt() {
          return !!(this.beitrag && this.beitrag.ort_id && this.ort && this.beitrag.ort_id !== this.ort.ort_id);
        },

        personLink(id) {
          return Mys.PFADBASIS + 'person/' + encodeURIComponent(id);
        },

        darfAntworten() {
          return !!(this.konto
            && this.konto.zustand === 'aktiv'
            && this.konto.ortszugehoerigkeit_status === 'bestaetigt');
        },

        kreisText() {
          var kreis = this.beitrag && this.beitrag.kreis;
          if (kreis === 'heimatort') {
            return 'Mein Ort';
          }
          return 'Mein Ort und Nachbarorte';
        },

        darfKontakt() {
          return !!(this.konto
            && this.konto.zustand === 'aktiv'
            && this.konto.ortszugehoerigkeit_status === 'bestaetigt');
        },

        zeigeMitmachen() {
          return !!(this.beitrag
            && this.beitrag.art !== 'Gesuch'
            && this.beitrag.art !== 'Warnung');
        },

        eigenerBeitrag() {
          return !!(this.beitrag && this.beitrag.eigener_beitrag === true);
        },

        terminAbgesagt() {
          return !!(this.beitrag && this.beitrag.termin && this.beitrag.termin.zustand === 'abgesagt');
        },

        darfTerminAbsagen() {
          return !!(this.beitrag
            && this.beitrag.eigener_beitrag === true
            && this.beitrag.termin
            && this.beitrag.termin.zustand !== 'abgesagt');
        },

        darfTerminAendern() {
          return !!(this.beitrag
            && this.beitrag.eigener_beitrag === true
            && this.beitrag.termin
            && this.beitrag.termin.zustand !== 'abgesagt');
        },

        terminZeitraumText() {
          var t = this.beitrag && this.beitrag.termin;
          if (!t) {
            return '';
          }
          if (t.ganztaegig === true) {
            return 'Ganztägig';
          }
          return Mys.zeitText(t.beginn_am) + ' bis ' + Mys.zeitText(t.ende_am);
        },

        absageOeffnen() {
          this.absageOffen = true;
          this.absageFehlerText = '';
          this.absageFehlerCode = '';
        },

        absageAbbrechen() {
          this.absageOffen = false;
          this.absageFehlerText = '';
          this.absageFehlerCode = '';
        },

        async terminAbsagen() {
          if (this.absageLaeuft || !this.beitrag || !this.beitrag.termin) {
            return;
          }
          this.absageLaeuft = true;
          this.absageFehlerText = '';
          this.absageFehlerCode = '';
          try {
            var terminId = this.beitrag.termin.termin_id;
            var antwort = await fetch(
              Mys.API_BASIS + '/termine/' + encodeURIComponent(terminId) + '/absagen',
              {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({ absage_grund: (this.absageGrund || '').trim() })
              });
            if (antwort.status === 200) {
              this.absageOffen = false;
              await this.verlaufLaden(true);
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 400 || antwort.status === 403 || antwort.status === 404) {
              var fehler = await Mys.fehlerAus(antwort);
              this.absageFehlerText = fehler.text;
              this.absageFehlerCode = fehler.code;
              return;
            }
            var sonstiger = await Mys.fehlerAus(antwort);
            this.absageFehlerText = sonstiger.text;
            this.absageFehlerCode = sonstiger.code;
          } catch (e) {
            this.absageFehlerText = 'Die Absage konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.absageFehlerCode = 'netz';
          } finally {
            this.absageLaeuft = false;
          }
        },

        terminBearbeitenOeffnen() {
          var t = this.beitrag && this.beitrag.termin;
          if (!t) {
            return;
          }
          this.terminTitel = t.titel || '';
          this.terminBeginn = Mys.isoZuLokal(t.beginn_am);
          this.terminEnde = Mys.isoZuLokal(t.ende_am);
          this.terminGanztaegig = t.ganztaegig === true;
          this.terminBearbeitenFehlerText = '';
          this.terminBearbeitenFehlerCode = '';
          this.terminBearbeitenOffen = true;
        },

        terminBearbeitenAbbrechen() {
          this.terminBearbeitenOffen = false;
          this.terminBearbeitenFehlerText = '';
          this.terminBearbeitenFehlerCode = '';
        },

        terminLokalFeld(d) {
          function zwei(n) {
            return ('0' + n).slice(-2);
          }
          return d.getFullYear() + '-' + zwei(d.getMonth() + 1) + '-' + zwei(d.getDate())
            + 'T' + zwei(d.getHours()) + ':' + zwei(d.getMinutes());
        },

        terminGanztagsUmschalten() {
          if (!this.terminGanztaegig) {
            return;
          }
          var beginn = new Date(this.terminBeginn);
          if (isNaN(beginn.getTime())) {
            return;
          }
          var tag = new Date(beginn.getFullYear(), beginn.getMonth(), beginn.getDate(), 0, 0, 0);
          var folgetag = new Date(beginn.getFullYear(), beginn.getMonth(), beginn.getDate() + 1, 0, 0, 0);
          this.terminBeginn = this.terminLokalFeld(tag);
          this.terminEnde = this.terminLokalFeld(folgetag);
        },

        async terminAenderungSenden() {
          if (this.terminBearbeitenLaeuft || !this.beitrag || !this.beitrag.termin) {
            return;
          }
          var beginn = new Date(this.terminBeginn);
          var ende = new Date(this.terminEnde);
          if (isNaN(beginn.getTime()) || isNaN(ende.getTime())) {
            this.terminBearbeitenFehlerText = 'Bitte gib Beginn und Ende an.';
            this.terminBearbeitenFehlerCode = '400';
            return;
          }
          var ganztaegig = !!this.terminGanztaegig;
          var beginnIso;
          var endeIso;
          if (ganztaegig) {
            var tag = new Date(beginn.getFullYear(), beginn.getMonth(), beginn.getDate(), 0, 0, 0);
            var folgetag = new Date(beginn.getFullYear(), beginn.getMonth(), beginn.getDate() + 1, 0, 0, 0);
            beginnIso = tag.toISOString();
            endeIso = folgetag.toISOString();
          } else {
            beginnIso = beginn.toISOString();
            endeIso = ende.toISOString();
          }
          this.terminBearbeitenLaeuft = true;
          this.terminBearbeitenFehlerText = '';
          this.terminBearbeitenFehlerCode = '';
          try {
            var terminId = this.beitrag.termin.termin_id;
            var antwort = await fetch(
              Mys.API_BASIS + '/termine/' + encodeURIComponent(terminId),
              {
                method: 'PATCH',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({
                  titel: (this.terminTitel || '').trim(),
                  beschreibung: (this.beitrag && this.beitrag.text) || '',
                  beginn_am: beginnIso,
                  ende_am: endeIso,
                  zeitzone: this.beitrag.termin.zeitzone,
                  ganztaegig: ganztaegig,
                  sichtbarkeit: this.beitrag.termin.sichtbarkeit
                })
              });
            if (antwort.status === 200) {
              this.terminBearbeitenOffen = false;
              await this.verlaufLaden(true);
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 400 || antwort.status === 403 || antwort.status === 404) {
              var fehler = await Mys.fehlerAus(antwort);
              this.terminBearbeitenFehlerText = fehler.text;
              this.terminBearbeitenFehlerCode = fehler.code;
              return;
            }
            var sonstiger = await Mys.fehlerAus(antwort);
            this.terminBearbeitenFehlerText = sonstiger.text;
            this.terminBearbeitenFehlerCode = sonstiger.code;
          } catch (e) {
            this.terminBearbeitenFehlerText = 'Die Änderung konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.terminBearbeitenFehlerCode = 'netz';
          } finally {
            this.terminBearbeitenLaeuft = false;
          }
        },

        darfBlockieren() {
          return !!this.konto;
        },

        async zusageUmschalten() {
          if (this.zusageLaeuft) {
            return;
          }
          this.zusageLaeuft = true;
          this.zusageMeldung = '';
          this.zusageFehlerText = '';
          this.zusageFehlerCode = '';
          try {
            var pfad = Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId) + '/zusagen';
            var antwort;
            if (this.zugesagt) {
              antwort = await fetch(pfad, { method: 'DELETE', headers: { 'Accept': 'application/json' } });
              if (antwort.status === 204) {
                this.zugesagt = false;
                this.zusageMeldung = 'Deine Zusage ist zurückgenommen.';
                return;
              }
            } else {
              antwort = await fetch(pfad, { method: 'POST', headers: { 'Accept': 'application/json' } });
              if (antwort.status === 201 || antwort.status === 200) {
                this.zugesagt = true;
                this.zusageMeldung = 'Deine Zusage ist gesendet.';
                return;
              }
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.zusageFehlerText = 'Zum Mitmachen brauchst du ein Konto mit bestätigtem Ort.';
              this.zusageFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.zusageFehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
              this.zusageFehlerCode = '404';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.zusageFehlerText = fehler.text;
            this.zusageFehlerCode = fehler.code;
          } catch (e) {
            this.zusageFehlerText = 'Die Zusage konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.zusageFehlerCode = 'netz';
          } finally {
            this.zusageLaeuft = false;
          }
        },

        dankeUmschalten() {
          this.dankeGesagt = !this.dankeGesagt;
        },

        async beitrittUmschalten() {
          if (this.beitrittLaeuft || !this.beitrag || !this.beitrag.initiative_id) {
            return;
          }
          this.beitrittLaeuft = true;
          this.beitrittMeldung = '';
          this.beitrittFehlerText = '';
          this.beitrittFehlerCode = '';
          try {
            var initiativeId = this.beitrag.initiative_id;
            var antwort;
            if (this.beitrag.initiative_mitglied) {
              var kontoAntwort = await fetch(Mys.API_BASIS + '/konto', { headers: { 'Accept': 'application/json' } });
              if (kontoAntwort.status === 401) {
                window.location.assign('./anmelden.html');
                return;
              }
              if (!kontoAntwort.ok) {
                var kontoFehler = await Mys.fehlerAus(kontoAntwort);
                this.beitrittFehlerText = kontoFehler.text;
                this.beitrittFehlerCode = kontoFehler.code;
                return;
              }
              var kontoDaten = await kontoAntwort.json();
              var kontoId = kontoDaten && kontoDaten.konto_id ? kontoDaten.konto_id : '';
              if (!kontoId) {
                this.beitrittFehlerText = 'Der Austritt konnte nicht gespeichert werden.';
                this.beitrittFehlerCode = 'netz';
                return;
              }
              antwort = await fetch(
                Mys.API_BASIS + '/initiativen/' + encodeURIComponent(initiativeId)
                  + '/mitglieder/' + encodeURIComponent(kontoId),
                { method: 'DELETE', headers: { 'Accept': 'application/json' } });
              if (antwort.status === 204) {
                this.beitrittMeldung = 'Dein Austritt ist vollzogen.';
                await this.verlaufLaden(true);
                return;
              }
            } else {
              antwort = await fetch(
                Mys.API_BASIS + '/initiativen/' + encodeURIComponent(initiativeId) + '/mitglieder',
                { method: 'POST', headers: { 'Accept': 'application/json' } });
              if (antwort.status === 201 || antwort.status === 200) {
                this.beitrittMeldung = 'Dein Beitritt ist gespeichert.';
                await this.verlaufLaden(true);
                return;
              }
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.beitrittFehlerText = 'Zum Beitreten brauchst du ein Konto mit bestätigtem Ort.';
              this.beitrittFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.beitrittFehlerText = 'Diese Initiative gibt es nicht mehr.';
              this.beitrittFehlerCode = '404';
              return;
            }
            if (antwort.status === 409) {
              this.beitrittFehlerText = 'Der Beitritt konnte nicht gespeichert werden.';
              this.beitrittFehlerCode = '409';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.beitrittFehlerText = fehler.text;
            this.beitrittFehlerCode = fehler.code;
          } catch (e) {
            this.beitrittFehlerText = 'Der Beitritt konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.beitrittFehlerCode = 'netz';
          } finally {
            this.beitrittLaeuft = false;
          }
        },

        vorschlagAusText() {
          var text = (this.beitrag && this.beitrag.text) || '';
          var zeilen = text.trim().split('\n');
          for (var i = 0; i < zeilen.length; i++) {
            var zeile = zeilen[i].trim();
            if (zeile) {
              return zeile.length > 120 ? zeile.slice(0, 120).trim() : zeile;
            }
          }
          return '';
        },

        initiativeOeffnen() {
          var vorschlag = this.vorschlagAusText();
          this.initiativeTitel = vorschlag;
          this.initiativeZiel = vorschlag;
          this.initiativeMeldung = '';
          this.initiativeFehlerText = '';
          this.initiativeFehlerCode = '';
          this.initiativeOffen = true;
        },

        initiativeAbbrechen() {
          this.initiativeOffen = false;
          this.initiativeFehlerText = '';
          this.initiativeFehlerCode = '';
        },

        async initiativeGruenden() {
          if (this.initiativeLaeuft) {
            return;
          }
          this.initiativeLaeuft = true;
          this.initiativeMeldung = '';
          this.initiativeFehlerText = '';
          this.initiativeFehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/initiativen', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                ursprung_beitrag_id: this.beitragId,
                titel: (this.initiativeTitel || '').trim(),
                ziel: (this.initiativeZiel || '').trim()
              })
            });
            if (antwort.status === 201 || antwort.status === 200) {
              this.initiativeOffen = false;
              this.initiativeMeldung = 'Die Initiative ist angelegt.';
              await this.verlaufLaden(true);
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.initiativeFehlerText = 'Eine Initiative entsteht nur aus deinem eigenen, veröffentlichten Beitrag; Titel und Ziel dürfen nicht leer sein.';
              this.initiativeFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.initiativeFehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
              this.initiativeFehlerCode = '404';
              return;
            }
            if (antwort.status === 409) {
              this.initiativeFehlerText = 'Die Initiative konnte nicht eindeutig angelegt werden.';
              this.initiativeFehlerCode = '409';
              return;
            }
            if (antwort.status === 400) {
              this.initiativeFehlerText = 'Für die Initiative brauchst du einen Titel und ein Ziel.';
              this.initiativeFehlerCode = '400';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.initiativeFehlerText = fehler.text;
            this.initiativeFehlerCode = fehler.code;
          } catch (e) {
            this.initiativeFehlerText = 'Die Initiative konnte nicht angelegt werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.initiativeFehlerCode = 'netz';
          } finally {
            this.initiativeLaeuft = false;
          }
        },

        async zusagelisteLaden() {
          this.zusagen = [];
          this.zusagelisteSichtbar = false;
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId) + '/zusagen',
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 404) {
              this.unbekannt();
              return;
            }
            if (!antwort.ok) {
              return;
            }
            var daten = await antwort.json();
            this.zusagen = Array.isArray(daten) ? daten : [];
            this.zusagelisteSichtbar = true;
          } catch (e) {
            this.zusagelisteSichtbar = false;
          }
        },

        async kontaktAnfragen() {
          if (!this.darfKontakt() || this.kontaktLaeuft) {
            return;
          }
          this.kontaktLaeuft = true;
          this.kontaktErfolg = false;
          this.kontaktFehlerText = '';
          this.kontaktFehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/kontaktanfragen', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ bezugBeitragId: this.beitragId })
            });
            if (antwort.status === 201) {
              this.kontaktErfolg = true;
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.kontaktFehlerText = fehler.text;
            this.kontaktFehlerCode = fehler.code;
          } catch (e) {
            this.kontaktFehlerText = 'Die Anfrage konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.kontaktFehlerCode = 'netz';
          } finally {
            this.kontaktLaeuft = false;
          }
        },

        async meldungSenden() {
          if (this.meldungLaeuft) {
            return;
          }
          var grund = (this.meldungGrund || '').trim();
          if (!grund) {
            this.meldungErfolg = false;
            this.meldungFehlerText = 'Bitte gib einen Grund ein.';
            this.meldungFehlerCode = '400';
            return;
          }
          this.meldungLaeuft = true;
          this.meldungErfolg = false;
          this.meldungFehlerText = '';
          this.meldungFehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/meldungen', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ zielArt: 'beitrag', zielId: this.beitragId, grund: grund })
            });
            if (antwort.status === 201) {
              this.meldungGrund = '';
              this.meldungErfolg = true;
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.meldungFehlerText = 'Zum Melden brauchst du ein Konto mit bestätigtem Ort.';
              this.meldungFehlerCode = '403';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.meldungFehlerText = fehler.text;
            this.meldungFehlerCode = fehler.code;
          } catch (e) {
            this.meldungFehlerText = 'Die Meldung konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.meldungFehlerCode = 'netz';
          } finally {
            this.meldungLaeuft = false;
          }
        },

        schluesselErzeugen() {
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
        },

        zumAntwortfeld() {
          var feld = this.$refs.antwortfeld;
          if (feld) {
            feld.scrollIntoView({ block: 'center' });
            feld.focus();
          }
        },

        tagSchluessel(iso) {
          var d = new Date(iso);
          if (isNaN(d.getTime())) {
            return '';
          }
          return d.getFullYear() + '-' + (d.getMonth() + 1) + '-' + d.getDate();
        },

        tagText(iso) {
          var d = new Date(iso);
          if (isNaN(d.getTime())) {
            return '';
          }
          var heute = new Date();
          var gestern = new Date();
          gestern.setDate(gestern.getDate() - 1);
          if (this.tagSchluessel(iso) === this.tagSchluessel(heute.toISOString())) {
            return 'Heute';
          }
          if (this.tagSchluessel(iso) === this.tagSchluessel(gestern.toISOString())) {
            return 'Gestern';
          }
          var tt = ('0' + d.getDate()).slice(-2);
          var mm = ('0' + (d.getMonth() + 1)).slice(-2);
          return tt + '.' + mm + '.' + d.getFullYear();
        },

        verlaufMitTrennern(eintraege) {
          var liste = (eintraege || []).slice().sort(function (a, b) {
            var ta = new Date(a.veroeffentlicht_am).getTime();
            var tb = new Date(b.veroeffentlicht_am).getTime();
            return (isNaN(ta) ? 0 : ta) - (isNaN(tb) ? 0 : tb);
          });
          var letzterTag = '';
          var ergebnis = [];
          for (var i = 0; i < liste.length; i++) {
            var e = liste[i];
            var tag = this.tagSchluessel(e.veroeffentlicht_am);
            var trenner = tag !== letzterTag ? this.tagText(e.veroeffentlicht_am) : '';
            letzterTag = tag;
            ergebnis.push(Object.assign({}, e, {
              trenner: trenner,
              eingerueckt: !!(e.elternbeitrag_id && e.elternbeitrag_id !== this.beitragId),
              vorlaeufig: e.vorlaeufig === true
            }));
          }
          return ergebnis;
        },

        eingabeAnpassen() {
          var feld = this.$refs.antwortfeld;
          if (!feld) {
            return;
          }
          feld.style.height = 'auto';
          var maxHoehe = 24 * 6;
          feld.style.height = Math.min(feld.scrollHeight, maxHoehe) + 'px';
          feld.style.overflowY = feld.scrollHeight > maxHoehe ? 'auto' : 'hidden';
        },

        eingabeTaste(ereignis) {
          if (!ereignis || ereignis.key !== 'Enter') {
            return;
          }
          if (ereignis.shiftKey) {
            return;
          }
          ereignis.preventDefault();
          this.antwortSenden();
        },

        async antwortSenden() {
          if (!this.darfAntworten() || this.antwortLaeuft) {
            return;
          }
          var text = (this.antwortText || '').trim();
          if (text.length < 10 || text.length > 2000) {
            this.antwortErfolg = false;
            this.antwortAusfall = false;
            this.antwortFehlerText = 'Deine Antwort muss zwischen 10 und 2.000 Zeichen lang sein.';
            this.antwortFehlerCode = '400';
            return;
          }
          if (!this.antwortSchluessel) {
            this.antwortSchluessel = this.schluesselErzeugen();
          }
          this.antwortLaeuft = true;
          this.antwortErfolg = false;
          this.antwortAusfall = false;
          this.antwortFehlerText = '';
          this.antwortFehlerCode = '';
          this.vorlaeufig = {
            beitrag_id: 'vorlaeufig',
            anzeigename: (this.konto && this.konto.anzeigename) || '',
            text: text,
            veroeffentlicht_am: new Date().toISOString(),
            vorlaeufig: true
          };
          this.verlauf = this.verlaufMitTrennern(this.antworten.concat([this.vorlaeufig]));
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId) + '/antworten',
              {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({ text: text, idempotenz_schluessel: this.antwortSchluessel })
              });
            if (antwort.status === 201) {
              this.antwortSchluessel = null;
              this.antwortText = '';
              this.antwortErfolg = true;
              this.vorlaeufig = null;
              await this.verlaufLaden(true);
              return;
            }
            if (antwort.status === 503) {
              this.antwortSchluessel = null;
              this.antwortText = '';
              this.antwortAusfall = true;
              this.vorlaeufig = null;
              this.verlauf = this.verlaufMitTrennern(this.antworten);
              return;
            }
            this.antwortSchluessel = null;
            this.vorlaeufig = null;
            this.verlauf = this.verlaufMitTrennern(this.antworten);
            if (antwort.status === 401) {
              this.konto = null;
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.antwortFehlerText = fehler.text;
            this.antwortFehlerCode = fehler.code;
          } catch (e) {
            this.vorlaeufig = null;
            this.verlauf = this.verlaufMitTrennern(this.antworten);
            this.antwortFehlerText = 'Die Antwort konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.antwortFehlerCode = 'netz';
          } finally {
            this.antwortLaeuft = false;
          }
        },

        async bearbeitenOeffnen() {
          this.bearbeitenText = (this.beitrag && this.beitrag.text) || '';
          this.bearbeitenArt = (this.beitrag && this.beitrag.art) || 'nicht_bestimmt';
          this.bearbeitenKreis = (this.beitrag && this.beitrag.kreis) || 'nachbarschaft';
          this.bearbeitenZeit = Mys.isoZuLokal(this.beitrag && this.beitrag.zeitpunktAm);
          this.ortAuswahlVorbelegen(this.beitrag);
          this.bearbeitenErfolg = false;
          this.bearbeitenFehlerText = '';
          this.bearbeitenFehlerCode = '';
          this.bearbeitenOffen = true;
          if (this.ort && this.ort.ort_id) {
            await this.ortNachbarnLaden(this.ort.ort_id);
          }
        },

        bearbeitenAbbrechen() {
          this.bearbeitenOffen = false;
          this.bearbeitenFehlerText = '';
          this.bearbeitenFehlerCode = '';
        },

        async aenderungSenden() {
          if (this.bearbeitenLaeuft) {
            return;
          }
          var text = (this.bearbeitenText || '').trim();
          if (text.length < 10 || text.length > 2000) {
            this.bearbeitenErfolg = false;
            this.bearbeitenFehlerText = 'Der Text muss zwischen 10 und 2000 Zeichen lang sein.';
            this.bearbeitenFehlerCode = '400';
            return;
          }
          if (!this.ortAuswahlGueltig()) {
            this.bearbeitenErfolg = false;
            this.bearbeitenFehlerText = 'Bitte gib Breite und Länge an oder wähle einen anderen Ort.';
            this.bearbeitenFehlerCode = '400';
            return;
          }
          this.bearbeitenLaeuft = true;
          this.bearbeitenErfolg = false;
          this.bearbeitenFehlerText = '';
          this.bearbeitenFehlerCode = '';
          try {
            var koerper = {
              text: text,
              art: this.bearbeitenArt || 'nicht_bestimmt',
              kreis: this.bearbeitenKreis,
              ort: this.ortKoerper(),
              zeitpunktAm: Mys.lokalZuIso(this.bearbeitenZeit)
            };
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId),
              {
                method: 'PATCH',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify(koerper)
              });
            if (antwort.status === 200) {
              this.bearbeitenOffen = false;
              this.bearbeitenErfolg = true;
              await this.verlaufLaden(true);
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 400) {
              this.bearbeitenFehlerText = 'Der Text muss zwischen 10 und 2000 Zeichen lang sein.';
              this.bearbeitenFehlerCode = '400';
              return;
            }
            if (antwort.status === 403) {
              this.bearbeitenFehlerText = 'Nur der Verfasser darf seinen Beitrag bearbeiten.';
              this.bearbeitenFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.bearbeitenFehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
              this.bearbeitenFehlerCode = '404';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.bearbeitenFehlerText = fehler.text;
            this.bearbeitenFehlerCode = fehler.code;
          } catch (e) {
            this.bearbeitenFehlerText = 'Die Änderung konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.bearbeitenFehlerCode = 'netz';
          } finally {
            this.bearbeitenLaeuft = false;
          }
        },

        loeschenFragen() {
          this.loeschenFrage = true;
          this.loeschenFehlerText = '';
          this.loeschenFehlerCode = '';
        },

        loeschenAbbrechen() {
          this.loeschenFrage = false;
          this.loeschenFehlerText = '';
          this.loeschenFehlerCode = '';
        },

        async loeschenBestaetigen() {
          if (this.loeschenLaeuft) {
            return;
          }
          this.loeschenLaeuft = true;
          this.loeschenFehlerText = '';
          this.loeschenFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId),
              { method: 'DELETE', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 204) {
              window.location.assign('./');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.loeschenFehlerText = 'Nur der Verfasser darf seinen Beitrag löschen.';
              this.loeschenFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.loeschenFehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
              this.loeschenFehlerCode = '404';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.loeschenFehlerText = fehler.text;
            this.loeschenFehlerCode = fehler.code;
          } catch (e) {
            this.loeschenFehlerText = 'Der Beitrag konnte nicht gelöscht werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.loeschenFehlerCode = 'netz';
          } finally {
            this.loeschenLaeuft = false;
          }
        },

        async leihangebotZurueckziehen() {
          if (this.leihangebotLaeuft || !this.beitrag || !this.beitrag.leihangebot) {
            return;
          }
          this.leihangebotLaeuft = true;
          this.leihangebotFehlerText = '';
          this.leihangebotFehlerCode = '';
          try {
            var leihangebotId = this.beitrag.leihangebot.leihangebot_id;
            var antwort = await fetch(
              Mys.API_BASIS + '/leihangebote/' + encodeURIComponent(leihangebotId),
              {
                method: 'DELETE',
                credentials: 'same-origin',
                headers: { 'Accept': 'application/json' }
              });
            if (antwort.status === 204) {
              await this.verlaufLaden(true);
              return;
            }
            if (antwort.status === 401) {
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.leihangebotFehlerText = fehler.text;
            this.leihangebotFehlerCode = fehler.code;
          } catch (e) {
            this.leihangebotFehlerText = 'Das Leihangebot konnte nicht zurückgezogen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.leihangebotFehlerCode = 'netz';
          } finally {
            this.leihangebotLaeuft = false;
          }
        },

        blockierenFragen() {
          if (!this.darfBlockieren() || this.blockierenLaeuft) {
            return;
          }
          this.blockierenFrage = true;
          this.blockierenFehlerText = '';
          this.blockierenFehlerCode = '';
        },

        blockierenAbbrechen() {
          this.blockierenFrage = false;
          this.blockierenFehlerText = '';
          this.blockierenFehlerCode = '';
        },

        async blockierenBestaetigen() {
          if (this.blockierenLaeuft) {
            return;
          }
          this.blockierenLaeuft = true;
          this.blockierenFrage = false;
          this.blockierenErfolg = false;
          this.blockierungAufgehoben = false;
          this.blockierenFehlerText = '';
          this.blockierenFehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/sperren', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ bezugBeitragId: this.beitragId })
            });
            if (antwort.status === 201) {
              try {
                var daten = await antwort.json();
                this.sperreId = daten && daten.sperreId ? daten.sperreId : '';
              } catch (e) {
                this.sperreId = '';
              }
              this.blockierenErfolg = true;
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.blockierenFehlerText = 'Zum Blockieren brauchst du ein Konto mit bestätigtem Ort.';
              this.blockierenFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.blockierenFehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
              this.blockierenFehlerCode = '404';
              return;
            }
            if (antwort.status === 409) {
              this.blockierenFehlerText = 'Zwischen euch besteht bereits eine Blockierung.';
              this.blockierenFehlerCode = '409';
              return;
            }
            if (antwort.status === 400) {
              this.blockierenFehlerText = 'Den eigenen Beitrag kannst du nicht blockieren.';
              this.blockierenFehlerCode = '400';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.blockierenFehlerText = fehler.text;
            this.blockierenFehlerCode = fehler.code;
          } catch (e) {
            this.blockierenFehlerText = 'Die Blockierung konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.blockierenFehlerCode = 'netz';
          } finally {
            this.blockierenLaeuft = false;
          }
        },

        async blockierungAufheben() {
          if (this.blockierenLaeuft || !this.sperreId) {
            return;
          }
          this.blockierenLaeuft = true;
          this.blockierenFehlerText = '';
          this.blockierenFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/sperren/' + encodeURIComponent(this.sperreId),
              { method: 'DELETE', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 204) {
              this.sperreId = '';
              this.blockierenErfolg = false;
              this.blockierungAufgehoben = true;
              return;
            }
            if (antwort.status === 401) {
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.blockierenFehlerText = 'Nur die sperrende Person kann die Blockierung aufheben.';
              this.blockierenFehlerCode = '403';
              return;
            }
            if (antwort.status === 404) {
              this.blockierenFehlerText = 'Die Blockierung besteht nicht mehr.';
              this.blockierenFehlerCode = '404';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.blockierenFehlerText = fehler.text;
            this.blockierenFehlerCode = fehler.code;
          } catch (e) {
            this.blockierenFehlerText = 'Die Blockierung konnte nicht aufgehoben werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.blockierenFehlerCode = 'netz';
          } finally {
            this.blockierenLaeuft = false;
          }
        },

        async weiterempfehlen() {
          var adresse = window.location.href;
          this.adresse = adresse;
          this.kopiert = false;
          try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
              await navigator.clipboard.writeText(adresse);
              this.kopiert = true;
              this.adresseZeigen = false;
              return;
            }
          } catch (e) {
            /* Kopieren nicht erlaubt */
          }
          this.adresseZeigen = true;
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        },

        artAbzeichen(art) {
          return Mys.artAbzeichen(art);
        },

        ortZeile(beitrag) {
          return Mys.ortZeile(beitrag);
        },

        zeitZeile(zeitpunktAm) {
          return Mys.zeitZeile(zeitpunktAm);
        }
      }, Mys.ortAuswahlDaten());
    });
  });
})();
