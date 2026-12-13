using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove del passo 5.12 C: i capitoli del menu (con un salvataggio a metà della missione 4: quattro aperti, gli altri
    /// chiusi; "sblocca tutto" li apre senza toccare salvataggio.json; il capitolo scelto riparte dall'obiettivo zero) e la
    /// schermata dei comandi (una riga per ogni azione di <see cref="MappaGiocatore"/>, dentro 1280x720, Indietro che torna
    /// alla schermata di prima), dal menu e dalla pausa di Bologna 1506. Scrivono una riga ESITO come le prove delle missioni.
    /// </summary>
    public static partial class ProvaGuardie
    {
        const int LarghezzaSchermo = 1280;
        const int AltezzaSchermo = 720;
        /// <summary>Quanto ogni riga e Indietro devono stare lontani dal bordo dello schermo (px).</summary>
        const float MargineDentroSchermo = 8f;
        static byte[] salvataggioCapitoli;
        static bool capitoliSenzaSalvataggioOk;
        static bool capitoliPrimaOk;
        static bool capitoliDopoOk;
        static bool capitoliSalvataggioIntatto;
        static bool capitoliOpzioniScritte;
        static bool capitoliMissioneDaZero;
        static bool capitoliFoglioNascosto;
        static string capitoliDettaglio = "";

        static bool comandiMenuAperto;
        static bool comandiPausaAperto;
        static bool comandiRigheOk;
        static bool comandiDentro;
        static bool comandiFoglioNascosto;
        static bool comandiIndietroPausa;
        static bool comandiIndietroGioco;
        static string comandiDettaglio = "";

        static void AggiungiProgrammiCapitoli()
        {
            Programmi["capitoli"] = new Prova { Durata = 16f, Caso = "capitoli", Scena = PercorsoMenu };
            Programmi["comandi"] = new Prova { Durata = 11f, Caso = "comandi", Scena = PercorsoMenu };
        }

        /// <summary>La riga ESITO delle prove dei capitoli e dei comandi; null per i casi che non ne hanno.</summary>
        static string EsitoCaso(Prova prova)
        {
            switch (prova.Caso)
            {
                case "capitoli":
                    var capitoliOk = capitoliSenzaSalvataggioOk && capitoliPrimaOk && capitoliDopoOk &&
                                     capitoliSalvataggioIntatto && capitoliOpzioniScritte && capitoliMissioneDaZero &&
                                     capitoliFoglioNascosto;
                    return $"ESITO {(capitoliOk ? "ok" : "no")}: {capitoliDettaglio}";
                case "comandi":
                    var comandiOk = comandiMenuAperto && comandiPausaAperto && comandiRigheOk && comandiDentro &&
                                    comandiFoglioNascosto && comandiIndietroPausa && comandiIndietroGioco;
                    return $"ESITO {(comandiOk ? "ok" : "no")}: {comandiDettaglio}";
                case CasoCaricamento:
                    return EsitoCaricamento();
                default:
                    return EsitoTaccuino(prova.Caso);
            }
        }

        static void PreparaCapitoli()
        {
            menuCaso = Object.FindAnyObjectByType<MenuPrincipale>();
            PreparaHudProva(menuCaso != null ? menuCaso.GetComponent<UIDocument>() : null);
            Directory.CreateDirectory(PercorsiDati.Cartella);
            // Le opzioni si leggono nello Start del menu, prima di questa prova: un "sblocca tutto" lasciato da una prova
            // precedente resta in memoria anche cancellando il file, e i capitoli sarebbero già tutti aperti.
            var opzioni = Object.FindAnyObjectByType<GestoreOpzioni>();
            if (opzioni != null) opzioni.SbloccaTutto = false;
            foreach (var file in new[]
                     {
                         PercorsiDati.Salvataggio, PercorsiDati.Opzioni,
                         PercorsiDati.Salvataggio + FileJson.SuffissoRotto, PercorsiDati.Salvataggio + FileJson.SuffissoVecchio,
                         PercorsiDati.Opzioni + FileJson.SuffissoRotto,
                     })
                if (File.Exists(file)) File.Delete(file);
            capitoliFoglioNascosto = false;
            // Prima senza salvataggio: Capitoli resta nel menu e apre solo "Il bando".
            Pianifica(0.15f, () => menuCaso.ApriCapitoli());
            Pianifica(0.35f, ControllaCapitoliSenzaSalvataggio);
            Pianifica(0.5f, () => menuCaso.Indietro());
            Pianifica(0.7f, PreparaSalvataggioCapitoli);
            Pianifica(1f, () => menuCaso.ApriCapitoli());
            Pianifica(1.4f, ControllaCapitoliPrima);
            Pianifica(1.8f, () => Foto("capitoli-1"));
            Pianifica(2.6f, SbloccaTuttiICapitoli);
            Pianifica(3.1f, ControllaCapitoliDopo);
            Pianifica(3.5f, () => Foto("capitoli-2"));
            Pianifica(4.2f, () => menuCaso.ScegliCapitolo(MissioniDelGioco.IdIlLumeDellAsinelli));
            // La scena di Bologna è grande: il primo obiettivo si legge quando il caricamento è finito.
            Pianifica(12.5f, ControllaCapitoloCaricato);
        }

        static void PreparaSalvataggioCapitoli()
        {
            if (menuCaso == null)
            {
                capitoliDettaglio = "menu assente";
                return;
            }
            var dati = new DatiSalvataggio
            {
                MissioneId = MissioniDelGioco.IdIlLumeDellAsinelli,
                IndiceObiettivo = 3,
                MissioniSbloccate = MissioniDelGioco.Ordine.Take(4).ToList(),
            };
            new FileSalvataggio(PercorsiDati.Salvataggio, menuCaso.Attrezzi).Salva(dati);
            // Il salvataggio è stato scritto dopo lo Start del menu: senza un nuovo AggiornaContinua la voce resterebbe
            // grigia, come nella prima foto dei capitoli. Non è un difetto del menu, è la prova che arriva in ritardo.
            menuCaso.AggiornaContinua();
            salvataggioCapitoli = File.ReadAllBytes(PercorsiDati.Salvataggio);
            Segna($"capitoli: salvataggio preparato a {MissioniDelGioco.IdIlLumeDellAsinelli} obiettivo 3, " +
                  $"{dati.MissioniSbloccate.Count} capitoli sbloccati, {salvataggioCapitoli.Length} byte");
        }

        static void ControllaCapitoliSenzaSalvataggio()
        {
            var stato = LeggiCapitoli();
            if (stato == null)
            {
                capitoliDettaglio = "elenco dei capitoli assente senza salvataggio";
                return;
            }
            var attivi = stato.Where(v => v.Attivo).Select(v => v.Id).ToArray();
            capitoliSenzaSalvataggioOk = stato.Count == MissioniDelGioco.Ordine.Count &&
                                        attivi.Length == 1 && attivi[0] == MissioniDelGioco.IdIlBando;
            Segna($"capitoli senza salvataggio: {stato.Count} voci, {attivi.Length} attiva " +
                  $"({string.Join(", ", attivi)}), foglio del menu nascosto {!FoglioMenuVisibile()}");
        }

        static void ControllaCapitoliPrima()
        {
            var stato = LeggiCapitoli();
            if (stato == null)
            {
                capitoliDettaglio = "elenco dei capitoli assente";
                return;
            }
            var prime = MissioniDelGioco.Ordine.Take(4).ToArray();
            var attesi = stato.Where(v => prime.Contains(v.Id) && v.Attivo).Select(v => v.Id).ToArray();
            capitoliPrimaOk = stato.Count(v => v.Attivo) == 4 && attesi.Length == 4;
            capitoliFoglioNascosto = !FoglioMenuVisibile();
            Segna($"capitoli prima dello sblocco: {stato.Count(v => v.Attivo)} attivi {stato.Count(v => !v.Attivo)} chiusi " +
                  $"(attesi 4 e {MissioniDelGioco.Ordine.Count - 4}); primi quattro attivi {string.Join(", ", attesi)}");
        }

        static void SbloccaTuttiICapitoli()
        {
            var toggle = menuCaso != null
                ? menuCaso.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>("sblocca-tutto")
                : null;
            if (toggle == null)
            {
                capitoliDettaglio = "interruttore sblocca tutto assente";
                return;
            }
            toggle.value = true;
            Segna($"capitoli: sblocca tutto acceso ({toggle.value})");
        }

        static void ControllaCapitoliDopo()
        {
            var stato = LeggiCapitoli();
            if (stato == null)
            {
                capitoliDettaglio = "elenco dei capitoli assente dopo lo sblocco";
                return;
            }
            capitoliDopoOk = stato.Count == MissioniDelGioco.Ordine.Count && stato.All(v => v.Attivo);
            var gestore = Object.FindAnyObjectByType<GestoreOpzioni>();
            var opzioniScritte = File.Exists(PercorsiDati.Opzioni);
            var sbloccaTutto = false;
            if (gestore != null && opzioniScritte)
            {
                var file = new FileOpzioni(PercorsiDati.Opzioni, gestore.Config);
                if (file.Carica(out var opzioni) && opzioni != null) sbloccaTutto = opzioni.SbloccaTutto;
            }
            capitoliOpzioniScritte = opzioniScritte && sbloccaTutto;
            var adesso = File.Exists(PercorsiDati.Salvataggio) ? File.ReadAllBytes(PercorsiDati.Salvataggio) : null;
            capitoliSalvataggioIntatto = adesso != null && salvataggioCapitoli != null && adesso.SequenceEqual(salvataggioCapitoli);
            Segna($"capitoli dopo lo sblocco: {stato.Count(v => v.Attivo)}/{stato.Count} attivi, opzioni.json {opzioniScritte} " +
                  $"sbloccaTutto {sbloccaTutto}, salvataggio.json {adesso?.Length ?? 0} byte intatto {capitoliSalvataggioIntatto}");
        }

        static void ControllaCapitoloCaricato()
        {
            var gestore = Object.FindAnyObjectByType<GestoreMissione>();
            var scena = SceneManager.GetActiveScene().name;
            // L'indice di avvio, non quello di adesso: nella missione 4 Lucio parte dentro i raggi dei primi due obiettivi e
            // li chiude da soli nei primi secondi, anche in una partita normale.
            var avvio = gestore != null ? gestore.IndiceDiAvvio : -1;
            var indice = gestore != null ? gestore.IndiceObiettivo : -1;
            capitoliMissioneDaZero = scena == MenuPrincipale.NomeScenaGioco && gestore != null && avvio == 0;
            Segna($"capitoli: dopo ScegliCapitolo scena {scena}, gestore {(gestore != null ? "presente" : "assente")}, " +
                  $"avvio {avvio} (il salvataggio diceva 3) ora {indice}, testo \"{(gestore != null ? gestore.TestoObiettivo : "")}\"");
            if (!capitoliMissioneDaZero)
                capitoliDettaglio += $"capitolo scelto non partito dall'obiettivo zero: scena {scena}, avvio {avvio}; ";
            if (!capitoliPrimaOk) capitoliDettaglio += "prima dello sblocco non c'erano 4 capitoli attivi; ";
            if (!capitoliDopoOk) capitoliDettaglio += "dopo lo sblocco non erano tutti attivi; ";
            if (!capitoliSalvataggioIntatto) capitoliDettaglio += "lo sblocco ha toccato salvataggio.json; ";
            if (!capitoliOpzioniScritte) capitoliDettaglio += "sblocca tutto non scritto in opzioni.json; ";
            if (!capitoliFoglioNascosto) capitoliDettaglio += "il foglio del titolo resta sotto i capitoli; ";
            if (!capitoliSenzaSalvataggioOk) capitoliDettaglio += "senza salvataggio non c'era solo Il bando; ";
        }

        sealed class VoceCapitolo
        {
            public string Id;
            public bool Attivo;
        }

        /// <summary>I pulsanti dei capitoli letti dal pannello del menu; null se la schermata non c'è.</summary>
        static List<VoceCapitolo> LeggiCapitoli()
        {
            if (menuCaso == null) return null;
            var elenco = menuCaso.GetComponent<UIDocument>().rootVisualElement.Q<ScrollView>("elenco-capitoli");
            if (elenco == null) return null;
            return elenco.Query<Button>().ToList()
                .Where(p => p.name != null && p.name.StartsWith("capitolo-", StringComparison.Ordinal))
                .Select(p => new VoceCapitolo
                {
                    Id = p.name["capitolo-".Length..],
                    Attivo = p.enabledSelf,
                }).ToList();
        }

        static void PreparaComandi()
        {
            menuCaso = Object.FindAnyObjectByType<MenuPrincipale>();
            PreparaHudProva(menuCaso != null ? menuCaso.GetComponent<UIDocument>() : null);
            Directory.CreateDirectory(PercorsiDati.Cartella);
            comandiFoglioNascosto = false;
            Pianifica(0.5f, () => menuCaso.ApriComandi());
            // Un passo dopo il cambio di stato: il pannello si ridisegna nel fotogramma dopo.
            Pianifica(0.9f, () => ControllaComandi("comandi dal menu", true));
            Pianifica(1.3f, () => Foto("comandi-1"));
            Pianifica(1.7f, () =>
            {
                menuCaso.Indietro();
                var pannello = Object.FindAnyObjectByType<PannelloComandi>();
                Segna($"comandi dal menu: Indietro -> pannello {(pannello != null && pannello.Aperta ? "ancora aperto" : "chiuso")}");
            });
            Pianifica(2.1f, () => SceneManager.LoadScene(MenuPrincipale.NomeScenaGioco));
            // Bologna è grande: la pausa si apre quando la scena ha finito di caricarsi.
            Pianifica(8f, () =>
            {
                schermateCaso = Object.FindAnyObjectByType<SchermateGioco>();
                var hud = Object.FindAnyObjectByType<HudLucio>();
                PreparaHudProva(hud != null ? hud.GetComponent<UIDocument>() : null);
                Segna($"comandi: Bologna 1506 caricata, schermate {(schermateCaso != null ? "presenti" : "assenti")}");
            });
            Pianifica(8.4f, () => schermateCaso.ApriPausa());
            Pianifica(8.8f, () => schermateCaso.ApriComandi());
            Pianifica(9.2f, () => ControllaComandi("comandi dalla pausa", false));
            Pianifica(9.6f, () => Foto("comandi-2"));
            Pianifica(10f, () =>
            {
                schermateCaso.Indietro();
                var pannello = Object.FindAnyObjectByType<PannelloComandi>();
                comandiIndietroPausa = schermateCaso.Schermata == SchermataGioco.Pausa &&
                                       (pannello == null || !pannello.Aperta);
                Segna($"comandi dalla pausa: Indietro -> schermata {schermateCaso.Schermata}, " +
                      $"pannello {(pannello != null && pannello.Aperta ? "aperto" : "chiuso")}");
            });
            Pianifica(10.4f, () =>
            {
                schermateCaso.Indietro();
                comandiIndietroGioco = schermateCaso.Schermata == SchermataGioco.Gioco;
                Segna($"comandi dalla pausa: secondo Indietro -> schermata {schermateCaso.Schermata}");
                if (!comandiIndietroPausa) comandiDettaglio += "Indietro dai comandi non è tornato alla pausa; ";
                if (!comandiIndietroGioco) comandiDettaglio += "Indietro dalla pausa non è tornato al gioco; ";
                if (!comandiMenuAperto) comandiDettaglio += "i comandi non si sono aperti dal menu; ";
                if (!comandiPausaAperto) comandiDettaglio += "i comandi non si sono aperti dalla pausa; ";
                if (!comandiRigheOk) comandiDettaglio += "mancano righe rispetto alla mappa; ";
                if (!comandiDentro) comandiDettaglio += "una riga o Indietro esce da 1280x720 col margine; ";
                if (!comandiFoglioNascosto) comandiDettaglio += "il foglio del titolo resta sotto i comandi; ";
            });
        }

        static void ControllaComandi(string nome, bool dalMenu)
        {
            var pannello = Object.FindAnyObjectByType<PannelloComandi>();
            var documento = pannello != null ? pannello.GetComponent<UIDocument>() : null;
            var radice = documento != null ? documento.rootVisualElement : null;
            if (pannello == null || radice == null)
            {
                comandiDettaglio += $"{nome}: pannello assente; ";
                return;
            }
            if (dalMenu)
            {
                comandiMenuAperto = pannello.Aperta;
                comandiFoglioNascosto = !FoglioMenuVisibile();
            }
            else comandiPausaAperto = pannello.Aperta;
            var mappa = MappaGiocatore.Crea();
            var righe = ElencoComandi.Da(mappa);
            var azioni = mappa.actions.Select(a => a.name).ToList();
            mappa.Dispose();
            var coperte = azioni.Where(nomeAzione => righe.Any(riga => riga.Azione == nomeAzione)).ToList();
            var righeNelPannello = ContaRighe(radice.Q("colonna-sinistra")) + ContaRighe(radice.Q("colonna-destra"));
            comandiRigheOk = coperte.Count == azioni.Count && righe.Count == azioni.Count && righeNelPannello == righe.Count;
            var foglio = radice.Q(className: "foglio-comandi");
            var limiti = foglio != null ? foglio.worldBound : Rect.zero;
            // Ogni riga e il pulsante Indietro, non solo il riquadro: il difetto era l'ultima riga tagliata in basso.
            var righeFuori = new List<string>();
            foreach (var riga in radice.Query(className: "riga-comando").ToList())
                if (!DentroConMargine(riga.worldBound)) righeFuori.Add(riga.Q<Label>(className: "azione-comando")?.text ?? "?");
            var indietro = radice.Q<Button>("indietro");
            var indietroDentro = indietro != null && DentroConMargine(indietro.worldBound);
            var foglioDentro = foglio != null && DentroConMargine(limiti);
            comandiDentro = foglioDentro && righeFuori.Count == 0 && indietroDentro;
            var pannelloLargo = radice.resolvedStyle.width;
            var pannelloAlto = radice.resolvedStyle.height;
            Segna($"{nome}: aperto {pannello.Aperta}, azioni {azioni.Count} righe {righe.Count} nel pannello " +
                  $"{righeNelPannello} coperte {coperte.Count}/{azioni.Count}; righe fuori {righeFuori.Count}, " +
                  $"Indietro dentro {indietroDentro}; riquadro " +
                  $"x {limiti.xMin:0.0}..{limiti.xMax:0.0} y {limiti.yMin:0.0}..{limiti.yMax:0.0} " +
                  $"dentro {LarghezzaSchermo}x{AltezzaSchermo} con margine {MargineDentroSchermo} {comandiDentro}; " +
                  $"pannello {pannelloLargo:0}x{pannelloAlto:0}");
            if (righeFuori.Count > 0) Segna($"{nome}: righe fuori dallo schermo: {string.Join(", ", righeFuori)}");
            if (!indietroDentro && indietro != null)
                Segna($"{nome}: Indietro y {indietro.worldBound.yMin:0.0}..{indietro.worldBound.yMax:0.0}");
            if (coperte.Count != azioni.Count)
                Segna($"comandi senza riga: {string.Join(", ", azioni.Except(coperte))}");
        }

        static int ContaRighe(VisualElement colonna) =>
            colonna == null ? 0 : colonna.Children().Count(c => c.ClassListContains("riga-comando"));

        /// <summary>Vero se il rettangolo sta dentro 1280x720 con almeno <see cref="MargineDentroSchermo"/> px per lato.</summary>
        static bool DentroConMargine(Rect rettangolo) =>
            rettangolo.xMin >= MargineDentroSchermo && rettangolo.yMin >= MargineDentroSchermo &&
            rettangolo.xMax <= LarghezzaSchermo - MargineDentroSchermo &&
            rettangolo.yMax <= AltezzaSchermo - MargineDentroSchermo;

        /// <summary>Il foglio del titolo del menu, che deve sparire sotto capitoli e comandi.</summary>
        static bool FoglioMenuVisibile()
        {
            if (menuCaso == null) return false;
            var foglio = menuCaso.GetComponent<UIDocument>().rootVisualElement.Q("foglio");
            return foglio != null && foglio.resolvedStyle.display != DisplayStyle.None;
        }
    }
}
