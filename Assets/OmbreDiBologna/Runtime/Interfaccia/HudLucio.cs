using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'HUD in scena: legge Lucio, la notorietà, gli attrezzi, i punti d'interesse e le guardie e riempie il documento UXML
    /// con la logica pura di <see cref="CalcoloBussola"/>, <see cref="IndicatoreFuoriSchermo"/> e <see cref="TestoHud"/>.
    /// Gli elementi dei punti e degli indicatori si creano una volta e si riusano: a ogni fotogramma non si allocano elementi
    /// e si riscrivono i testi solo quando cambiano. Senza notorietà o attrezzi (Palestra, Bologna 1506) quei riquadri si nascondono.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudLucio : MonoBehaviour
    {
        const int Cardinali = 8;
        const int ScelteMassime = 3;
        const float RiprovaMappa = 1f;
        /// <summary>Per quanti fotogrammi si tengono le etichette sull'alfabeto di prova: basta perché il font prepari i glifi.</summary>
        const int FotogrammiPreriscaldamento = 2;

        [SerializeField] ControlloreLucio lucio;
        [SerializeField] NotorietaLucio notorieta;
        [SerializeField] AttrezziLucio attrezzi;
        [SerializeField] ConfigHud config;
        [SerializeField] Camera telecamera;

        readonly List<Vector2> posizioni = new();
        readonly List<string> nomi = new();
        readonly List<Label> segniPunti = new();
        readonly List<Label> segniGuardie = new();
        readonly List<Label> cardinali = new();
        readonly List<Label> voci = new();
        readonly Sottotitoli sottotitoli = new();
        readonly Sottotitoli messaggioMissione = new();
        readonly Sottotitoli avvisoTaccuino = new();
        readonly List<string> testiScelte = new();
        readonly List<Label> scelteBattuta = new();
        readonly List<Label> daPreriscaldare = new();

        int fotogrammiPreriscaldamento;
        bool battutaVisibile;
        string nomeBattuta = "";
        string testoBattuta = "";

        bool missioneVisibile;
        string testoMissioneTitolo = "";
        string testoMissioneObiettivo = "";
        string testoFacoltativi = "";

        VisualElement livelloPunti;
        Label segnoObiettivo;
        VisualElement livelloIndicatori;
        VisualElement riempimento;
        VisualElement rigaNotorieta;
        VisualElement pannelloAttrezzi;
        Label stelle;
        Label soldi;
        Label scelta;
        Label etichettaSottotitolo;
        Label etichettaNome;
        VisualElement elencoScelte;
        VisualElement pannelloMissione;
        Label missioneTitolo;
        Label missioneObiettivo;
        Label missioneFacoltativi;
        Label etichettaMessaggioMissione;
        Label etichettaAvviso;
        MappaCitta mappa;
        GestoreMissione gestoreMissione;
        float prossimaRicercaMappa;
        float prossimaRicercaGestore;
        int voceScelta = -1;
        string ultimeStelle = "";
        int ultimiSoldi = int.MinValue;
        string ultimaScelta = "";
        float ultimaSalute = -1f;

        /// <summary>Se l'opzione dei sottotitoli è accesa: la spegne <see cref="GestoreOpzioni"/>.</summary>
        public bool SottotitoliAttivi { get; set; } = true;

        /// <summary>Mostra un sottotitolo in basso al centro per i secondi dati; con l'opzione spenta non mostra niente.</summary>
        public void MostraSottotitolo(string testo, float secondi) => sottotitoli.Mostra(testo, secondi, SottotitoliAttivi);

        /// <summary>
        /// Una battuta di dialogo: nome del personaggio sopra, testo al centro e fino a tre scelte numerate sotto. Resta finché
        /// non arriva un'altra battuta o <see cref="NascondiBattuta"/>.
        /// </summary>
        public void MostraBattuta(string nome, string testo, IReadOnlyList<string> scelte)
        {
            nomeBattuta = nome ?? "";
            testoBattuta = testo ?? "";
            testiScelte.Clear();
            if (scelte != null)
                for (var i = 0; i < scelte.Count && i < ScelteMassime; i++)
                    testiScelte.Add(scelte[i] ?? "");
            battutaVisibile = true;
        }

        /// <summary>Toglie la battuta e le scelte dallo schermo.</summary>
        public void NascondiBattuta()
        {
            battutaVisibile = false;
            testiScelte.Clear();
        }

        /// <summary>Il riquadro della missione in alto a sinistra: titolo e obiettivo corrente.</summary>
        public void ImpostaMissione(string titolo, string obiettivo)
        {
            testoMissioneTitolo = titolo ?? "";
            testoMissioneObiettivo = obiettivo ?? "";
            missioneVisibile = true;
        }

        public void NascondiMissione() => missioneVisibile = false;

        /// <summary>Il testo scritto nel riquadro della missione: lo leggono le prove delle foto.</summary>
        public string MissioneMostrata => $"{testoMissioneTitolo} / {testoMissioneObiettivo}";

        /// <summary>Quello che le etichette del riquadro hanno davvero: per capire se il difetto è del disegno.</summary>
        public string MissioneDisegnata =>
            $"{missioneTitolo?.text} | {missioneObiettivo?.text} | {pannelloMissione?.resolvedStyle.display} | " +
            $"opacità {missioneTitolo?.resolvedStyle.opacity}";

        /// <summary>Riscrive subito il riquadro, senza aspettare il LateUpdate (cambio missione nelle prove).</summary>
        public void RinfrescaMissione()
        {
            if (Prepara() && !Preriscalda()) AggiornaMissione();
        }

        /// <summary>La riga dei facoltativi sotto l'obiettivo ("Salvati: 1/3"); testo vuoto la nasconde.</summary>
        public void ImpostaFacoltativi(string testo) => testoFacoltativi = testo ?? "";

        /// <summary>Un messaggio delle missioni (obiettivo completato, riuscita, fallita) per i secondi dati.</summary>
        public void MostraMessaggioMissione(string testo, float secondi) => messaggioMissione.Mostra(testo, secondi, true);

        /// <summary>
        /// Un avviso breve in alto al centro ("Nel taccuino: ...", "Oggi puoi vedere ..."): si vede anche coi sottotitoli
        /// spenti e non tocca la battuta del dialogo.
        /// </summary>
        public void MostraAvviso(string testo, float secondi) => avvisoTaccuino.Mostra(testo, secondi, true);

        /// <summary>Se un avviso è in mostra; le prove leggono questo e il testo.</summary>
        public bool AvvisoVisibile => avvisoTaccuino.Visibile;
        public string AvvisoInMostra => avvisoTaccuino.Testo;

        /// <summary>Se un sottotitolo è in mostra; le prove leggono questo e il testo.</summary>
        public bool SottotitoloVisibile => sottotitoli.Visibile;
        public string SottotitoloInMostra => sottotitoli.Testo;
        /// <summary>Se una battuta di dialogo è sullo schermo (per le prove).</summary>
        public bool BattutaVisibile => battutaVisibile;


        public void Imposta(ControlloreLucio lucio, NotorietaLucio notorieta, AttrezziLucio attrezzi, ConfigHud config,
            Camera telecamera)
        {
            this.lucio = lucio;
            this.notorieta = notorieta;
            this.attrezzi = attrezzi;
            this.config = config;
            this.telecamera = telecamera;
        }

        void LateUpdate()
        {
            if (!Prepara()) return;
            if (Preriscalda()) return;
            AggiornaSalute();
            AggiornaNotorieta();
            AggiornaAttrezzi();
            AggiornaBussola();
            AggiornaIndicatori();
            AggiornaMissione();
            AggiornaSottotitolo();
            AggiornaAvviso();
        }

        /// <summary>Trova gli elementi del documento e crea i pool; falso finché l'albero o Lucio non ci sono.</summary>
        bool Prepara()
        {
            if (config == null) return false;
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return false;
            // Se il documento ha rifatto il suo albero, gli elementi di prima vivono su un pannello vecchio: si riprendono.
            if (livelloPunti != null && livelloPunti.panel != albero.panel) AzzeraElementi();
            if (livelloPunti == null)
            {
                livelloPunti = albero.Q("punti-bussola");
                segnoObiettivo = albero.Q<Label>("obiettivo-bussola");
                if (segnoObiettivo != null) segnoObiettivo.style.color = config.ColoreObiettivo;
                livelloIndicatori = albero.Q("indicatori");
                riempimento = albero.Q("riempimento-salute");
                rigaNotorieta = albero.Q("notorieta-riga");
                pannelloAttrezzi = albero.Q("attrezzi");
                stelle = albero.Q<Label>("stelle");
                soldi = albero.Q<Label>("soldi");
                scelta = albero.Q<Label>("attrezzo-scelto");
                etichettaSottotitolo = albero.Q<Label>("sottotitolo");
                etichettaNome = albero.Q<Label>("sottotitolo-nome");
                elencoScelte = albero.Q("sottotitolo-scelte");
                CreaScelte();
                pannelloMissione = albero.Q("missione");
                missioneTitolo = albero.Q<Label>("missione-titolo");
                missioneObiettivo = albero.Q<Label>("missione-obiettivo");
                missioneFacoltativi = albero.Q<Label>("missione-facoltativi");
                etichettaMessaggioMissione = albero.Q<Label>("missione-messaggio");
                etichettaAvviso = albero.Q<Label>("avviso");
                for (var i = 0; i < Cardinali; i++) cardinali.Add(albero.Q<Label>($"cardinale-{i}"));
                for (var i = 0; i < TipiAttrezzo.Tutti.Length; i++) voci.Add(albero.Q<Label>($"voce-{i}"));
                if (livelloPunti == null || livelloIndicatori == null) return false;
                CreaPoolPunti();
                PreparaPreriscaldamento();
            }
            if (telecamera == null) telecamera = Camera.main;
            if (lucio == null) lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            return lucio != null && telecamera != null;
        }

        /// <summary>
        /// Le etichette che ricevono testo più tardi (sottotitoli, missione, messaggi e scelte) si scaldano all'avvio:
        /// senza, il font dinamico prepara i glifi alla prima battuta o al primo messaggio e ferma un fotogramma.
        /// </summary>
        void PreparaPreriscaldamento()
        {
            daPreriscaldare.Clear();
            AggiungiDaPreriscaldare(missioneTitolo, missioneObiettivo, etichettaMessaggioMissione, etichettaSottotitolo,
                etichettaNome, etichettaAvviso);
            foreach (var etichetta in scelteBattuta) AggiungiDaPreriscaldare(etichetta);
            fotogrammiPreriscaldamento = daPreriscaldare.Count > 0 ? FotogrammiPreriscaldamento : 0;
        }

        void AggiungiDaPreriscaldare(params Label[] etichette)
        {
            foreach (var etichetta in etichette)
                if (etichetta != null && !daPreriscaldare.Contains(etichetta)) daPreriscaldare.Add(etichetta);
        }

        /// <summary>
        /// Per un paio di fotogrammi scrive l'alfabeto intero in quelle etichette, invisibili: i glifi di ogni taglia
        /// restano nel font e la prima battuta non costa più. Vero finché dura, così gli aggiornamenti normali aspettano.
        /// </summary>
        bool Preriscalda()
        {
            if (fotogrammiPreriscaldamento <= 0) return false;
            foreach (var etichetta in daPreriscaldare)
            {
                etichetta.style.opacity = 0f;
                etichetta.style.display = DisplayStyle.Flex;
                etichetta.text = CaratteriHud.Tutti;
            }
            if (--fotogrammiPreriscaldamento > 0) return true;
            foreach (var etichetta in daPreriscaldare)
            {
                // Esplicito: StyleKeyword.Null lasciava l'opacità a zero e il riquadro Missione restava vuoto.
                etichetta.style.opacity = 1f;
                etichetta.text = "";
            }
            return false;
        }

        /// <summary>Dimentica gli elementi del vecchio albero, così il prossimo giro li rilegge dal documento.</summary>
        void AzzeraElementi()
        {
            livelloPunti = null;
            segnoObiettivo = null;
            gestoreMissione = null;
            livelloIndicatori = null;
            riempimento = null;
            rigaNotorieta = null;
            pannelloAttrezzi = null;
            stelle = null;
            soldi = null;
            scelta = null;
            etichettaSottotitolo = null;
            etichettaNome = null;
            elencoScelte = null;
            scelteBattuta.Clear();
            daPreriscaldare.Clear();
            fotogrammiPreriscaldamento = 0;
            battutaVisibile = false;
            testiScelte.Clear();
            pannelloMissione = null;
            missioneTitolo = null;
            missioneObiettivo = null;
            etichettaMessaggioMissione = null;
            etichettaAvviso = null;
            segniPunti.Clear();
            segniGuardie.Clear();
            cardinali.Clear();
            voci.Clear();
            voceScelta = -1;
            ultimeStelle = "";
            ultimiSoldi = int.MinValue;
            ultimaScelta = "";
            ultimaSalute = -1f;
        }

        void CreaPoolPunti()
        {
            while (segniPunti.Count < config.NumeroMassimoPunti)
            {
                var segno = new Label { pickingMode = PickingMode.Ignore };
                segno.AddToClassList("punto");
                segno.style.display = DisplayStyle.None;
                livelloPunti.Add(segno);
                segniPunti.Add(segno);
            }
        }

        void AggiornaSalute()
        {
            if (riempimento == null || lucio == null) return;
            var salute = lucio.SaluteAttuale;
            if (Mathf.Approximately(salute, ultimaSalute)) return;
            ultimaSalute = salute;
            riempimento.style.width = Length.Percent(TestoHud.FrazioneSalute(salute, lucio.SaluteMassima) * 100f);
        }

        void AggiornaNotorieta()
        {
            if (rigaNotorieta == null) return;
            var presente = notorieta != null && notorieta.Config != null;
            rigaNotorieta.style.display = presente ? DisplayStyle.Flex : DisplayStyle.None;
            if (!presente) return;
            var stelleTesto = TestoHud.Notorieta(notorieta.Livello, Notorieta.LivelloMassimo(notorieta.Config));
            if (stelleTesto != ultimeStelle && stelle != null)
            {
                ultimeStelle = stelleTesto;
                stelle.text = stelleTesto;
            }
            if (notorieta.Soldi != ultimiSoldi && soldi != null)
            {
                ultimiSoldi = notorieta.Soldi;
                soldi.text = $"{ultimiSoldi} soldi";
            }
        }

        void AggiornaAttrezzi()
        {
            if (pannelloAttrezzi == null) return;
            var presente = attrezzi != null && attrezzi.Scorta != null && attrezzi.Config != null;
            pannelloAttrezzi.style.display = presente ? DisplayStyle.Flex : DisplayStyle.None;
            if (!presente) return;
            var tipo = attrezzi.Ruota.Scelto;
            var indice = (int)tipo;
            if (indice != voceScelta)
            {
                voceScelta = indice;
                for (var i = 0; i < voci.Count; i++)
                    if (voci[i] != null) voci[i].EnableInClassList("voce--scelta", i == indice);
            }
            var quanti = attrezzi.Scorta.Quanti(tipo);
            var testo = $"{TestoHud.NomeAttrezzo(tipo)} {TestoHud.Scorta(quanti, attrezzi.Config.Parametri(tipo).Massimi)}";
            if (testo != ultimaScelta && scelta != null)
            {
                ultimaScelta = testo;
                scelta.text = testo;
            }
        }

        void AggiornaBussola()
        {
            if (livelloPunti == null) return;
            var giocatore = new Vector2(lucio.transform.position.x, lucio.transform.position.z);
            RaccogliPunti();
            var imbardata = lucio.Telecamera != null ? lucio.Telecamera.Imbardata : telecamera.transform.eulerAngles.y;
            var voci = CalcoloBussola.SullaStriscia(posizioni, giocatore, imbardata, config);
            for (var i = 0; i < segniPunti.Count; i++)
            {
                if (i >= voci.Count)
                {
                    segniPunti[i].style.display = DisplayStyle.None;
                    continue;
                }
                var segno = segniPunti[i];
                // Un segno sì e uno no in basso: i nomi vicini non si accavallano.
                segno.EnableInClassList("punto--basso", i % 2 == 1);
                segno.style.display = DisplayStyle.Flex;
                segno.style.left = Length.Percent(voci[i].X * 100f);
                var testo = TestoHud.NomeCorto(nomi[voci[i].Indice], config.CaratteriNomePunto);
                if (segno.text != testo) segno.text = testo;
            }
            for (var i = 0; i < cardinali.Count; i++)
            {
                if (cardinali[i] == null) continue;
                var x = CalcoloBussola.PosizioneAssoluta(i * (360f / Cardinali), imbardata, config.AmpiezzaBussola);
                var visibile = x >= 0f && x <= 1f;
                cardinali[i].style.display = visibile ? DisplayStyle.Flex : DisplayStyle.None;
                if (visibile) cardinali[i].style.left = Length.Percent(x * 100f);
            }
            AggiornaSegnoObiettivo(giocatore, imbardata);
        }

        /// <summary>
        /// Il segno dell'obiettivo attivo sulla striscia, in rubrica e con la distanza in metri; sparisce fuori
        /// dall'ampiezza o quando l'obiettivo non ha un posto da indicare.
        /// </summary>
        void AggiornaSegnoObiettivo(Vector2 giocatore, float imbardata)
        {
            if (segnoObiettivo == null) return;
            if (gestoreMissione == null && Time.unscaledTime >= prossimaRicercaGestore)
            {
                gestoreMissione = Object.FindAnyObjectByType<GestoreMissione>();
                prossimaRicercaGestore = Time.unscaledTime + RiprovaMappa;
            }
            if (gestoreMissione == null || !gestoreMissione.PosizioneObiettivo(out var posizione))
            {
                segnoObiettivo.style.display = DisplayStyle.None;
                return;
            }
            var voce = CalcoloBussola.CalcolaObiettivo(giocatore, new Vector2(posizione.x, posizione.z), imbardata, config);
            if (!voce.Visibile)
            {
                segnoObiettivo.style.display = DisplayStyle.None;
                return;
            }
            segnoObiettivo.style.display = DisplayStyle.Flex;
            segnoObiettivo.style.left = Length.Percent(voce.X * 100f);
            var testo = TestoHud.Obiettivo(voce.Distanza);
            if (segnoObiettivo.text != testo) segnoObiettivo.text = testo;
        }

        /// <summary>I punti della mappa (se c'è) più i <see cref="SegnaleBussola"/> attivi, senza allocare liste nuove.</summary>
        void RaccogliPunti()
        {
            posizioni.Clear();
            nomi.Clear();
            if (mappa == null && Time.unscaledTime >= prossimaRicercaMappa)
            {
                mappa = Object.FindAnyObjectByType<MappaCitta>();
                prossimaRicercaMappa = Time.unscaledTime + RiprovaMappa;
            }
            if (mappa != null)
                foreach (var punto in mappa.Punti)
                {
                    posizioni.Add(punto.Posizione);
                    nomi.Add(punto.Nome);
                }
            foreach (var segnale in SegnaleBussola.Attivi)
            {
                if (segnale == null) continue;
                var posizione = segnale.transform.position;
                posizioni.Add(new Vector2(posizione.x, posizione.z));
                nomi.Add(segnale.Nome);
            }
        }

        void AggiornaIndicatori()
        {
            if (livelloIndicatori == null) return;
            var pixel = new Vector2(telecamera.pixelWidth, telecamera.pixelHeight);
            var usati = 0;
            foreach (var guardia in Guardia.Attive)
            {
                if (guardia == null) continue;
                var categoria = TestoHud.Categoria(guardia.Sospetto, guardia.Stato, config.SospettoMinimo);
                if (categoria == CategoriaIndicatore.Nessuno) continue;
                var testa = guardia.transform.position + Vector3.up * guardia.Config.AltezzaOcchi;
                var viewport = telecamera.WorldToViewportPoint(testa);
                var indicatore = IndicatoreFuoriSchermo.Calcola(viewport, viewport.z, pixel, config.MargineIndicatori);
                if (!indicatore.Visibile) continue;
                var segno = SegnoGuardia(usati++);
                segno.style.display = DisplayStyle.Flex;
                segno.style.left = indicatore.Posizione.x - config.LatoIndicatore * 0.5f;
                segno.style.top = pixel.y - indicatore.Posizione.y - config.LatoIndicatore * 0.5f;
                segno.style.rotate = new Rotate(Angle.Degrees(90f - indicatore.Angolo));
                segno.style.color = Colore(categoria);
            }
            for (var i = usati; i < segniGuardie.Count; i++) segniGuardie[i].style.display = DisplayStyle.None;
        }

        Label SegnoGuardia(int indice)
        {
            while (segniGuardie.Count <= indice)
            {
                var segno = new Label("\u25B2") { pickingMode = PickingMode.Ignore };
                segno.AddToClassList("indicatore");
                segno.style.display = DisplayStyle.None;
                livelloIndicatori.Add(segno);
                segniGuardie.Add(segno);
            }
            return segniGuardie[indice];
        }

        Color Colore(CategoriaIndicatore categoria) => categoria switch
        {
            CategoriaIndicatore.Ricerca => config.ColoreRicerca,
            CategoriaIndicatore.Allarme => config.ColoreAllarme,
            _ => config.ColoreSospetto,
        };

        /// <summary>Titolo e obiettivo della missione in alto a sinistra, e il messaggio che sparisce da solo.</summary>
        void AggiornaMissione()
        {
            if (pannelloMissione == null) return;
            pannelloMissione.style.display = missioneVisibile ? DisplayStyle.Flex : DisplayStyle.None;
            if (missioneTitolo != null && missioneTitolo.text != testoMissioneTitolo) missioneTitolo.text = testoMissioneTitolo;
            if (missioneObiettivo != null && missioneObiettivo.text != testoMissioneObiettivo)
                missioneObiettivo.text = testoMissioneObiettivo;
            if (missioneFacoltativi != null)
            {
                var mostraFacoltativi = !string.IsNullOrEmpty(testoFacoltativi);
                missioneFacoltativi.style.display = mostraFacoltativi ? DisplayStyle.Flex : DisplayStyle.None;
                if (mostraFacoltativi && missioneFacoltativi.text != testoFacoltativi)
                    missioneFacoltativi.text = testoFacoltativi;
            }
            messaggioMissione.Aggiorna(Time.unscaledDeltaTime);
            if (etichettaMessaggioMissione == null) return;
            var visibile = messaggioMissione.Visibile;
            etichettaMessaggioMissione.style.display = visibile ? DisplayStyle.Flex : DisplayStyle.None;
            if (visibile && etichettaMessaggioMissione.text != messaggioMissione.Testo)
                etichettaMessaggioMissione.text = messaggioMissione.Testo;
        }

        /// <summary>Il riquadro del dialogo in basso al centro: nome, battuta e scelte, più i sottotitoli a tempo.</summary>
        void AggiornaSottotitolo()
        {
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            if (etichettaSottotitolo == null || etichettaSottotitolo.panel != albero.panel) RiprendiSottotitolo(albero);
            if (etichettaSottotitolo == null) return;
            sottotitoli.Aggiorna(Time.unscaledDeltaTime);

            var visibile = battutaVisibile ? !string.IsNullOrEmpty(testoBattuta) : sottotitoli.Visibile;
            etichettaSottotitolo.style.display = visibile ? DisplayStyle.Flex : DisplayStyle.None;
            var testo = battutaVisibile ? testoBattuta : sottotitoli.Testo;
            if (visibile && etichettaSottotitolo.text != testo) etichettaSottotitolo.text = testo;

            AggiornaNomeBattuta();
            AggiornaScelte();
        }

        /// <summary>L'avviso del taccuino in alto al centro, a tempo; sparisce da solo.</summary>
        void AggiornaAvviso()
        {
            if (etichettaAvviso == null) return;
            avvisoTaccuino.Aggiorna(Time.unscaledDeltaTime);
            var visibile = avvisoTaccuino.Visibile;
            etichettaAvviso.style.display = visibile ? DisplayStyle.Flex : DisplayStyle.None;
            if (visibile && etichettaAvviso.text != avvisoTaccuino.Testo) etichettaAvviso.text = avvisoTaccuino.Testo;
        }

        /// <summary>Se il documento ha rifatto l'albero, gli elementi di prima vivono su un pannello vecchio: si riprendono.</summary>
        void RiprendiSottotitolo(VisualElement albero)
        {
            etichettaSottotitolo = albero.Q<Label>("sottotitolo");
            etichettaNome = albero.Q<Label>("sottotitolo-nome");
            elencoScelte = albero.Q("sottotitolo-scelte");
            scelteBattuta.Clear();
            CreaScelte();
        }

        /// <summary>Tre etichette per le scelte, fatte una volta sola e riusate.</summary>
        void CreaScelte()
        {
            if (elencoScelte == null) return;
            while (scelteBattuta.Count < ScelteMassime)
            {
                var voce = new Label { pickingMode = PickingMode.Ignore };
                voce.AddToClassList("scelta-dialogo");
                voce.style.display = DisplayStyle.None;
                elencoScelte.Add(voce);
                scelteBattuta.Add(voce);
            }
        }

        void AggiornaNomeBattuta()
        {
            if (etichettaNome == null) return;
            var mostra = battutaVisibile && !string.IsNullOrEmpty(nomeBattuta);
            etichettaNome.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            if (!mostra) return;
            var nome = nomeBattuta.ToUpperInvariant();
            if (etichettaNome.text != nome) etichettaNome.text = nome;
        }

        void AggiornaScelte()
        {
            if (elencoScelte == null) return;
            var mostra = battutaVisibile && testiScelte.Count > 0;
            elencoScelte.style.display = mostra ? DisplayStyle.Flex : DisplayStyle.None;
            for (var i = 0; i < scelteBattuta.Count; i++)
            {
                var visibile = mostra && i < testiScelte.Count;
                scelteBattuta[i].style.display = visibile ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visibile) continue;
                var testo = $"{i + 1}. {testiScelte[i]}";
                if (scelteBattuta[i].text != testo) scelteBattuta[i].text = testo;
            }
        }
    }
}
