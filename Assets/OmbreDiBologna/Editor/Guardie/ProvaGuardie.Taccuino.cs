using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove del passo 7.1 C, il taccuino dei luoghi in Bologna 1506. taccuino: la piazza si scopre arrivandoci, un luogo
    /// lontano resta chiuso, le Due Torri si scoprono dopo il teletrasporto con l'avviso dell'HUD, poi la pausa, il taccuino
    /// con la scheda delle Due Torri e quella di un luogo non visitato, Indietro che torna alla pausa e il salvataggio con
    /// versione 7 e LuoghiScoperti. taccuino-pianta: l'osservazione dall'Asinelli scopre i luoghi entro il suo raggio e non
    /// quelli fuori, la mappa mostra i rombi dei luoghi scoperti, il taccuino si apre dalla mappa e Indietro torna lì.
    /// Scrivono una riga ESITO come le altre prove delle schermate.
    /// </summary>
    public static partial class ProvaGuardie
    {
        const string CasoTaccuino = "taccuino";
        const string CasoTaccuinoPianta = "taccuino-pianta";
        const string LuogoPiazza = "piazza-maggiore";
        const string LuogoTorri = "due-torri";
        const string LuogoLontano = "rocca-di-galliera";
        const string Asinelli = "Torre degli Asinelli";
        const string AvvisoTaccuino = "Nel taccuino: ";
        /// <summary>Dal centro dell'Asinelli ci si mette di lato, fuori dal blocco della torre ma dentro i 20 m delle Due Torri.</summary>
        const float ScostamentoDalleTorri = 12f;
        /// <summary>
        /// Il raggio dell'osservazione simulata: l'Asinelli in scena arriva al massimo della config (1200 m) e vedrebbe
        /// tutta la città, quindi con quello non si può controllare che i luoghi fuori dal raggio restino chiusi.
        /// </summary>
        const float RaggioSimulato = 250f;

        static TaccuinoLucio taccuinoCaso;
        static PannelloTaccuino pannelloTaccuinoCaso;
        static readonly HashSet<string> taccuinoAttese = new(StringComparer.Ordinal);
        static readonly HashSet<string> taccuinoFuori = new(StringComparer.Ordinal);
        static readonly HashSet<string> taccuinoPrima = new(StringComparer.Ordinal);

        static bool taccuinoPiazzaOk;
        static bool taccuinoLontanoOk;
        static bool taccuinoTorriOk;
        static bool taccuinoAvvisoOk;
        static bool taccuinoPausaOk;
        static bool taccuinoApertoOk;
        static bool taccuinoElencoOk;
        static bool taccuinoSchedaOk;
        static bool taccuinoNonScopertaOk;
        static bool taccuinoIndietroOk;
        static bool taccuinoSalvataggioOk;
        static bool taccuinoTorreOk;
        static bool taccuinoFuoriOk;
        static bool taccuinoTorreRealeOk;
        static int taccuinoScopertiPrimaDellaTorre;
        static bool taccuinoSegniOk;
        static bool taccuinoDaMappaOk;
        static bool taccuinoTornatoOk;
        static string taccuinoDettaglio = "";
        static int taccuinoDentro;
        static int taccuinoOltre;
        static int taccuinoRombi = -1;
        static int taccuinoRombiAttesi;
        static int taccuinoScopertiFinali;

        static void AggiungiProgrammiTaccuino()
        {
            Programmi[CasoTaccuino] = new Prova { Durata = 13f, Caso = CasoTaccuino, Scena = PercorsoBologna };
            Programmi[CasoTaccuinoPianta] = new Prova
            {
                Durata = 10f, Caso = CasoTaccuinoPianta, Scena = PercorsoBologna,
                Programma = new[] { Premi(3.6f, 3.75f, Key.M) },
            };
        }

        /// <summary>La riga ESITO dei due casi; null per le altre prove.</summary>
        static string EsitoTaccuino(string caso)
        {
            if (caso == CasoTaccuino)
            {
                var ok = taccuinoPiazzaOk && taccuinoLontanoOk && taccuinoTorriOk && taccuinoAvvisoOk && taccuinoPausaOk &&
                         taccuinoApertoOk && taccuinoElencoOk && taccuinoSchedaOk && taccuinoNonScopertaOk &&
                         taccuinoIndietroOk && taccuinoSalvataggioOk;
                Manca(caso, ok);
                if (!ok) return $"ESITO no: {taccuinoDettaglio}";
                return "ESITO ok: piazza-maggiore scoperta arrivandoci, la rocca di Galliera resta chiusa, due-torri scoperta " +
                       "con l'avviso, pausa e taccuino aperti, scheda delle Due Torri e scheda \"non ancora visitato\", " +
                       $"Indietro alla pausa, salvataggio v7 con {taccuinoScopertiFinali} luoghi";
            }
            if (caso == CasoTaccuinoPianta)
            {
                var ok = taccuinoTorreOk && taccuinoFuoriOk && taccuinoTorreRealeOk && taccuinoSegniOk &&
                         taccuinoDaMappaOk && taccuinoTornatoOk;
                Manca(caso, ok);
                if (!ok) return $"ESITO no: {taccuinoDettaglio}";
                return $"ESITO ok: osservazione ridotta, {taccuinoDentro} luoghi entro il raggio scoperti e {taccuinoOltre} fuori " +
                       $"chiusi; l'Asinelli ne scopre {taccuinoScopertiFinali}, la mappa ha {taccuinoRombi} segni " +
                       $"(attesi {taccuinoRombiAttesi}), il taccuino si apre dalla mappa e Indietro torna lì";
            }
            return null;
        }

        /// <summary>Il motivo del no, quando la prova non è riuscita: il dettaglio da solo non dice cosa è mancato.</summary>
        static void Manca(string caso, bool ok)
        {
            if (ok) return;
            if (caso == CasoTaccuino)
            {
                if (!taccuinoPiazzaOk) taccuinoDettaglio += "piazza-maggiore non scoperta arrivandoci; ";
                if (!taccuinoLontanoOk) taccuinoDettaglio += $"un luogo lontano ({LuogoLontano}) è scoperto; ";
                if (!taccuinoTorriOk) taccuinoDettaglio += "due-torri non scoperta dopo il teletrasporto; ";
                if (!taccuinoAvvisoOk) taccuinoDettaglio += "l'avviso della scoperta non si è visto; ";
                if (!taccuinoPausaOk) taccuinoDettaglio += "la pausa non si è aperta; ";
                if (!taccuinoApertoOk) taccuinoDettaglio += "il taccuino non si è aperto; ";
                if (!taccuinoElencoOk) taccuinoDettaglio += "l'elenco del taccuino non ha una voce per scheda; ";
                if (!taccuinoSchedaOk) taccuinoDettaglio += "la scheda delle Due Torri non si è mostrata; ";
                if (!taccuinoNonScopertaOk) taccuinoDettaglio += "la scheda di un luogo non visitato non dice di non essere scoperta; ";
                if (!taccuinoIndietroOk) taccuinoDettaglio += "Indietro dal taccuino non è tornato alla pausa; ";
                if (!taccuinoSalvataggioOk) taccuinoDettaglio += "il salvataggio non ha LuoghiScoperti o la versione 7; ";
            }
            else
            {
                if (!taccuinoTorreOk) taccuinoDettaglio += "i luoghi entro il raggio (simulato) della torre non sono tutti scoperti; ";
                if (!taccuinoFuoriOk) taccuinoDettaglio += "si è scoperto un luogo fuori dal raggio della torre; ";
                if (!taccuinoTorreRealeOk) taccuinoDettaglio += "l'osservazione dall'Asinelli non ha scoperto i luoghi che vede; ";
                if (!taccuinoSegniOk) taccuinoDettaglio += "la mappa non mostra i segni dei luoghi scoperti; ";
                if (!taccuinoDaMappaOk) taccuinoDettaglio += "il taccuino non si è aperto dalla mappa; ";
                if (!taccuinoTornatoOk) taccuinoDettaglio += "Indietro dal taccuino non è tornato alla mappa; ";
            }
        }

        static void PreparaTaccuino()
        {
            AzzeraTaccuino();
            schermateCaso = Object.FindAnyObjectByType<SchermateGioco>();
            taccuinoCaso = Object.FindAnyObjectByType<TaccuinoLucio>();
            pannelloTaccuinoCaso = Object.FindAnyObjectByType<PannelloTaccuino>();
            PreparaHudProva(hudCaso != null ? hudCaso.GetComponent<UIDocument>() : null);
            // La prova parte da una partita nuova: un salvataggio lasciato da prima riempirebbe il taccuino di luoghi già visti.
            PulisciSalvataggio();
            if (taccuinoCaso == null || schermateCaso == null || pannelloTaccuinoCaso == null)
            {
                taccuinoDettaglio = $"taccuino {taccuinoCaso != null}, schermate {schermateCaso != null}, pannello {pannelloTaccuinoCaso != null}; ";
                return;
            }
            taccuinoCaso.Scoperte.Carica(Array.Empty<string>());
            Pianifica(0.3f, () => Segna($"taccuino: scena {SceneManager.GetActiveScene().name} missione {MissioneAttiva()} " +
                                        $"lucio {F(lucioCaso.transform.position)} schede {taccuinoCaso.Schede.Count} " +
                                        $"posti {taccuinoCaso.Posti.Count} scoperti nessuno"));
            Pianifica(0.6f, () => Segna($"taccuino prima dell'arrivo: piazza-maggiore scoperta {taccuinoCaso.HaScoperto(LuogoPiazza)}, " +
                                        $"due-torri {taccuinoCaso.HaScoperto(LuogoTorri)}, {LuogoLontano} {taccuinoCaso.HaScoperto(LuogoLontano)}"));
            Pianifica(1.4f, VaiAllaPiazza);
            Pianifica(2.8f, ControllaPiazza);
            Pianifica(3.4f, VaiAlleDueTorri);
            Pianifica(4.2f, ControllaDueTorri);
            Pianifica(4.5f, () => Foto("05-avviso-scoperta"));
            Pianifica(6f, () => schermateCaso.ApriPausa());
            Pianifica(6.5f, ControllaPausa);
            Pianifica(6.8f, () => Foto("01-pausa"));
            Pianifica(7.4f, () => schermateCaso.ApriTaccuino());
            Pianifica(7.9f, ControllaTaccuino);
            Pianifica(8.2f, () => Foto("02-taccuino-elenco"));
            Pianifica(8.8f, () => schermateCaso.MostraScheda(LuogoTorri));
            Pianifica(9.3f, ControllaScheda);
            Pianifica(9.6f, () => Foto("03-scheda-due-torri"));
            Pianifica(10.2f, () => schermateCaso.MostraScheda(LuogoLontano));
            Pianifica(10.7f, ControllaNonScoperta);
            Pianifica(11f, () => Foto("04-scheda-non-scoperta"));
            Pianifica(11.6f, () => schermateCaso.Indietro());
            Pianifica(12.1f, ControllaIndietro);
        }

        static void PreparaTaccuinoPianta()
        {
            AzzeraTaccuino();
            schermateCaso = Object.FindAnyObjectByType<SchermateGioco>();
            taccuinoCaso = Object.FindAnyObjectByType<TaccuinoLucio>();
            pannelloTaccuinoCaso = Object.FindAnyObjectByType<PannelloTaccuino>();
            mappaLucioCaso = Object.FindAnyObjectByType<MappaLucio>();
            PreparaHudProva(hudCaso != null ? hudCaso.GetComponent<UIDocument>() : null);
            PulisciSalvataggio();
            if (taccuinoCaso == null || schermateCaso == null || mappaLucioCaso == null)
            {
                taccuinoDettaglio = $"taccuino {taccuinoCaso != null}, schermate {schermateCaso != null}, mappa {mappaLucioCaso != null}; ";
                return;
            }
            taccuinoCaso.Scoperte.Carica(Array.Empty<string>());
            Pianifica(0.3f, () => Segna($"taccuino-pianta: scena {SceneManager.GetActiveScene().name} missione {MissioneAttiva()} " +
                                        $"torri {TorreOsservazione.Attive.Count}; {DiagnosticaTaccuino()}"));
            Pianifica(1.2f, OsservaConRaggioRidotto);
            Pianifica(2f, ControllaOsservazione);
            Pianifica(2.8f, OsservaDallAsinelli);
            Pianifica(3.5f, ControllaTorreReale);
            Pianifica(4.6f, ControllaMappa);
            Pianifica(4.9f, () => Foto("01-mappa-segni"));
            Pianifica(5.6f, () => schermateCaso.ApriTaccuino());
            Pianifica(6.1f, ControllaTaccuinoDaMappa);
            Pianifica(6.4f, () => Foto("02-taccuino-da-mappa"));
            Pianifica(7.1f, () => schermateCaso.Indietro());
            Pianifica(7.6f, ControllaRitornoAllaMappa);
        }

        static void AzzeraTaccuino()
        {
            taccuinoPiazzaOk = false;
            taccuinoLontanoOk = false;
            taccuinoTorriOk = false;
            taccuinoAvvisoOk = false;
            taccuinoPausaOk = false;
            taccuinoApertoOk = false;
            taccuinoElencoOk = false;
            taccuinoSchedaOk = false;
            taccuinoNonScopertaOk = false;
            taccuinoIndietroOk = false;
            taccuinoSalvataggioOk = false;
            taccuinoTorreOk = false;
            taccuinoFuoriOk = false;
            taccuinoTorreRealeOk = false;
            taccuinoScopertiPrimaDellaTorre = 0;
            taccuinoSegniOk = false;
            taccuinoDaMappaOk = false;
            taccuinoTornatoOk = false;
            taccuinoDettaglio = "";
            taccuinoDentro = 0;
            taccuinoOltre = 0;
            taccuinoRombi = -1;
            taccuinoRombiAttesi = 0;
            taccuinoScopertiFinali = 0;
            taccuinoAttese.Clear();
            taccuinoFuori.Clear();
            taccuinoPrima.Clear();
        }

        /// <summary>Il file della partita si cancella all'inizio: la prova non legge e non allunga i luoghi di un'altra.</summary>
        static void PulisciSalvataggio()
        {
            Directory.CreateDirectory(PercorsiDati.Cartella);
            foreach (var file in new[] { PercorsiDati.Salvataggio, PercorsiDati.Salvataggio + FileJson.SuffissoRotto,
                         PercorsiDati.Salvataggio + FileJson.SuffissoVecchio })
                if (File.Exists(file)) File.Delete(file);
        }

        static string MissioneAttiva()
        {
            var avvio = Object.FindAnyObjectByType<AvvioMissione>();
            return avvio != null && !string.IsNullOrEmpty(avvio.Id) ? avvio.Id : "-";
        }

        /// <summary>Il suolo sotto un punto in pianta: un raggio dall'alto, se no una quota bassa (la distanza è in pianta).</summary>
        static Vector3 SulTerreno(Vector2 piano)
        {
            var da = new Vector3(piano.x, 200f, piano.y);
            if (Physics.Raycast(da, Vector3.down, out var colpo, 400f, ~0, QueryTriggerInteraction.Ignore))
                return colpo.point + Vector3.up * 0.1f;
            return new Vector3(piano.x, 0.2f, piano.y);
        }

        static void VaiAllaPiazza()
        {
            var posto = taccuinoCaso.Posti.FirstOrDefault(p => p.Id == LuogoPiazza);
            if (posto == null)
            {
                taccuinoDettaglio += "nessun posto in pianta per piazza-maggiore; ";
                return;
            }
            var piedi = SulTerreno(posto.Centro);
            lucioCaso.PortaA(piedi, 0f);
            Segna($"taccuino: portato in piazza a {F(piedi)}, a " +
                  $"{Vector2.Distance(new Vector2(piedi.x, piedi.z), posto.Centro):0.0} m dal suo riferimento");
        }

        static void ControllaPiazza()
        {
            taccuinoPiazzaOk = taccuinoCaso.HaScoperto(LuogoPiazza);
            taccuinoLontanoOk = !taccuinoCaso.HaScoperto(LuogoLontano);
            Segna($"taccuino dopo l'arrivo: piazza-maggiore scoperta {taccuinoPiazzaOk}, {LuogoLontano} scoperta " +
                  $"{taccuinoCaso.HaScoperto(LuogoLontano)}, scoperti adesso {string.Join(", ", taccuinoCaso.Scoperte.Esporta())}");
        }

        static void VaiAlleDueTorri()
        {
            var centro = CentrodelleTorri(taccuinoCaso.Posti.FirstOrDefault(p => p.Id == LuogoTorri));
            var piedi = SulTerreno(new Vector2(centro.x + ScostamentoDalleTorri, centro.y));
            lucioCaso.PortaA(piedi, 0f);
            Segna($"taccuino: portato alle Due Torri a {F(piedi)}, a " +
                  $"{Vector2.Distance(new Vector2(piedi.x, piedi.z), centro):0.0} m dal centro della torre");
        }

        /// <summary>Il centro in pianta delle Due Torri: la cima dell'Asinelli osservabile, se no la torre in scena, se no il posto.</summary>
        static Vector2 CentrodelleTorri(PostoLettura posto)
        {
            // La torre si cerca per nome: le Due Torri stanno in scena anche nella missione 1, con l'allestimento dell'Asinelli spento.
            var torre = TorreOsservazione.Attive.FirstOrDefault(t => t != null && t.Cima.Nome == Asinelli);
            if (torre != null) return torre.Cima.Centro;
            var baseTorre = Object.FindObjectsByType<LuogoMissione>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(l => l != null && l.Id == MissioniDelGioco.BaseAsinelli);
            if (baseTorre != null) return new Vector2(baseTorre.Posizione.x, baseTorre.Posizione.z);
            return posto != null ? posto.Centro : Vector2.zero;
        }

        static void ControllaDueTorri()
        {
            taccuinoTorriOk = taccuinoCaso.HaScoperto(LuogoTorri);
            var avviso = hudCaso != null && hudCaso.AvvisoVisibile ? hudCaso.AvvisoInMostra : "";
            taccuinoAvvisoOk = avviso.StartsWith(AvvisoTaccuino, StringComparison.Ordinal) && avviso.Contains("Due Torri");
            Segna($"taccuino alle Due Torri: due-torri scoperta {taccuinoTorriOk}, avviso visibile {hudCaso != null && hudCaso.AvvisoVisibile} " +
                  $"\"{avviso}\", scoperti adesso {string.Join(", ", taccuinoCaso.Scoperte.Esporta())}");
        }

        static void ControllaPausa()
        {
            taccuinoPausaOk = schermateCaso != null && schermateCaso.Schermata == SchermataGioco.Pausa;
            Segna($"taccuino dalla pausa: schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00}");
        }

        static void ControllaTaccuino()
        {
            var radice = pannelloTaccuinoCaso != null ? pannelloTaccuinoCaso.GetComponent<UIDocument>().rootVisualElement : null;
            var elenco = radice != null ? radice.Q<ScrollView>("elenco") : null;
            var voci = elenco != null ? elenco.Children().Count() : 0;
            taccuinoApertoOk = schermateCaso.Schermata == SchermataGioco.Taccuino && pannelloTaccuinoCaso.Aperta;
            taccuinoElencoOk = voci == taccuinoCaso.Schede.Count;
            var nomi = elenco != null
                ? string.Join(", ", elenco.Children().OfType<Button>().Select(v => v.text))
                : "";
            Segna($"taccuino aperto: schermata {schermateCaso.Schermata} pannello {pannelloTaccuinoCaso.Aperta} " +
                  $"voci {voci} su {taccuinoCaso.Schede.Count} schede, scheda \"{pannelloTaccuinoCaso.SchedaMostrata}\"; {nomi}");
        }

        static void ControllaScheda()
        {
            var testo = TestoScheda();
            taccuinoSchedaOk = pannelloTaccuinoCaso.SchedaMostrata == LuogoTorri && testo.Contains("Due Torri");
            Segna($"taccuino scheda delle Due Torri: mostrata \"{pannelloTaccuinoCaso.SchedaMostrata}\", " +
                  $"testo {testo.Length} caratteri, la nomina {testo.Contains("Due Torri")}");
        }

        static void ControllaNonScoperta()
        {
            var testo = TestoScheda();
            taccuinoNonScopertaOk = pannelloTaccuinoCaso.SchedaMostrata == "" && testo.Contains(TestiTaccuino.NonScoperto);
            Segna($"taccuino scheda del luogo non visitato ({LuogoLontano}): mostrata " +
                  $"\"{pannelloTaccuinoCaso.SchedaMostrata}\" ({pannelloTaccuinoCaso.SchedaMostrata.Length} caratteri), " +
                  $"dice non scoperto {testo.Contains(TestiTaccuino.NonScoperto)}");
        }

        static void ControllaIndietro()
        {
            taccuinoIndietroOk = schermateCaso.Schermata == SchermataGioco.Pausa && !pannelloTaccuinoCaso.Aperta;
            ControllaSalvataggioTaccuino();
            Segna($"taccuino Indietro: schermata {schermateCaso.Schermata}, pannello " +
                  $"{(pannelloTaccuinoCaso.Aperta ? "aperto" : "chiuso")}");
        }

        /// <summary>Il file della cartella dati: versione 7 e i luoghi scoperti davvero.</summary>
        static void ControllaSalvataggioTaccuino()
        {
            var attrezzi = Object.FindAnyObjectByType<AttrezziLucio>();
            var file = PercorsiDati.Salvataggio;
            if (attrezzi == null || !File.Exists(file))
            {
                taccuinoDettaglio += $"salvataggio assente ({file}); ";
                return;
            }
            var salvato = new FileSalvataggio(file, attrezzi.Config);
            var letto = salvato.Carica(out var dati);
            var luoghi = dati != null && dati.LuoghiScoperti != null ? dati.LuoghiScoperti : new List<string>();
            taccuinoScopertiFinali = luoghi.Count;
            taccuinoSalvataggioOk = letto && dati != null && dati.Versione == DatiSalvataggio.VersioneAttuale &&
                                    luoghi.Contains(LuogoPiazza) && luoghi.Contains(LuogoTorri);
            Segna($"taccuino salvataggio: letto {letto} versione {(dati != null ? dati.Versione : -1)} " +
                  $"luoghi {luoghi.Count} ({string.Join(", ", luoghi)}), LuoghiScoperti nel file " +
                  $"{File.ReadAllText(file).Contains("\"LuoghiScoperti\"", StringComparison.Ordinal)}");
        }

        /// <summary>Il testo che la scheda mostra davvero, letto dalle etichette del pannello.</summary>
        static string TestoScheda()
        {
            var radice = pannelloTaccuinoCaso != null ? pannelloTaccuinoCaso.GetComponent<UIDocument>().rootVisualElement : null;
            var scheda = radice != null ? radice.Q<ScrollView>("scheda") : null;
            return scheda == null ? "" : string.Join(" | ", scheda.Children().OfType<Label>().Select(l => l.text));
        }

        /// <summary>
        /// L'osservazione dall'Asinelli come la fa la torre: la cima scopre i punti della mappa e il taccuino ascolta. Prima si
        /// calcolano i luoghi che il suo raggio vede (un posto dentro basta) e quelli fuori, per controllarli dopo.
        /// </summary>
        /// <summary>La cima dell'Asinelli in scena e la mappa su cui si registrano le osservazioni.</summary>
        static bool TorreEMappa(out CimaTorre cima, out MappaCitta mappa)
        {
            cima = default;
            mappa = Object.FindAnyObjectByType<MappaCitta>();
            var torre = TorreOsservazione.Attive.FirstOrDefault(t => t != null && t.Cima.Nome == Asinelli) ??
                        TorreOsservazione.Attive.FirstOrDefault(t => t != null && t.Cima.Raggio > 0f);
            if (torre == null || mappa == null)
            {
                taccuinoDettaglio += $"torre {(torre != null ? torre.Cima.Nome : "assente")}, " +
                                     $"mappa {(mappa != null ? "presente" : "assente")}; ";
                return false;
            }
            cima = torre.Cima;
            return true;
        }

        /// <summary>Per ogni scheda: dentro il raggio se almeno uno dei suoi posti ci sta, se no fuori.</summary>
        static void CalcolaAttese(CimaTorre cima)
        {
            taccuinoAttese.Clear();
            taccuinoFuori.Clear();
            foreach (var scheda in taccuinoCaso.Schede)
            {
                var dentro = taccuinoCaso.Posti.Any(p => p.Id == scheda.Id &&
                                                        Vector2.Distance(p.Centro, cima.Centro) <= cima.Raggio);
                (dentro ? taccuinoAttese : taccuinoFuori).Add(scheda.Id);
            }
        }

        /// <summary>
        /// L'osservazione simulata dal centro dell'Asinelli con un raggio più corto, per il metodo pubblico che segna la
        /// torre osservata: l'Asinelli vero vede tutta la città e i luoghi fuori dal raggio non si potrebbero controllare.
        /// </summary>
        static void OsservaConRaggioRidotto()
        {
            taccuinoPrima.Clear();
            foreach (var id in taccuinoCaso.Scoperte.Esporta()) taccuinoPrima.Add(id);
            if (!TorreEMappa(out var cima, out var mappa)) return;
            var ridotta = cima;
            ridotta.Raggio = RaggioSimulato;
            CalcolaAttese(ridotta);
            var nuovi = mappa.Scoperte.Osserva(ridotta, mappa.Punti);
            mappa.Registra(ridotta, nuovi);
            Segna($"taccuino-pianta: osservazione simulata da {ridotta.Nome} raggio {ridotta.Raggio:0} m, {nuovi.Count} punti nuovi, " +
                  $"{taccuinoAttese.Count} luoghi entro il raggio, {taccuinoFuori.Count} fuori");
        }

        /// <summary>L'osservazione vera dall'Asinelli, col raggio della sua cima in scena.</summary>
        static void OsservaDallAsinelli()
        {
            if (!TorreEMappa(out var cima, out var mappa)) return;
            taccuinoScopertiPrimaDellaTorre = taccuinoCaso.Scoperte.Esporta().Count;
            CalcolaAttese(cima);
            var nuovi = mappa.Scoperte.Osserva(cima, mappa.Punti);
            mappa.Registra(cima, nuovi);
            Segna($"taccuino-pianta: osservata {cima.Nome} da {cima.Centro.x:0.0}, {cima.Centro.y:0.0} raggio {cima.Raggio:0} m, " +
                  $"{nuovi.Count} punti nuovi, {taccuinoAttese.Count} luoghi entro il raggio, {taccuinoFuori.Count} fuori");
        }

        static void ControllaOsservazione()
        {
            var mancanti = taccuinoAttese.Where(id => !taccuinoCaso.HaScoperto(id)).ToList();
            var indebiti = taccuinoFuori.Where(id => !taccuinoPrima.Contains(id) && taccuinoCaso.HaScoperto(id)).ToList();
            taccuinoTorreOk = taccuinoAttese.Count > 0 && mancanti.Count == 0;
            taccuinoFuoriOk = taccuinoFuori.Count > 0 && indebiti.Count == 0;
            taccuinoDentro = taccuinoAttese.Count - mancanti.Count;
            taccuinoOltre = taccuinoFuori.Count - indebiti.Count;
            Segna($"taccuino-pianta dopo l'osservazione ridotta: scoperti {taccuinoCaso.Scoperte.Esporta().Count}, " +
                  $"entro il raggio {taccuinoAttese.Count - mancanti.Count}/{taccuinoAttese.Count}, " +
                  $"fuori dal raggio chiusi {taccuinoFuori.Count - indebiti.Count}/{taccuinoFuori.Count}" +
                  (mancanti.Count > 0 ? $", mancano {string.Join(", ", mancanti)}" : "") +
                  (indebiti.Count > 0 ? $", indebiti {string.Join(", ", indebiti)}" : ""));
        }

        /// <summary>L'osservazione vera: ogni luogo che l'Asinelli vede è scoperto, e ne ha aggiunti davvero.</summary>
        static void ControllaTorreReale()
        {
            var mancanti = taccuinoAttese.Where(id => !taccuinoCaso.HaScoperto(id)).ToList();
            var adesso = taccuinoCaso.Scoperte.Esporta().Count;
            taccuinoScopertiFinali = adesso;
            taccuinoTorreRealeOk = taccuinoAttese.Count > 0 && mancanti.Count == 0 && adesso > taccuinoScopertiPrimaDellaTorre;
            Segna($"taccuino-pianta dopo l'Asinelli: scoperti {adesso} (prima {taccuinoScopertiPrimaDellaTorre}), " +
                  $"entro il raggio {taccuinoAttese.Count - mancanti.Count}/{taccuinoAttese.Count}" +
                  (mancanti.Count > 0 ? $", mancano {string.Join(", ", mancanti)}" : ""));
        }

        static void ControllaMappa()
        {
            var radice = mappaLucioCaso != null ? mappaLucioCaso.GetComponent<UIDocument>().rootVisualElement : null;
            var segni = radice != null ? radice.Q("segni") : null;
            var rombi = segni != null ? segni.Query(className: "segno--taccuino").ToList().Count : -1;
            var attesi = SegniTaccuino.DaMostrare(taccuinoCaso.Posti, taccuinoCaso.HaScoperto).Count;
            taccuinoRombi = rombi;
            taccuinoRombiAttesi = attesi;
            taccuinoSegniOk = schermateCaso.Schermata == SchermataGioco.Mappa && segni != null && rombi == attesi && rombi > 0;
            Segna($"taccuino-pianta mappa: schermata {schermateCaso.Schermata}, segni dei luoghi {rombi} su {attesi} attesi, " +
                  $"nebbia {mappaLucioCaso.FrazioneCoperta() * 100f:0.0}%; {DiagnosticaTaccuino()}");
        }

        static void ControllaTaccuinoDaMappa()
        {
            taccuinoDaMappaOk = schermateCaso.Schermata == SchermataGioco.Taccuino && pannelloTaccuinoCaso != null &&
                                pannelloTaccuinoCaso.Aperta;
            Segna($"taccuino-pianta dal taccuino: schermata {schermateCaso.Schermata}, pannello " +
                  $"{(pannelloTaccuinoCaso != null && pannelloTaccuinoCaso.Aperta ? "aperto" : "chiuso")}; {DiagnosticaTaccuino()}");
        }

        /// <summary>Com'è il pannello in quel momento: serve a capire se è spento, staccato o appena ricostruito.</summary>
        static string DiagnosticaTaccuino()
        {
            if (pannelloTaccuinoCaso == null) return "pannello assente";
            var documento = pannelloTaccuinoCaso.GetComponent<UIDocument>();
            var radice = documento != null ? documento.rootVisualElement : null;
            return $"istanza {pannelloTaccuinoCaso.GetInstanceID()} componente " +
                   $"{(pannelloTaccuinoCaso.enabled ? "acceso" : "spento")} oggetto " +
                   $"{(pannelloTaccuinoCaso.gameObject.activeSelf ? "acceso" : "spento")}/{pannelloTaccuinoCaso.gameObject.activeInHierarchy}, " +
                   $"documento {(documento != null ? (documento.enabled ? "acceso" : "spento") : "assente")}, " +
                   $"albero {(radice != null ? "presente" : "assente")}" +
                   (radice != null ? $", velo {radice.Q("radice")?.resolvedStyle.display}" : "");
        }

        static void ControllaRitornoAllaMappa()
        {
            taccuinoTornatoOk = schermateCaso.Schermata == SchermataGioco.Mappa &&
                                (pannelloTaccuinoCaso == null || !pannelloTaccuinoCaso.Aperta);
            Segna($"taccuino-pianta Indietro: schermata {schermateCaso.Schermata}, taccuino " +
                  $"{(pannelloTaccuinoCaso != null && pannelloTaccuinoCaso.Aperta ? "aperto" : "chiuso")}");
        }
    }
}
