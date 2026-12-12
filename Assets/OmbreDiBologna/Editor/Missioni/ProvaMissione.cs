using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Prove in Play mode della missione 1 in Bologna 1506, come <see cref="ProvaBologna"/> e <see cref="ProvaGuardie"/>: l'Editor
    /// in batchmode apre la scena, entra in Play e il banco muove Lucio a teletrasporti (<see cref="ControlloreLucio.PortaA"/>),
    /// non con la tastiera, e scrive una riga ogni 0,25 s. Prove: missione-bando (ai bandi, ascolto, pedinamento di ser Anselmo
    /// restando fuori dalla vista delle guardie, tetti dei tintori, Nerina: deve riuscire, con la foto dell'HUD durante il Segui),
    /// missione-avvistato (si mette davanti a una guardia durante il Segui: fallisce, foto del messaggio, poi Riprova dal Segui),
    /// missione-perso (resta ai bandi: BersaglioPerso), missione-fuga (riprende dal Fuggi: le guardie passano in caccia e si
    /// completa salendo sui tetti) e missione-salvataggio (dopo l'Ascolta il salvataggio.json ha id e indice, e rientrando in
    /// Play la missione riparte da lì). Si lancia con:
    /// Unity -batchmode -projectPath . -executeMethod OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando
    /// -prova &lt;nome&gt; -uscita &lt;file&gt; [-cartella-dati &lt;cartella&gt;] [-foto &lt;cartella&gt;].
    /// </summary>
    [InitializeOnLoad]
    public static partial class ProvaMissione
    {
        const string ChiaveProva = "OmbreDiBologna.ProvaMissione";
        const string ChiaveUscita = "OmbreDiBologna.ProvaMissione.Uscita";
        const string ChiaveFine = "OmbreDiBologna.ProvaMissione.Fine";
        const string ChiaveFase = "OmbreDiBologna.ProvaMissione.Fase";
        const string ChiaveRiavviato = "OmbreDiBologna.ProvaMissione.Riavviato";
        const string ChiaveSalvataggioOk = "OmbreDiBologna.ProvaMissione.SalvataggioOk";
        const string ChiaveSalvataggioLetto = "OmbreDiBologna.ProvaMissione.SalvataggioLetto";
        const string ChiaveEsito = "OmbreDiBologna.ProvaMissione.Esito";

        const string Bando = "missione-bando";
        const string Avvistato = "missione-avvistato";
        const string Perso = "missione-perso";
        const string Fuga = "missione-fuga";
        const string Salvataggio = "missione-salvataggio";
        const string FugaFurtiva = "fuga-furtiva";
        const string FugaTempo = "fuga-tempo";
        const string FugaRumorosa = "fuga-rumorosa";
        const string FugaTuffo = "fuga-tuffo";
        const string Passaggio = "passaggio";
        const string FugaFoto = "fuga-foto";
        const string PapaFurtiva = "papa-furtiva";
        const string PapaCorteo = "papa-corteo";
        const string PapaRumorosa = "papa-rumorosa";
        const string PapaPerso = "papa-perso";
        const string PapaFoto = "papa-foto";
        const string AsinelliFurtiva = "asinelli-furtiva";
        const string AsinelliRumorosa = "asinelli-rumorosa";
        const string AsinelliPerso = "asinelli-perso";
        const string AsinelliFoto = "asinelli-foto";
        const string EpilogoParti = "epilogo-parti";
        const string EpilogoResta = "epilogo-resta";
        const string EpilogoContoAlto = "epilogo-conto-alto";
        const string EpilogoContoBasso = "epilogo-conto-basso";
        const string EpilogoSalvataggio = "epilogo-salvataggio";
        const string EpilogoFoto = "epilogo-foto";
        const string IdEpilogo = MissioniDelGioco.IdEpilogo;
        const string IdFuga = "la-notte-della-fuga";
        const string IdIngresso = "l-ingresso-del-papa";
        const string IdAsinelli = "il-lume-dell-asinelli";
        /// <summary>Tempo di gioco per fotogramma nella prova del tempo limite: 90 s passano in pochi secondi.</summary>
        const float PassoTempoRapido = 0.9f;
        const float PassoPapa = 1f / 30f;
        const float AttesaTuffo = 0.4f;
        const float AttesaFoto = 0.4f;

        const float Passo = 0.25f;
        const float PassoFotogramma = 1f / 60f;
        /// <summary>Sotto la soglia dei testimoni di ConfigMissioni (0,25): un posto così non fa scattare l'Avvistato.</summary>
        const float VisibilitaSicura = 0.2f;
        const float DistanzaPedinamento = 19.5f;
        const float TempoAiBandi = 0.5f;
        const float TempoPrimaDellaFoto = 2f;
        const float TempoPrimaDellaRiprova = 1.5f;
        const float TempoDellaVerifica = 1.5f;
        const float RaggioAscolto = 3.5f;
        const float RaggioSegui = 20f;
        const int IndiceAscolta = 1;
        const int IndiceSegui = 2;
        const int IndiceFuggi = 3;
        const int IndiceNerina = 4;
        const int IndiceParlaNerina = 5;
        const int IndiceFollaPapa = 0;
        const int IndiceAccoglienzaPapa = 1;
        const int IndiceSeguiPapa = 2;
        const int IndiceEliminaPapa = 3;
        const int IndiceFuggiPapa = 4;
        const int IndiceNerinaPapa = 5;
        const int IndiceCortileAsinelli = 0;
        const int IndiceMichelangeloAsinelli = 1;
        const int IndiceNerinaAsinelli = 2;
        const int IndiceParlaAttrezzi = 3;
        const int IndiceSalitaAsinelli = 4;
        const int IndiceGherardoAsinelli = 5;
        const int IndiceFugaAsinelli = 6;
        const int IndiceParlaFinaleAsinelli = 7;
        const float RaggioCimaAsinelli = 3f;
        /// <summary>Il pedinamento resta a questa distanza dal bersaglio: dentro i 28 m del Segui della missione 3.</summary>
        const float DistanzaPedinamentoPapa = 20f;
        const float MargineDalPapa = 15f;
        const string IdMissione = "il-bando";
        const string SottotitoliSpenti = "dialogo-sottotitoli-spenti";
        const string PrimaOra = "prima-ora";
        /// <summary>La prova profilo dell'8.1: la logica sta in ProvaMissione.Profilo.cs.</summary>
        const string Profilo = ProfiloCaso;
        /// <summary>Secondi tra una battuta saltata con E e la successiva: il testo resta leggibile e la prova non si ferma.</summary>
        const float PassoTraBattute = 0.6f;
        /// <summary>Secondi da aspettare prima di fotografare una battuta o le scelte: l'HUD si disegna a fine fotogramma.</summary>
        const float PassoFotografia = 0.3f;

        sealed class Prova
        {
            public float Durata;
            public string Descrizione;
            public bool FotoHud;
        }

        static readonly Dictionary<string, Prova> Programmi = new()
        {
            [Bando] = new Prova
            {
                // A scala 1 il cammino di ser Anselmo è lungo il doppio: 118 s solo per arrivare a Nerina.
                Durata = 260f, FotoHud = true,
                Descrizione = "ai bandi, ascolto, pedinamento nascosto di ser Anselmo, tetti dei tintori e Nerina: deve riuscire",
            },
            [PrimaOra] = new Prova
            {
                // Come la missione 1, ma da una partita nuova e con quattro secondi per guardarsi attorno prima di muoversi.
                Durata = 300f, FotoHud = true,
                Descrizione = "la missione 1 giocata da zero come un giocatore nuovo, con i suggerimenti e le foto dei primi minuti",
            },
            [Avvistato] = new Prova
            {
                Durata = 60f, FotoHud = true,
                Descrizione = "durante il Segui si mette davanti a una guardia, fallisce, poi Riprova dal Segui",
            },
            [Perso] = new Prova
            {
                Durata = 60f,
                Descrizione = "resta ai bandi mentre ser Anselmo se ne va: BersaglioPerso",
            },
            [Fuga] = new Prova
            {
                Durata = 60f,
                Descrizione = "riprende dal Fuggi: le guardie vanno in caccia e Lucio completa sui tetti",
            },
            [Salvataggio] = new Prova
            {
                Durata = 40f,
                Descrizione = "dopo l'Ascolta il salvataggio ha id e indice, e rientrando in Play si riparte da lì",
            },
                    [SottotitoliSpenti] = new Prova
            {
                Durata = 260f, FotoHud = true,
                Descrizione = "sottotitoli spenti: il bando avanza senza mostrarsi, scelte di Nerina visibili, missione riuscita",
            },
            [FugaFurtiva] = new Prova
            {
                Durata = 120f,
                Descrizione = "missione 2 da capo a fine: cortile, Ermes, registro, fuga al canale e vasche, senza allarme",
            },
            [FugaTempo] = new Prova
            {
                Durata = 160f,
                Descrizione = "la missione 2 non ruba il registro: dopo il tempo limite fallisce per TempoScaduto",
            },
            [FugaRumorosa] = new Prova
            {
                Durata = 90f,
                Descrizione = "la missione 2 si fa vedere dagli uomini dell'Ordine, poi ruba il registro e arriva alla fine con allarme",
            },
            [FugaTuffo] = new Prova
            {
                Durata = 90f,
                Descrizione = "dal punto di tuffo del Canale delle Moline Lucio si butta, nuota fino alle vasche e completa",
            },
            [Passaggio] = new Prova
            {
                // La missione 1 intera più il riavvio della scena sulla missione 2.
                Durata = 320f,
                Descrizione = "missione 1 riuscita: salva la notte della fuga a indice 0 e la scena ricaricata parte dalla missione 2 alle 23",
            },
            [FugaFoto] = new Prova
            {
                Durata = 90f,
                Descrizione = "foto della missione 2: strada, cortile, studio, Ordine, canale e vasche con Nerina",
            },
            [PapaFurtiva] = new Prova
            {
                // A scala 1 il corteo cammina per più di un chilometro da Porta Maggiore alla piazza: 850 s al passo lento.
                Durata = 1100f,
                Descrizione = "missione 3 per intero: folla alla porta, accoglienza, pedinamento nascosto di Sassoferri, eliminazione non visto, vicolo e Nerina",
            },
            [PapaCorteo] = new Prova
            {
                Durata = 240f,
                Descrizione = "un allarme accanto al papa durante il Segui: fallisce con CorteoDisturbato",
            },
            [PapaRumorosa] = new Prova
            {
                Durata = 1100f,
                Descrizione = "Sassoferri colpito lontano dal papa, una guardia lo insegue: la missione non fallisce e la fuga al vicolo riesce",
            },
            [PapaPerso] = new Prova
            {
                Durata = 200f,
                Descrizione = "Lucio resta indietro nel Segui: fallisce con BersaglioPerso",
            },
            [PapaFoto] = new Prova
            {
                Durata = 200f,
                Descrizione = "foto della missione 3: porta con la folla, accoglienza, corteo su Strada Maggiore, corteo dall'alto, vicolo con Nerina",
            },
            [AsinelliFurtiva] = new Prova
            {
                Durata = 240f,
                Descrizione = "missione 4 dal cortile alla cima col rampino, lanterne spente e Gherardo eliminato senza allarme: deve riuscire",
            },
            [AsinelliRumorosa] = new Prova
            {
                Durata = 240f,
                Descrizione = "missione 4 per la scala interna tra le guardie, poi Gherardo e la fuga: deve riuscire",
            },
            [AsinelliPerso] = new Prova
            {
                Durata = 120f,
                Descrizione = "sale allo scoperto davanti a una guardia e si lascia abbattere: fallisce con LucioSconfitto",
            },
            [AsinelliFoto] = new Prova
            {
                Durata = 160f,
                Descrizione = "foto della missione 4: cortile con Michelangelo, Nerina alle torri, base con rocchetta e Garisenda, salita, cima con Gherardo e lanterne, vista dall'alto",
            },
            [GuastoTutto] = new Prova
            {
                Durata = 180f,
                Descrizione = "missione 5: folla, Marescotti, cortile, i tre facoltativi, salita vera sui pioli, fuga sui tetti e Nerina: deve riuscire col salvataggio a 3",
            },
            [GuastoNessuno] = new Prova
            {
                Durata = 160f,
                Descrizione = "missione 5 senza prendere niente: salita vera sui pioli, fuga sui tetti, Nerina e salvataggio a 0",
            },
            [GuastoCrollo] = new Prova
            {
                Durata = 60f,
                Descrizione = "Lucio fermo sotto la facciata col crollo addosso e la salute bassa: muore e la missione fallisce per LucioSconfitto",
            },
            [GuastoTempo] = new Prova
            {
                // 150 s di gioco dall'inizio dell'obiettivo 4, che comincia dopo i primi tre.
                Durata = 200f,
                Descrizione = "Lucio resta nel cortile: allo scadere dei 150 s la missione fallisce per TempoScaduto",
            },
            [PassaggioGuasto] = new Prova
            {
                Durata = 320f,
                Descrizione = "missione 4 riuscita: salva il Guasto a indice 0 e la scena ricaricata parte dalla missione 5 alle 18",
            },
            [GuastoFoto] = new Prova
            {
                // La foto del crollo aspetta la volta della cappella, che chiude il varco (115 s di gioco).
                Durata = 140f,
                Descrizione = "foto della missione 5: facciata e folla, cortile col fuoco, cappella, crollo, inseguimento sui tetti e Nerina",
            },
            [TorraniFurtiva] = new Prova
            {
                Durata = 160f,
                Descrizione = "missione 6 per intero senza allarme: Guarnaschi eliminato, lettere rubate dietro la tenda, Bice, canto e Nerina",
            },
            [TorraniRumorosa] = new Prova
            {
                Durata = 200f,
                Descrizione = "lettere rubate viste dalla guardia: Bice non conta con le guardie addosso, poi si semina nella folla e la missione riesce",
            },
            [TorraniSconfitta] = new Prova
            {
                Durata = 60f,
                Descrizione = "si fa vedere dalle guardie e si lascia abbattere: fallisce con LucioSconfitto",
            },
            [TorraniSalvataggio] = new Prova
            {
                Durata = 160f,
                Descrizione = "il salvataggio si ferma prima del canto; rientrando in Play si riprende dall'obiettivo giusto e il canto toglie i punti una volta sola",
            },
            [PassaggioTorrani] = new Prova
            {
                Durata = 400f,
                Descrizione = "missione 5 riuscita: salva il banco di Torrani a indice 0 e la scena ricaricata parte dalla missione 6 alle 10",
            },
            [TorraniFoto] = new Prova
            {
                Durata = 120f,
                Descrizione = "foto della missione 6: piazza con Bice e la statua, mercato, banco, Guarnaschi, canto, Nerina e dall'alto",
            },
            [RitornoRocca] = new Prova
            {
                Durata = 240f,
                Descrizione = "missione 7A: folla, capopopolo, duello di Ferracane con parate e contrattacchi, fuga e Nerina",
            },
            [RitornoFurtivoRifiutato] = new Prova
            {
                Durata = 90f,
                Descrizione = "F alle spalle di Ferracane non lo abbatte; le guardie papali combattono davvero",
            },
            [RitornoSconfitta] = new Prova
            {
                Durata = 90f,
                Descrizione = "Lucio fermo nel duello: le guardie lo abbattono e la missione fallisce per LucioSconfitto",
            },
            [RitornoStatua] = new Prova
            {
                Durata = 240f,
                Descrizione = "missione 7B: piazza, dialogo e caduta della statua, salita sui ponteggi, Torrani, fuga e Nerina",
            },
            [RitornoSalvataggio] = new Prova
            {
                Durata = 200f,
                Descrizione = "il salvataggio all'obiettivo dei ponteggi si riprende ricaricando la scena, poi la missione finisce",
            },
            [PassaggioRitorno] = new Prova
            {
                Durata = 520f,
                Descrizione = "missione 6 riuscita: la scena ricaricata parte dalla 7A, che a sua volta passa alla 7B",
            },
            [RitornoFoto] = new Prova
            {
                Durata = 160f, FotoHud = true,
                Descrizione = "foto della missione 7: rovine e folla, duello, piazza piena, statua che cade, ponteggi, cima, Nerina, dall'alto",
            },
            [EpilogoParti] = new Prova
            {
                Durata = 140f,
                Descrizione = "epilogo con conto alto: vasche, Nerina, scelta parti, Compagnia e due cavalli, destino alla porta, testo finale e titoli di coda",
            },
            [EpilogoResta] = new Prova
            {
                Durata = 140f,
                Descrizione = "epilogo con conto basso: scelta resta, un cavallo, destino sui tetti dei tintori, testo finale e titoli di coda",
            },
            [EpilogoContoAlto] = new Prova
            {
                Durata = 420f,
                Descrizione = "missione 7B senza caccia: il conto salvato è alto, la battuta di Nerina è quella alta e l'epilogo parte con epilogo-alto",
            },
            [EpilogoContoBasso] = new Prova
            {
                Durata = 420f,
                Descrizione = "missione 7B con caccia e guardie abbattute: il conto è basso, la battuta è quella bassa e l'epilogo parte con epilogo-basso",
            },
            [EpilogoSalvataggio] = new Prova
            {
                Durata = 200f,
                Descrizione = "esce dopo il primo obiettivo dell'epilogo e rientra in Play: la missione riprende dall'obiettivo salvato",
            },
            [EpilogoFoto] = new Prova
            {
                Durata = 160f, FotoHud = true,
                Descrizione = "foto dell'epilogo: partenza con le insegne, vasche con Nerina e la Compagnia, scelta, porta con i cavalli, testo finale e titoli",
            },
            [Profilo] = new Prova
            {
                // Solo il tempo massimo di sicurezza: la durata vera è in ConfigProfilo (30 s più il caricamento).
                Durata = 90f,
                Descrizione = "profilo dell'8.1: 30 s di fotogrammi con fps, tempi CPU e GPU e contatori di rendering e memoria",
            },
        };

        sealed class Sessione
        {
            public bool AiBandi;
            public bool AiTetti;
            public bool DaNerina;
            public bool FotoFatta;
            public bool SottotitoliSpentiImpostati;
            public bool BandoMostrato;
            public bool ScelteMostrate;
            public bool Ripreso;
            public bool Riprovato;
            public bool FaseDue;
            public bool Chiusa;
            public bool ScrittoSalvataggio;
            public float ProssimoRiparo;
            public float InizioSegui = -1f;
            public float TempoFallimento = -1f;
            public float TempoRiprova = -1f;
            public int Indice;
            public int IndiceRiprova = -1;
            public StatoMissione StatoRiprova = StatoMissione.InCorso;
            public string TestoRiprova = "";
            public CondizioneFallimento Motivo = CondizioneFallimento.Nessuna;
            public int InCacciaAllInizio;
            public bool AllarmeAllInizio;
            public bool CompletatoAlLuogo;
            public bool SalvataggioLetto;
            public bool SalvataggioOk;
            public bool FotoBando;
            public bool FotoScelte;
            public float InizioDialogoBando = -1f;
            public float InizioScelte = -1f;
            public float ProssimoSalto;
            public bool AiCortile;
            public bool ParlatoErmes;
            public bool ARegistroFuga;
            public bool AlCanaleFuga;
            public bool AlleVascheFuga;
            public bool DaNerinaFuga;
            public bool AllarmeMai;
            public bool AllarmeRumoroso;
            public bool TuffoFatto;
            public bool Nuotato;
            public bool FotoStrada;
            public bool FotoCortile;
            public bool FotoStudio;
            public bool FotoOrdine;
            public bool FotoCanale;
            public bool FotoVasche;
            public bool AllaFollaPapa;
            public bool AccoglienzaPapa;
            public bool SassoferriUcciso;
            public bool AllarmePapa;
            public bool AlVicoloPapa;
            public bool DaNerinaPapa;
            public bool FotoPortaPapa;
            public bool FotoAccoglienzaPapa;
            public bool FotoCorteoPapa;
            public bool FotoDallAltoPapa;
            public bool FotoVicoloPapa;
            public bool SalitaAsinelli;
            public bool LanterneSpente;
            public bool RampinoAgganciato;
            public bool Fumato;
            public bool FumoPronto;
            public bool GuardiaCimaUccisa;
            public bool AttaccoInCorso;
            public int AttaccoPrima;
            public bool GherardoUcciso;
            public bool AllarmeAsinelli;
            public float TempoFumo = -1f;
            public float ProssimoAttacco;
            public bool DaNerinaAsinelli;
            public bool DaNerinaFinaleAsinelli;
            public bool FotoCortileAsinelli;
            public bool FotoNerinaAsinelli;
            public bool FotoBaseAsinelli;
            public bool FotoSalitaAsinelli;
            public bool FotoCimaAsinelli;
            public bool FotoDallAltoAsinelli;
            public bool RumorosaAvviata;
            public int FaseRumorosa;
            public bool AllarmeVero;
            public float TempoDopoCombattimento = -1f;
            public float TempoAzionePapa = -1f;
            public float TempoFoto = -1f;
            public string IdRipreso = "";
            public float OraRipresa = -1f;
            public int AvvioIniziale;
            public string Salvataggio = "";
            public int IndiceRipreso = -1;
            public StatoMissione StatoRipreso = StatoMissione.InCorso;
            public string TestoRipreso = "";
        }

        static readonly List<string> righe = new();
        static Sessione s;
        static float inizio = -1f;
        static float prossimaRiga;
        static LuogoMissione bandi;
        static LuogoMissione tetti;
        static LuogoMissione nerina;
        static PersonaggioMissione anselmo;
        static LuogoMissione cortileFuga;
        static PersonaggioMissione ermes;
        static LuogoMissione registroFuga;
        static LuogoMissione canaleFuga;
        static LuogoMissione vascheFuga;
        static LuogoMissione nerinaFuga;
        static LuogoMissione follaPapa;
        static LuogoMissione vicoloPapa;
        static LuogoMissione nerinaPapa;
        static PersonaggioMissione sassoferri;
        static PersonaggioMissione papa;
        static LuogoMissione cortileAsinelli;
        static LuogoMissione baseAsinelli;
        static Vector3 garisendaAsinelli;
        static Vector3 portaRocchetta;
        static Vector3[] pianerottoliAsinelli = System.Array.Empty<Vector3>();
        static LuogoMissione michelangelo;
        static LuogoMissione nerinaAsinelli;
        static LuogoMissione cimaAsinelli;
        static LuogoMissione fugaAsinelli;
        static BersaglioGuardia gherardo;
        static RegistaDialoghi regista;
        static Keyboard tastiera;
        static bool premiE;
        /// <summary>Oltre la durata dichiarata la prova si chiude da sola: meglio un ESITO no che un Editor appeso.</summary>
        const int OltreLaDurata = 180;
        const string ChiaveScadenza = "prova-scadenza";
        static DateTime scadenzaProva;

        static bool premiUno;
        static bool premiDue;
        static bool premiSalto;
        static bool premiAvanti;
        static bool premiAttacco;
        static bool premiParata;
        static bool premiAccovacciata;
        static bool fotoDialoghi;

        static ProvaMissione()
        {
            if (SessionState.GetBool(ChiaveFine, false))
            {
                var codice = SessionState.GetInt(ChiaveEsito, 0);
                EditorApplication.delayCall += () => EditorApplication.Exit(codice);
                return;
            }
            if (long.TryParse(SessionState.GetString(ChiaveScadenza, ""), out var ticks))
                scadenzaProva = new DateTime(ticks, DateTimeKind.Utc);
            if (string.IsNullOrEmpty(SessionState.GetString(ChiaveProva, ""))) return;
            EditorApplication.update += Aggiorna;
        }

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var prova = Valore(argomenti, "-prova") ?? throw new ArgumentException("manca -prova <nome>");
                var uscita = Valore(argomenti, "-uscita") ?? throw new ArgumentException("manca -uscita <file>");
                if (!Programmi.TryGetValue(prova, out var programma))
                    throw new ArgumentException($"prova \"{prova}\" sconosciuta: {string.Join(", ", Programmi.Keys)}");
                scadenzaProva = DateTime.UtcNow.AddSeconds(programma.Durata + OltreLaDurata);
                // La prova profilo ha la sua scena (il menu o Bologna 1506) e non guida Lucio: se ne occupa da sé.
                if (prova == Profilo)
                {
                    AvviaProfilo(argomenti, uscita);
                    return;
                }
                SessionState.SetString(ChiaveScadenza, scadenzaProva.Ticks.ToString(CultureInfo.InvariantCulture));
                if (EUnaFuga(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdFuga)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdFuga}");
                if (EUnaIngresso(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdIngresso)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdIngresso}");
                if (EUnaAsinelli(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdAsinelli)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdAsinelli}");
                if (EUnaGuasto(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdGuasto)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdGuasto}");
                if (EUnaPassaggioGuasto(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdAsinelli)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdAsinelli}");
                if ((EUnaTorrani(prova) || EUnSalvataggioTorrani(prova)) &&
                    Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdTorrani)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdTorrani}");
                if (EUnPassaggioTorrani(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdGuasto)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdGuasto}");
                if (EUnaRitornoRocca(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdRitornoRocca)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdRitornoRocca}");
                if (EUnaRitornoStatua(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdRitornoStatua)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdRitornoStatua}");
                // Le prime due foto sono della rocca: la prova passa poi da sola alla 7B.
                if (prova == RitornoFoto && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdRitornoRocca)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdRitornoRocca}");
                if (EUnPassaggioRitorno(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdTorrani)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdTorrani}");
                if (EUnaEpilogo(prova) && !EUnEpilogoConto(prova) &&
                    Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdEpilogo)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdEpilogo}");
                if (EUnEpilogoConto(prova) && Valore(argomenti, AvvioMissione.ArgomentoMissione) != IdRitornoStatua)
                    throw new ArgumentException($"{prova} vuole {AvvioMissione.ArgomentoMissione} {IdRitornoStatua}");
                if (prova is FugaFoto or PapaFoto or AsinelliFoto or GuastoFoto or TorraniFoto or RitornoFoto or EpilogoFoto or PrimaOra &&
                    string.IsNullOrWhiteSpace(Valore(argomenti, "-foto")))
                    throw new ArgumentException($"{prova} vuole -foto <cartella>");
                if ((prova == Salvataggio || prova == Passaggio || prova == PassaggioGuasto || prova == PrimaOra ||
                     EUnSalvataggioTorrani(prova) || EUnPassaggioTorrani(prova) || EUnSalvataggioRitorno(prova) ||
                     EUnaEpilogo(prova)) && !argomenti.Contains(PercorsiDati.ArgomentoCartella))
                    throw new ArgumentException($"{prova} vuole {PercorsiDati.ArgomentoCartella} <cartella temporanea>");
                // Mai la cartella dei dati vera: una partita lasciata lì farebbe ripartire la missione da metà prova.
                if (!argomenti.Contains(PercorsiDati.ArgomentoCartella))
                    PercorsiDati.Cartella = Path.Combine(Path.GetTempPath(), "ombre-prove-missioni", prova);
                Directory.CreateDirectory(PercorsiDati.Cartella);
                if (prova == Salvataggio || prova == Passaggio || prova == PassaggioGuasto || prova == PrimaOra || EUnaGuasto(prova) ||
                    EUnSalvataggioTorrani(prova) || EUnPassaggioTorrani(prova) || EUnSalvataggioRitorno(prova) ||
                    EUnaEpilogo(prova))
                    EliminaSalvataggio();
                // L'epilogo ha bisogno di un conto già scritto (alto o basso), tranne le prove che lo fanno nascere dalla 7B.
                if (EUnaEpilogo(prova) && !EUnEpilogoConto(prova))
                    PreparaSalvataggioEpilogo(prova != EpilogoResta);
                ProvaGuardie.ImpostaCartellaFoto(Valore(argomenti, "-foto"));
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
                var lucio = Object.FindAnyObjectByType<ControlloreLucio>() ?? throw new InvalidOperationException("Lucio non c'è nella scena");
                File.WriteAllText(uscita, $"prova {prova}: {programma.Descrizione}; partenza {F(lucio.transform.position)}, " +
                                          $"dati {PercorsiDati.Cartella}\n");
                SessionState.SetInt(ChiaveFase, 1);
                SessionState.SetBool(ChiaveRiavviato, false);
                SessionState.SetString(ChiaveProva, prova);
                SessionState.SetString(ChiaveUscita, uscita);
                EditorApplication.isPlaying = true;
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        static void EliminaSalvataggio()
        {
            foreach (var suffisso in new[] { "", FileJson.SuffissoRotto, FileJson.SuffissoVecchio })
            {
                var file = PercorsiDati.Salvataggio + suffisso;
                if (File.Exists(file)) File.Delete(file);
            }
        }

        static string Valore(string[] argomenti, string nome)
        {
            var i = Array.IndexOf(argomenti, nome);
            return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
        }

        static bool EUnaFuga(string prova) =>
            prova is FugaFurtiva or FugaTempo or FugaRumorosa or FugaTuffo or FugaFoto;

        static bool EUnaIngresso(string prova) =>
            prova is PapaFurtiva or PapaCorteo or PapaRumorosa or PapaPerso or PapaFoto;

        static bool EUnaAsinelli(string prova) =>
            prova is AsinelliFurtiva or AsinelliRumorosa or AsinelliPerso or AsinelliFoto;

        static void Aggiorna()
        {
            var prova = SessionState.GetString(ChiaveProva, "");
            if (string.IsNullOrEmpty(prova)) return;
            if (scadenzaProva != default && DateTime.UtcNow > scadenzaProva)
            {
                ConcludiErrore($"tempo massimo superato ({Programmi[prova].Durata + OltreLaDurata} s)");
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                RiavviaSeServe(prova);
                return;
            }
            if (prova == Profilo)
            {
                AggiornaProfilo();
                return;
            }
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            var gestore = Object.FindAnyObjectByType<GestoreMissione>();
            if (lucio == null || gestore == null || gestore.Avanzamento == null) return;
            if (inizio < 0f) Inizia(prova, gestore);
            var t = Time.time - inizio;
            EditorApplication.QueuePlayerLoopUpdate();
            Esegui(prova, t, lucio, gestore);
            Registra(t, lucio, gestore);
            if (prova == Salvataggio && SessionState.GetInt(ChiaveFase, 0) == 1 && s.ScrittoSalvataggio && !s.Chiusa)
            {
                s.Chiusa = true;
                ConcludiFase($"salvataggio {s.Salvataggio}", s.SalvataggioOk);
                return;
            }
            if (!Fine(prova, t, gestore, out var ok, out var messaggio)) return;
            Concludi(ok, messaggio);
        }

        /// <summary>Dopo l'Ascolta la prova del salvataggio esce dal Play e ci rientra: la missione deve riprendere dal file.</summary>
        static void RiavviaSeServe(string prova)
        {
            if (prova is not (Salvataggio or TorraniSalvataggio or EpilogoSalvataggio) ||
                SessionState.GetInt(ChiaveFase, 0) != 2 || SessionState.GetBool(ChiaveRiavviato, false)) return;
            SessionState.SetBool(ChiaveRiavviato, true);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        static void Inizia(string prova, GestoreMissione gestore)
        {
            Time.captureDeltaTime = prova == FugaTempo ? PassoTempoRapido :
                prova is GuastoCrollo or GuastoTempo ? PassoTempoCrollo :
                EUnaIngresso(prova) ? PassoPapa : PassoFotogramma;
            inizio = Time.time;
            prossimaRiga = 0f;
            s = new Sessione { FaseDue = SessionState.GetInt(ChiaveFase, 0) == 2 };
            AzzeraRigaOggi();
            if (EUnaGuasto(prova) || EUnaPassaggioGuasto(prova) || EUnPassaggioTorrani(prova)) AzzeraGuasto();
            if (EUnaTorrani(prova) || EUnSalvataggioTorrani(prova) || EUnPassaggioTorrani(prova) ||
                EUnPassaggioRitorno(prova)) AzzeraTorrani();
            if (EUnaRitorno(prova) || EUnPassaggioRitorno(prova)) AzzeraRitorno();
            if (EUnaEpilogo(prova)) AzzeraEpilogo();
            if (prova == PrimaOra) AzzeraPrimaOra();
            NubiFumo.Svuota();
            bandi = Luogo(MissioniDelGioco.BandiPiazzaMaggiore);
            tetti = Luogo(MissioniDelGioco.TettiTintori);
            nerina = Luogo(MissioniDelGioco.Nerina);
            anselmo = Personaggio(MissioniDelGioco.SerAnselmo);
            if (EUnaFuga(prova))
            {
                cortileFuga = Luogo(MissioniDelGioco.CortileBentivoglio);
                ermes = Personaggio(MissioniDelGioco.Ermes);
                registroFuga = Luogo(MissioniDelGioco.RegistroDebiti);
                canaleFuga = Luogo(MissioniDelGioco.CanaleMoline);
                vascheFuga = Luogo(MissioniDelGioco.VascheTintori);
                nerinaFuga = Luogo(MissioniDelGioco.Nerina);
            }
            if (EUnaIngresso(prova))
            {
                follaPapa = Luogo(MissioniDelGioco.FollaAllaPorta);
                vicoloPapa = Luogo(MissioniDelGioco.VicoloDellaFuga);
                nerinaPapa = vicoloPapa != null ? LuogoPiuVicino(MissioniDelGioco.Nerina, vicoloPapa.Posizione) : null;
                sassoferri = Personaggio(MissioniDelGioco.Sassoferri);
                papa = Personaggio(MissioniDelGioco.Papa);
            }
            if (EUnaAsinelli(prova) || EUnaPassaggioGuasto(prova))
            {
                cortileAsinelli = Luogo(MissioniDelGioco.CortileSanPetronio);
                baseAsinelli = Luogo(MissioniDelGioco.BaseAsinelli);
                michelangelo = Luogo(MissioniDelGioco.Michelangelo);
                cimaAsinelli = Luogo(MissioniDelGioco.CimaAsinelli);
                fugaAsinelli = Luogo(MissioniDelGioco.PuntoDiFugaAsinelli);
                nerinaAsinelli = cimaAsinelli != null
                    ? LuogoPiuVicino(MissioniDelGioco.Nerina, cimaAsinelli.Posizione)
                    : Luogo(MissioniDelGioco.Nerina);
                gherardo = Object.FindObjectsByType<BersaglioGuardia>(FindObjectsSortMode.None)
                    .FirstOrDefault(b => b.Id == MissioniDelGioco.Gherardo);
                var garisenda = GameObject.Find("Torre Garisenda");
                garisendaAsinelli = garisenda != null
                    ? garisenda.transform.position
                    : baseAsinelli != null ? baseAsinelli.Posizione + new Vector3(0f, 0f, 19f) : Vector3.zero;
                var scalinate = Object.FindObjectsByType<InterazioneScala>(FindObjectsSortMode.None)
                    .OrderBy(s => s.transform.position.y).ToArray();
                portaRocchetta = scalinate.Length > 0 ? scalinate[0].transform.position : baseAsinelli != null ? baseAsinelli.Posizione : Vector3.zero;
                pianerottoliAsinelli = scalinate.Skip(1).Select(s => s.transform.position).ToArray();
            }
            // Ogni prova comincia dalla prima riga della missione: nessuna riprende da un salvataggio dimenticato.
            // Solo la prova del salvataggio legge il file, e la sua seconda fase deve riprenderlo davvero.
            // Il Guasto deve leggere il proprio salvataggio (facoltativi compresi): scrive nella cartella dati della prova.
            // La missione 6 si salva come il Guasto: la prova del salvataggio e il passaggio leggono il file davvero.
            if (prova != Salvataggio && prova != Passaggio && !EUnaGuasto(prova) && !EUnaPassaggioGuasto(prova) &&
                !EUnaTorrani(prova) && !EUnSalvataggioTorrani(prova) && !EUnPassaggioTorrani(prova) &&
                !EUnSalvataggioRitorno(prova) && !EUnaEpilogo(prova))
                gestore.UsaSalvataggio(new SalvataggioVuoto());
            if (prova != Salvataggio || !s.FaseDue) gestore.Avvia();
            righe.Add(string.Format(CultureInfo.InvariantCulture, "--- {0}: {1}; dati {2}", prova, Programmi[prova].Descrizione,
                PercorsiDati.Cartella));
            regista = Object.FindAnyObjectByType<RegistaDialoghi>();
            // Imposta sottotitoli spenti per la prova dialogo-sottotitoli-spenti
            if (prova == SottotitoliSpenti)
            {
                var hud = Object.FindAnyObjectByType<HudLucio>();
                if (hud != null) hud.SottotitoliAttivi = false;
            }
            fotoDialoghi = prova == Bando && Programmi[prova].FotoHud;
            premiE = false;
            premiUno = false;
            premiDue = false;
            premiSalto = false;
            premiAvanti = false;
            premiAttacco = false;
            premiParata = false;
            if (prova == Passaggio) s.FotoFatta = true;
            PreparaTastiera();
            if (Programmi[prova].FotoHud) ProvaGuardie.PreparaHudProva();
            if (EUnaGuasto(prova) || EUnPassaggioTorrani(prova)) PreparaGuasto();
        }

        static void Esegui(string prova, float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (prova == Bando)
            {
                EseguiBando(t, lucio, gestore);
                OsservaRigaOggi(t, gestore);
            }
            else if (prova == Avvistato) EseguiAvvistato(t, lucio, gestore);
            else if (prova == Perso) EseguiPerso(t, lucio, gestore);
            else if (prova == Fuga) EseguiFuga(t, lucio, gestore);
            else if (prova == Salvataggio) EseguiSalvataggio(t, lucio, gestore);
            else if (prova == SottotitoliSpenti) EseguiSottotitoliSpenti(t, lucio, gestore);
            else if (prova == FugaFurtiva) EseguiFugaFurtiva(t, lucio, gestore);
            else if (prova == FugaTempo) EseguiFugaTempo(t, lucio, gestore);
            else if (prova == FugaRumorosa) EseguiFugaRumorosa(t, lucio, gestore);
            else if (prova == FugaTuffo) EseguiFugaTuffo(t, lucio, gestore);
            else if (prova == Passaggio) EseguiPassaggio(t, lucio, gestore);
            else if (prova == FugaFoto) EseguiFugaFoto(t, lucio, gestore);
            else if (prova == PapaFurtiva) EseguiPapaFurtiva(t, lucio, gestore);
            else if (prova == PapaCorteo) EseguiPapaCorteo(t, lucio, gestore);
            else if (prova == PapaRumorosa) EseguiPapaRumorosa(t, lucio, gestore);
            else if (prova == PapaPerso) EseguiPapaPerso(t, lucio, gestore);
            else if (prova == PapaFoto) EseguiPapaFoto(t, lucio, gestore);
            else if (prova == AsinelliFurtiva) EseguiAsinelliFurtiva(t, lucio, gestore);
            else if (prova == AsinelliRumorosa) EseguiAsinelliRumorosa(t, lucio, gestore);
            else if (prova == AsinelliPerso) EseguiAsinelliPerso(t, lucio, gestore);
            else if (prova == AsinelliFoto) EseguiAsinelliFoto(t, lucio, gestore);
            else if (prova == GuastoTutto) EseguiGuastoConFacoltativi(t, lucio, gestore, true);
            else if (prova == GuastoNessuno) EseguiGuastoConFacoltativi(t, lucio, gestore, false);
            else if (prova == GuastoCrollo) EseguiGuastoFermo(t, lucio, gestore, true);
            else if (prova == GuastoTempo) EseguiGuastoFermo(t, lucio, gestore, false, true);
            else if (prova == PassaggioGuasto) EseguiGuastoPassaggio(t, lucio, gestore);
            else if (prova == GuastoFoto) EseguiGuastoFoto(t, lucio, gestore);
            else if (prova == TorraniFurtiva) EseguiTorraniFurtiva(t, lucio, gestore);
            else if (prova == TorraniRumorosa) EseguiTorraniRumorosa(t, lucio, gestore);
            else if (prova == TorraniSconfitta) EseguiTorraniSconfitta(t, lucio, gestore);
            else if (prova == TorraniSalvataggio) EseguiTorraniSalvataggio(t, lucio, gestore);
            else if (prova == PassaggioTorrani) EseguiTorraniPassaggio(t, lucio, gestore);
            else if (prova == TorraniFoto) EseguiTorraniFoto(t, lucio, gestore);
            else if (prova == PrimaOra) EseguiPrimaOra(t, lucio, gestore);
            else if (prova == RitornoRocca) EseguiRitornoRocca(t, lucio, gestore);
            else if (prova == RitornoFurtivoRifiutato) EseguiRitornoFurtivoRifiutato(t, lucio, gestore);
            else if (prova == RitornoSconfitta) EseguiRitornoSconfitta(t, lucio, gestore);
            else if (prova == RitornoStatua) EseguiRitornoStatua(t, lucio, gestore);
            else if (prova == RitornoSalvataggio) EseguiRitornoSalvataggio(t, lucio, gestore);
            else if (prova == PassaggioRitorno) EseguiRitornoPassaggio(t, lucio, gestore);
            else if (prova == RitornoFoto) EseguiRitornoFoto(t, lucio, gestore);
            else if (EUnaEpilogo(prova)) EseguiEpilogo(prova, t, lucio, gestore);
        }

        /// <summary>
        /// Il primo tratto comune: si aspetta sul tetto che le guardie girino altrove, si va al posto nascosto più vicino ai bandi,
        /// poi si resta nascosti lì finché l'Ascolta non è finito. Se non c'è un posto nascosto si aspetta: l'Allarme fallirebbe la tappa.
        /// </summary>
        static bool AiBandiEAscolto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogo(t, gestore);
            if (bandi == null) return false;
            if (!s.AiBandi)
            {
                if (t < TempoAiBandi) return false;
                var posto = PostoNasco(bandi.Posizione, 4.5f, lucio, out var visibilita, bandi.transform.forward);
                if (visibilita >= VisibilitaSicura) return false;   // aspetta sul tetto che le guardie guardino altrove
                s.AiBandi = true;
                Porta(lucio, posto, Imbardata(posto, bandi.Posizione));
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} ai bandi, il posto nascosto vede {1:0.00}", t, visibilita));
            }
            if (gestore.IndiceObiettivo != IndiceAscolta) return gestore.IndiceObiettivo > IndiceAscolta;
            // Resta nascosto: appena una guardia lo vede si sposta sul posto nascosto più vicino, senza aspettare il giro dopo.
            if (VistoOra(lucio) < VisibilitaSicura) return false;
            var rifugio = PostoNasco(bandi.Posizione, RaggioAscolto, lucio, out var visto, bandi.transform.forward);
            if (visto >= VisibilitaSicura) return false;
            Porta(lucio, rifugio, Imbardata(rifugio, bandi.Posizione));
            return false;
        }

        static void EseguiBando(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo == IndiceSegui)
            {
                Pedina(lucio);
                if (!s.FotoFatta && s.InizioSegui >= 0f && t - s.InizioSegui >= TempoPrimaDellaFoto)
                {
                    s.FotoFatta = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva(Bando, 1));
                }
                return;
            }
            if (gestore.IndiceObiettivo == IndiceFuggi) VaiAiTetti(lucio);
            else if (gestore.IndiceObiettivo >= IndiceNerina) VaiDaNerina(lucio);
        }

        static void EseguiAvvistato(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.Stato == StatoMissione.Fallita)
            {
                if (s.TempoFallimento < 0f)
                {
                    s.TempoFallimento = t;
                    s.Motivo = gestore.Motivo;
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} FALLITA motivo {1} messaggio HUD \"{2}\"",
                        t, gestore.Motivo, MessaggioHud()));
                    s.FotoFatta = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva(Avvistato, 1));
                }
                if (!s.Riprovato && t - s.TempoFallimento >= TempoPrimaDellaRiprova) Riprova(lucio, gestore, t);
                return;
            }
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo != IndiceSegui || s.TempoFallimento >= 0f) return;
            var guardia = Guardia.Attive.OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();
            // Una guardia vale solo se, andandole davanti, Lucio resta dentro il raggio del Segui: le ronde stanno lontane dal
            // cammino di ser Anselmo (servono all'ascolto), quindi spesso nessuna ci arriva.
            if (guardia != null && InPianta(guardia.transform.position, anselmo.Posizione) <= RaggioSegui - 4f)
            {
                var davanti = guardia.transform.position + guardia.transform.forward * 3f;
                davanti.y = 0f;
                Porta(lucio, davanti, Imbardata(davanti, guardia.transform.position));
                return;
            }
            // Altrimenti lo vede ser Anselmo stesso: per la regola basta che qualcuno lo veda (Avvistato).
            if (anselmo == null) return;
            var incontro = anselmo.transform.position + anselmo.transform.forward * 3f;
            incontro.y = 0f;
            Porta(lucio, incontro, Imbardata(incontro, anselmo.transform.position));
        }

        static void Riprova(ControlloreLucio lucio, GestoreMissione gestore, float t)
        {
            if (bandi != null) Porta(lucio, PostoNasco(bandi.Posizione, 12f, lucio, out _));
            s.Riprovato = true;
            s.TempoRiprova = t;
            var riuscito = gestore.Riprova();
            s.IndiceRiprova = gestore.IndiceObiettivo;
            s.StatoRiprova = gestore.Stato;
            s.TestoRiprova = gestore.TestoObiettivo;
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Riprova {1}: indice {2} stato {3} obiettivo \"{4}\"",
                t, riuscito, s.IndiceRiprova, s.StatoRiprova, s.TestoRiprova));
        }

        static void EseguiPerso(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo != IndiceSegui || bandi == null || t < s.ProssimoRiparo) return;
            s.ProssimoRiparo = t + 0.5f;
            var posto = PostoNasco(bandi.Posizione, RaggioAscolto, lucio, out _);
            Porta(lucio, posto, Imbardata(posto, bandi.Posizione));
        }

        static void EseguiFuga(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            // Dopo l'arrivo da Nerina c'è il Parla (5.4): E e la prima scelta come nella prova del bando.
            GuidaDialogo(t, gestore);
            if (!s.Ripreso)
            {
                s.Ripreso = true;
                var riuscito = gestore.Riprendi(IndiceFuggi);
                s.InCacciaAllInizio = Guardia.Attive.Count(g => g.Stato == StatoGuardia.InCaccia);
                s.AllarmeAllInizio = CacciaInCorso();
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} ripresa dal Fuggi {1}: guardie in caccia {2}, allarme {3}, distanza dai tetti {4:0.0} m",
                    t, riuscito, s.InCacciaAllInizio, s.AllarmeAllInizio,
                    tetti == null ? -1f : InPianta(lucio.transform.position, tetti.Posizione)));
            }
            // La caccia comune si apre in LateUpdate, dopo le guardie: al primo fotogramma non è ancora in corso.
            if (!s.AllarmeAllInizio && t <= TempoDellaVerifica && t >= 0.1f && CacciaInCorso())
            {
                s.AllarmeAllInizio = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} caccia comune in corso (allarme True)", t));
            }
            if (t >= 1.5f) VaiAiTetti(lucio);
            if (gestore.IndiceObiettivo >= IndiceNerina) VaiDaNerina(lucio);
        }

        static void EseguiSalvataggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (SessionState.GetInt(ChiaveFase, 0) == 2)
            {
                if (s.FaseDue) return;
                s.FaseDue = true;
                s.IndiceRipreso = gestore.IndiceObiettivo;
                s.StatoRipreso = gestore.Stato;
                s.TestoRipreso = gestore.TestoObiettivo;
                s.SalvataggioOk = SessionState.GetBool(ChiaveSalvataggioOk, false);
                s.SalvataggioLetto = s.SalvataggioOk;
                s.Salvataggio = SessionState.GetString(ChiaveSalvataggioLetto, "");
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} dopo il rientro in Play: indice {1} stato {2} obiettivo \"{3}\"",
                    t, s.IndiceRipreso, s.StatoRipreso, s.TestoRipreso));
                return;
            }
            if (!AiBandiEAscolto(t, lucio, gestore) || s.ScrittoSalvataggio) return;
            s.ScrittoSalvataggio = true;
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            var letto = file.Carica(out var dati);
            s.SalvataggioLetto = true;
            s.SalvataggioOk = letto && dati != null && dati.MissioneId == IdMissione && dati.IndiceObiettivo == IndiceSegui;
            s.Salvataggio = letto
                ? $"id {dati.MissioneId} indice {dati.IndiceObiettivo} (atteso {IdMissione}, {IndiceSegui}) in {file.Percorso}"
                : $"assente o illeggibile in {file.Percorso}";
            SessionState.SetBool(ChiaveSalvataggioOk, s.SalvataggioOk);
            SessionState.SetString(ChiaveSalvataggioLetto, s.Salvataggio);
            SessionState.SetInt(ChiaveFase, 2);
            righe.Add($"t {t:0.00} salvataggio: {s.Salvataggio}");
        }


        static void EseguiSottotitoliSpenti(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            // Imposta i sottotitoli spenti per questa prova
            var hud = Object.FindAnyObjectByType<HudLucio>();
            if (hud != null && !s.SottotitoliSpentiImpostati)
            {
                s.SottotitoliSpentiImpostati = true;
                hud.SottotitoliAttivi = false;
                righe.Add($"t {t:0.00} sottotitoli spenti attivati");
            }
            // Il bando non deve mai comparire; le scelte di Nerina sì.
            if (hud != null && hud.BattutaVisibile && regista != null && regista.InCorso && regista.Corrente.HasValue)
            {
                if (gestore.IndiceObiettivo == IndiceAscolta) s.BandoMostrato = true;
                if (regista.Corrente.Value.Scelte.Count > 0) s.ScelteMostrate = true;
            }
            // Usa la logica del bando per il resto
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo == IndiceSegui)
            {
                Pedina(lucio);
                if (!s.FotoFatta && s.InizioSegui >= 0f && t - s.InizioSegui >= TempoPrimaDellaFoto)
                {
                    s.FotoFatta = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva("dialogo-bando", 1));
                }
                return;
            }
            if (gestore.IndiceObiettivo == IndiceFuggi) VaiAiTetti(lucio);
            else if (gestore.IndiceObiettivo >= IndiceNerina) VaiDaNerina(lucio);
        }

        /// <summary>La missione 2 da capo a fine: ogni tappa è un teletrasporto al bersaglio, i dialoghi si mandano avanti con E e 1.</summary>
        static void EseguiFugaFurtiva(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (CacciaInCorso()) s.AllarmeMai = true;
            GuidaDialogoFuga(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case 0:
                    if (cortileFuga == null || s.AiCortile) return;
                    s.AiCortile = true;
                    Porta(lucio, cortileFuga.Posizione);
                    return;
                case 1:
                    if (ermes == null) return;
                    if (!s.ParlatoErmes)
                    {
                        s.ParlatoErmes = true;
                        Porta(lucio, ermes.Posizione, Imbardata(ermes.Posizione, cortileFuga != null ? cortileFuga.Posizione : ermes.Posizione));
                    }
                    return;
                case 2:
                    if (registroFuga == null) return;
                    if (!s.ARegistroFuga)
                    {
                        // Gli uomini dell'Ordine entrano dal varco e guardano dritto nello studio aperto: a scala 1 il varco
                        // sta a 21 m dal registro, dentro la vista delle guardie. Si legge mentre tornano verso la strada.
                        if (VisibilitaPrevista(registroFuga.Posizione, lucio) >= VisibilitaSicura) return;
                        s.ARegistroFuga = true;
                        Porta(lucio, registroFuga.Posizione);
                        return;
                    }
                    PremiE(t);
                    return;
                case 3:
                    if (registroFuga == null) return;
                    if (!s.ARegistroFuga)
                    {
                        s.ARegistroFuga = true;
                        Porta(lucio, registroFuga.Posizione);
                    }
                    return;
                case 4:
                    if (canaleFuga == null || s.AlCanaleFuga) return;
                    s.AlCanaleFuga = true;
                    Porta(lucio, canaleFuga.Posizione);
                    return;
                case 5:
                    if (vascheFuga == null || s.AlleVascheFuga) return;
                    s.AlleVascheFuga = true;
                    Porta(lucio, vascheFuga.Posizione);
                    return;
                default:
                    if (nerinaFuga == null || s.DaNerinaFuga) return;
                    s.DaNerinaFuga = true;
                    Porta(lucio, nerinaFuga.Posizione);
                    return;
            }
        }

        /// <summary>La missione 2 non ruba il registro: il tempo limite dell'obiettivo la fa fallire.</summary>
        static void EseguiFugaTempo(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoFuga(t, gestore);
            if (gestore.IndiceObiettivo == 0 && !s.AiCortile)
            {
                s.AiCortile = true;
                Porta(lucio, cortileFuga != null ? cortileFuga.Posizione : Vector3.zero);
            }
            else if (gestore.IndiceObiettivo == 1 && !s.ParlatoErmes && ermes != null)
            {
                s.ParlatoErmes = true;
                Porta(lucio, ermes.Posizione, Imbardata(ermes.Posizione, cortileFuga != null ? cortileFuga.Posizione : ermes.Posizione));
            }
            else if (gestore.IndiceObiettivo >= 2 && !s.AlCanaleFuga)
            {
                // Lontano dalle guardie: qui conta solo che il tempo dell'obiettivo scada.
                s.AlCanaleFuga = true;
                if (canaleFuga != null) Porta(lucio, canaleFuga.Posizione);
            }
        }

        /// <summary>Si fa vedere dagli uomini dell'Ordine, poi ruba lo stesso il registro e completa con l'allarme.</summary>
        static void EseguiFugaRumorosa(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (CacciaInCorso()) s.AllarmeRumoroso = true;
            GuidaDialogoFuga(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case 0:
                    if (cortileFuga != null && !s.AiCortile)
                    {
                        s.AiCortile = true;
                        Porta(lucio, cortileFuga.Posizione);
                    }
                    return;
                case 1:
                    if (ermes != null && !s.ParlatoErmes)
                    {
                        s.ParlatoErmes = true;
                        Porta(lucio, ermes.Posizione,
                            Imbardata(ermes.Posizione, cortileFuga != null ? cortileFuga.Posizione : ermes.Posizione));
                    }
                    return;
                case 2:
                    if (registroFuga == null) return;
                    if (!s.ARegistroFuga)
                    {
                        s.ARegistroFuga = true;
                        Porta(lucio, registroFuga.Posizione);
                        s.TempoFoto = t;
                        return;
                    }
                    if (!s.AllarmeRumoroso)
                    {
                        var uomo = UomoDellOrdine(lucio);
                        if (uomo == null || t - s.TempoFoto < 0.5f) return;
                        var davanti = uomo.transform.position + uomo.transform.forward * 3f;
                        davanti.y = 0f;
                        Porta(lucio, davanti, Imbardata(davanti, uomo.transform.position));
                        return;
                    }
                    Porta(lucio, registroFuga.Posizione);
                    PremiE(t);
                    return;
                case 3:
                    PortaAlRegistro(lucio);
                    return;
                default:
                    EseguiFugaFinale(t, lucio, gestore);
                    return;
            }
        }

        /// <summary>Dal punto di tuffo si butta in acqua e nuota fino alle vasche, senza teletrasporti in mezzo.</summary>
        static void EseguiFugaTuffo(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoFuga(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case 0:
                    if (cortileFuga != null && !s.AiCortile)
                    {
                        s.AiCortile = true;
                        Porta(lucio, cortileFuga.Posizione);
                    }
                    return;
                case 1:
                    if (ermes != null && !s.ParlatoErmes)
                    {
                        s.ParlatoErmes = true;
                        Porta(lucio, ermes.Posizione,
                            Imbardata(ermes.Posizione, cortileFuga != null ? cortileFuga.Posizione : ermes.Posizione));
                    }
                    return;
                case 2:
                    if (registroFuga == null) return;
                    if (!s.ARegistroFuga)
                    {
                        s.ARegistroFuga = true;
                        Porta(lucio, registroFuga.Posizione);
                        return;
                    }
                    PremiE(t);
                    return;
                case 3:
                    PortaAlRegistro(lucio);
                    return;
                case 4:
                    if (canaleFuga == null || s.AlCanaleFuga) return;
                    s.AlCanaleFuga = true;
                    Porta(lucio, canaleFuga.Posizione, AngoloDelTuffo(canaleFuga.Posizione));
                    s.TempoFoto = t;
                    return;
                case 5:
                    if (!s.TuffoFatto)
                    {
                        if (t - s.TempoFoto < AttesaTuffo) return;
                        s.TuffoFatto = true;
                        premiSalto = true;
                        righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} dal punto di tuffo {1}", t, F(lucio.transform.position)));
                        return;
                    }
                    if (lucio.InAcqua && !s.Nuotato)
                    {
                        s.Nuotato = true;
                        righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} in acqua, nuoto cominciato {1}", t, F(lucio.transform.position)));
                    }
                    if (!s.Nuotato) return;
                    premiAvanti = true;
                    if (vascheFuga != null)
                    {
                        var verso = vascheFuga.Posizione - lucio.transform.position;
                        verso.y = 0f;
                        if (verso.sqrMagnitude > 0.01f)
                            lucio.Telecamera.Orienta(Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg);
                    }
                    return;
                default:
                    premiAvanti = false;
                    EseguiFugaFinale(t, lucio, gestore);
                    return;
            }
        }

        /// <summary>La missione 1 fino in fondo, poi la verifica dopo il passaggio automatico alla missione 2.</summary>
        static void EseguiPassaggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (SessionState.GetInt(ChiaveFase, 0) == 2)
            {
                if (s.FaseDue) return;
                var avvio = Object.FindAnyObjectByType<AvvioMissione>();
                var ciclo = Object.FindAnyObjectByType<CicloGiornoNotte>();
                if (avvio == null || ciclo == null || avvio.GetInstanceID() == s.AvvioIniziale) return;
                s.FaseDue = true;
                s.IdRipreso = avvio.Id;
                s.OraRipresa = ciclo.Ora;
                var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                    AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
                s.SalvataggioOk = file.Carica(out var dati) && dati != null && dati.MissioneId == IdFuga &&
                                  dati.IndiceObiettivo == 0 &&
                                  MissioniDelGioco.Successiva(avvio.Id) == MissioniDelGioco.IdLIngressoDelPapa;
                s.Salvataggio = file.Percorso;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} dopo il passaggio: id {1}, ora {2:0.0}, salvataggio {3}", t, s.IdRipreso, s.OraRipresa, s.Salvataggio));
                return;
            }
            EseguiBando(t, lucio, gestore);
            if (gestore.Stato != StatoMissione.Riuscita) return;
            if (SessionState.GetInt(ChiaveFase, 0) == 2) return;
            s.AvvioIniziale = Object.FindAnyObjectByType<AvvioMissione>()?.GetInstanceID() ?? 0;
            SessionState.SetInt(ChiaveFase, 2);
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} missione 1 riuscita: aspetto il passaggio", t));
        }

        /// <summary>Le sei foto della missione 2, scattate mentre la missione avanza.</summary>
        static void EseguiFugaFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoFuga(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case 0:
                    if (!s.FotoStrada)
                    {
                        if (s.TempoFoto < 0f)
                        {
                            s.TempoFoto = t;
                            OrientA(lucio, cortileFuga != null ? cortileFuga.Posizione : lucio.transform.position + lucio.transform.forward * 10f);
                        }
                        else if (t - s.TempoFoto >= AttesaFoto)
                        {
                            var fuori = cortileFuga != null ? lucio.transform.position - cortileFuga.Posizione : lucio.transform.forward * 10f;
                            fuori.y = 0f;
                            FotoFuga("01-strada-palazzo", lucio.transform.position + Vector3.up * 3f + fuori.normalized * 8f,
                                cortileFuga != null ? cortileFuga.Posizione + Vector3.up * 2f : lucio.transform.position + lucio.transform.forward * 15f);
                            s.FotoStrada = true;
                            s.TempoFoto = t;
                        }
                        return;
                    }
                    if (!s.AiCortile)
                    {
                        s.AiCortile = true;
                        Porta(lucio, cortileFuga != null ? cortileFuga.Posizione : lucio.transform.position);
                        s.TempoFoto = t;
                        return;
                    }
                    return;
                case 1:
                    if (!s.FotoCortile)
                    {
                        if (t - s.TempoFoto < AttesaFoto) return;
                        var guardia = Guardia.Attive.OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();
                        FotoFuga("02-cortile-guardie", (cortileFuga != null ? cortileFuga.Posizione : lucio.transform.position) + Vector3.up * 3f,
                            guardia != null ? guardia.transform.position + Vector3.up * 1f :
                            (cortileFuga != null ? cortileFuga.Posizione : lucio.transform.position));
                        s.FotoCortile = true;
                    }
                    if (ermes != null && !s.ParlatoErmes)
                    {
                        s.ParlatoErmes = true;
                        Porta(lucio, ermes.Posizione,
                            Imbardata(ermes.Posizione, cortileFuga != null ? cortileFuga.Posizione : ermes.Posizione));
                    }
                    return;
                case 2:
                    if (registroFuga == null) return;
                    if (!s.ARegistroFuga)
                    {
                        s.ARegistroFuga = true;
                        Porta(lucio, registroFuga.Posizione, lucio.transform.eulerAngles.y);
                        s.TempoFoto = t;
                        return;
                    }
                    if (!s.FotoStudio)
                    {
                        if (t - s.TempoFoto < AttesaFoto) return;
                        var dentro = cortileFuga != null ? registroFuga.Posizione - cortileFuga.Posizione : Vector3.forward;
                        dentro.y = 0f;
                        if (dentro.sqrMagnitude < 0.01f) dentro = Vector3.forward;
                        FotoFuga("03-studio-registro", registroFuga.Posizione + dentro.normalized * 2.5f + Vector3.up * 2.2f,
                            registroFuga.Posizione + Vector3.up * 0.8f);
                        s.FotoStudio = true;
                        s.TempoFoto = t;
                        return;
                    }
                    if (!s.FotoOrdine)
                    {
                        var uomo = UomoDellOrdine(lucio);
                        if (uomo == null || t - s.TempoFoto < AttesaFoto) return;
                        FotoFuga("04-uomini-ordine", cortileFuga != null ? cortileFuga.Posizione + Vector3.up * 3f : lucio.transform.position + Vector3.up * 3f,
                            uomo.transform.position + Vector3.up * 1f);
                        s.FotoOrdine = true;
                        return;
                    }
                    PremiE(t);
                    return;
                case 3:
                    PortaAlRegistro(lucio);
                    return;
                case 4:
                    if (canaleFuga == null || s.AlCanaleFuga) return;
                    s.AlCanaleFuga = true;
                    Porta(lucio, canaleFuga.Posizione,
                        Imbardata(canaleFuga.Posizione, vascheFuga != null ? vascheFuga.Posizione : canaleFuga.Posizione));
                    s.TempoFoto = t;
                    return;
                case 5:
                    if (!s.FotoCanale && t - s.TempoFoto >= AttesaFoto)
                    {
                        var verso = vascheFuga != null && canaleFuga != null ? vascheFuga.Posizione - canaleFuga.Posizione : Vector3.forward;
                        verso.y = 0f;
                        var occhi = (canaleFuga != null ? canaleFuga.Posizione : lucio.transform.position) + Vector3.up * 3f +
                                    verso.normalized * 10f;
                        FotoFuga("05-canale-tuffo", occhi, canaleFuga != null ? canaleFuga.Posizione : lucio.transform.position);
                        s.FotoCanale = true;
                        s.TempoFoto = t;
                    }
                    if (vascheFuga != null && s.FotoCanale && !s.AlleVascheFuga)
                    {
                        s.AlleVascheFuga = true;
                        Porta(lucio, vascheFuga.Posizione);
                    }
                    return;
                default:
                    if (!s.DaNerinaFuga)
                    {
                        s.DaNerinaFuga = true;
                        var acqua = vascheFuga != null ? vascheFuga.Posizione : lucio.transform.position;
                        if (nerinaFuga != null) Porta(lucio, acqua, Imbardata(acqua, nerinaFuga.Posizione));
                        s.TempoFoto = t;
                        return;
                    }
                    if (!s.FotoVasche)
                    {
                        if (t - s.TempoFoto < AttesaFoto) return;
                        var acqua = vascheFuga != null ? vascheFuga.Posizione : lucio.transform.position;
                        var riva = nerinaFuga != null ? nerinaFuga.Posizione : acqua;
                        var asse = riva - acqua;
                        asse.y = 0f;
                        var lato = asse.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, asse.normalized) : Vector3.right;
                        var mira = (acqua + riva) * 0.5f + Vector3.up * 0.6f;
                        FotoFuga("06-vasche-nerina", mira + lato * 9f + Vector3.up * 3.2f, mira);
                        s.FotoVasche = true;
                        if (nerinaFuga != null) Porta(lucio, nerinaFuga.Posizione);
                        return;
                    }
                    EseguiFugaFinale(t, lucio, gestore);
                    return;
            }
        }

        /// <summary>La missione 3 per intero, nascondendosi nelle ombre dei portici: folla, accoglienza, pedinamento, colpo e fuga.</summary>
        static void EseguiPapaFurtiva(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (CacciaInCorso()) s.AllarmePapa = true;
            GuidaDialogoPapa(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceFollaPapa:
                    AllaFollaPapa(lucio);
                    return;
                case IndiceAccoglienzaPapa:
                    if (!s.AccoglienzaPapa && sassoferri != null)
                    {
                        s.AccoglienzaPapa = true;
                        Nasconditi(sassoferri.Posizione, lucio);
                    }
                    return;
                case IndiceSeguiPapa:
                    if (sassoferri != null) SeguiNascosto(lucio, sassoferri);
                    return;
                case IndiceEliminaPapa:
                    if (sassoferri == null || s.SassoferriUcciso) return;
                    SeguiNascosto(lucio, sassoferri);
                    if (!lucio.Nascosto) return;
                    s.SassoferriUcciso = true;
                    sassoferri.Abbatti();
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Sassoferri cade non visto {1}", t, F(sassoferri.Posizione)));
                    return;
                case IndiceFuggiPapa:
                    if (vicoloPapa != null && !s.AlVicoloPapa)
                    {
                        s.AlVicoloPapa = true;
                        Porta(lucio, vicoloPapa.Posizione);
                    }
                    return;
                default:
                    VaiDaNerinaPapa(t, lucio, gestore);
                    return;
            }
        }

        /// <summary>Un allarme accanto al papa: la guardia più vicina lo insegue e la missione deve fallire con CorteoDisturbato.</summary>
        static void EseguiPapaCorteo(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoPapa(t, gestore);
            if (gestore.IndiceObiettivo < IndiceSeguiPapa)
            {
                EseguiPapaAvvicinamento(t, lucio, gestore);
                return;
            }
            if (gestore.Stato != StatoMissione.InCorso || papa == null) return;
            if (t - s.TempoAzionePapa < 1f) return;
            s.TempoAzionePapa = t;
            var posto = papa.transform.position + papa.transform.forward * 2.5f;
            Porta(lucio, new Vector3(posto.x, 0f, posto.z), Imbardata(lucio.transform.position, papa.transform.position));
            var guardia = Guardia.Attive.OrderBy(g => InPianta(g.transform.position, papa.transform.position)).FirstOrDefault();
            if (guardia == null) return;
            guardia.Richiama(lucio.transform.position);
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} allarme accanto al papa: {1} in caccia a {2:0.0} m da lui",
                t, guardia.name, InPianta(guardia.transform.position, papa.transform.position)));
        }

        /// <summary>Sassoferri colpito quando il corteo è lontano, poi l'allarme e la fuga: la missione resta in piedi.</summary>
        static void EseguiPapaRumorosa(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (CacciaInCorso()) s.AllarmePapa = true;
            GuidaDialogoPapa(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceFollaPapa:
                    AllaFollaPapa(lucio);
                    return;
                case IndiceAccoglienzaPapa:
                    if (sassoferri != null) Nasconditi(sassoferri.Posizione, lucio);
                    return;
                case IndiceSeguiPapa:
                    if (sassoferri != null) SeguiNascosto(lucio, sassoferri);
                    return;
                case IndiceEliminaPapa:
                    if (sassoferri == null || s.SassoferriUcciso) return;
                    SeguiNascosto(lucio, sassoferri);
                    if (papa != null && InPianta(sassoferri.Posizione, papa.transform.position) < 2f * MargineDalPapa) return;
                    s.SassoferriUcciso = true;
                    sassoferri.Abbatti();
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Sassoferri colpito a {1:0.0} m dal papa", t,
                        papa != null ? InPianta(sassoferri.Posizione, papa.transform.position) : -1f));
                    return;
                case IndiceFuggiPapa:
                    if (!s.AllarmePapa)
                    {
                        s.AllarmePapa = true;
                        var guardia = Guardia.Attive.OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();
                        if (guardia != null)
                        {
                            guardia.Richiama(lucio.transform.position);
                            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} {1} lo insegue lontano dal papa", t, guardia.name));
                        }
                        return;
                    }
                    if (vicoloPapa != null && !s.AlVicoloPapa)
                    {
                        s.AlVicoloPapa = true;
                        Porta(lucio, vicoloPapa.Posizione);
                    }
                    return;
                default:
                    VaiDaNerinaPapa(t, lucio, gestore);
                    return;
            }
        }

        /// <summary>Lucio resta alla porta mentre Sassoferri se ne va: il Segui deve fallire con BersaglioPerso.</summary>
        static void EseguiPapaPerso(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoPapa(t, gestore);
            if (gestore.IndiceObiettivo < IndiceSeguiPapa)
            {
                EseguiPapaAvvicinamento(t, lucio, gestore);
                return;
            }
            if (follaPapa != null && !s.AllaFollaPapa) s.AllaFollaPapa = true;
            if (follaPapa != null && InPianta(lucio.transform.position, follaPapa.Posizione) > 1f)
                Porta(lucio, follaPapa.Posizione);
        }

        static void EseguiPapaAvvicinamento(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.IndiceObiettivo == IndiceFollaPapa)
            {
                AllaFollaPapa(lucio);
                return;
            }
            if (!s.AccoglienzaPapa && sassoferri != null)
            {
                s.AccoglienzaPapa = true;
                Nasconditi(sassoferri.Posizione, lucio);
            }
        }

        /// <summary>Le cinque foto della missione 3, scattate mentre la scena si popola.</summary>
        static void EseguiPapaFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoPapa(t, gestore);
            // Il vicolo si fotografa subito: arrivandoci col corteo ci vorrebbero i minuti del Segui.
            if (!s.FotoVicoloPapa && nerinaPapa != null)
            {
                var mira = nerinaPapa.Posizione + Vector3.up * 1.2f;
                // Dall'imbocco del vicolo, in mezzo alla luce della strada: dentro il vicolo è troppo buio per vederla.
                var imbocco = vicoloPapa != null ? vicoloPapa.Posizione : mira + Vector3.forward * 10f;
                FotoFuga("04-vicolo-nerina", new Vector3(imbocco.x, 2.2f, imbocco.z), mira);
                s.FotoVicoloPapa = true;
                s.TempoFoto = t;
                return;
            }
            // La folla è a otto metri dalla partenza: il primo obiettivo si chiude prima che il fotogramma arrivi qui.
            if (!s.FotoPortaPapa)
            {
                var mira = follaPapa != null ? follaPapa.Posizione : lucio.transform.position;
                // Il luogo della folla non ha imbardata: la porta è otto metri oltre la folla, dalla parte opposta di Sassoferri.
                var verso = sassoferri != null ? mira - sassoferri.Posizione : -Vector3.forward;
                verso.y = 0f;
                verso = verso.sqrMagnitude > 1e-4f ? verso.normalized : -Vector3.forward;
                // Dal dentro della città verso la porta, con la folla accalcata davanti al portone oltre Sassoferri.
                var guarda = sassoferri != null ? sassoferri.Posizione : mira;
                FotoFuga("01-porta-folla", guarda - verso * 4f + Vector3.up * 4.5f, guarda + verso * 16f + Vector3.up * 2f);
                s.FotoPortaPapa = true;
                s.TempoFoto = t;
                return;
            }
            switch (gestore.IndiceObiettivo)
            {
                case IndiceFollaPapa:
                    AllaFollaPapa(lucio);
                    return;
                case IndiceAccoglienzaPapa:
                    if (!s.FotoAccoglienzaPapa)
                    {
                        if (s.TempoFoto < 0f) s.TempoFoto = t;
                        else if (t - s.TempoFoto >= AttesaFoto && sassoferri != null)
                        {
                            var mira = sassoferri.Posizione + Vector3.up * 1.5f;
                            FotoFuga("02-accoglienza", mira + sassoferri.transform.forward * 7f + Vector3.up * 2.5f, mira);
                            s.FotoAccoglienzaPapa = true;
                            s.TempoFoto = t;
                            return;
                        }
                    }
                    if (sassoferri != null) Nasconditi(sassoferri.Posizione, lucio);
                    return;
                case IndiceSeguiPapa:
                    if (!s.FotoCorteoPapa)
                    {
                        if (s.TempoFoto < 0f) s.TempoFoto = t;
                        else if (t - s.TempoFoto >= AttesaFoto && papa != null)
                        {
                            var mira = papa.transform.position + Vector3.up * 1.8f;
                            var diLato = papa.transform.right * 12f + Vector3.up * 6f;
                            FotoFuga("03-corteo-strada", mira + diLato, mira);
                            s.FotoCorteoPapa = true;
                            s.TempoFoto = t;
                            return;
                        }
                    }
                    else if (!s.FotoDallAltoPapa)
                    {
                        if (t - s.TempoFoto >= AttesaFoto && papa != null)
                        {
                            var mira = papa.transform.position;
                            FotoFuga("05-corteo-dallalto", mira + Vector3.up * 25f + papa.transform.right * 4f, mira + Vector3.forward * 2f);
                            s.FotoDallAltoPapa = true;
                            s.TempoFoto = t;
                            return;
                        }
                    }
                    if (sassoferri != null) SeguiNascosto(lucio, sassoferri);
                    return;
                default:
                    if (vicoloPapa != null && !s.AlVicoloPapa)
                    {
                        s.AlVicoloPapa = true;
                        Porta(lucio, vicoloPapa.Posizione);
                    }
                    return;
            }
        }

        /// <summary>Manda avanti i dialoghi della missione 3: E salta le battute, 1 sceglie; a Nerina preme E per cominciare.</summary>
        static void GuidaDialogoPapa(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (!regista.InCorso)
            {
                if (gestore.IndiceObiettivo >= IndiceNerinaPapa) PremiE(t);
                return;
            }
            var corrente = regista.Corrente;
            if (!corrente.HasValue) return;
            if (corrente.Value.Scelte.Count > 0) premiUno = true;
            else PremiE(t);
        }

        /// <summary>Il primo passo: in mezzo alla folla davanti alla porta (dentro il raggio dell'obiettivo, non in un'ombra fuori).</summary>
        static void AllaFollaPapa(ControlloreLucio lucio)
        {
            s.AllaFollaPapa = true;
            if (follaPapa == null || InPianta(lucio.transform.position, follaPapa.Posizione) < 1f) return;
            Porta(lucio, follaPapa.Posizione);
        }

        /// <summary>Porta Lucio nel nascondiglio più vicino al bersaglio: la folla e le ombre dei portici lo coprono.</summary>
        static void Nasconditi(Vector3 bersaglio, ControlloreLucio lucio)
        {
            var posto = NascondiglioPiuVicino(bersaglio);
            if (InPianta(lucio.transform.position, posto) < 0.5f) return;
            Porta(lucio, posto, Imbardata(posto, bersaglio));
        }

        /// <summary>
        /// Pedina Sassoferri restando in un nascondiglio dentro il raggio del Segui. Le ombre dei portici sono ogni venti metri:
        /// quando quella più vicina è troppo lontana o è già la sua, gli va dietro a piedi invece di restare indietro.
        /// </summary>
        static void SeguiNascosto(ControlloreLucio lucio, PersonaggioMissione bersaglio)
        {
            var punto = bersaglio.Posizione;
            if (lucio.Nascosto && InPianta(lucio.transform.position, punto) <= DistanzaPedinamentoPapa) return;
            var ombra = NascondiglioEntro(punto, DistanzaPedinamentoPapa);
            if (ombra.HasValue && InPianta(ombra.Value, lucio.transform.position) > 1f)
            {
                Porta(lucio, ombra.Value, Imbardata(ombra.Value, punto));
                return;
            }
            var avanti = bersaglio.transform.forward;
            var dietro = punto - new Vector3(avanti.x, 0f, avanti.z) * 6f;
            dietro.y = 0f;
            Porta(lucio, dietro, Imbardata(dietro, punto));
        }

        static Vector3? NascondiglioEntro(Vector3 punto, float raggio)
        {
            Nascondiglio migliore = null;
            var minima = raggio;
            foreach (var nascondiglio in Nascondiglio.Attivi)
            {
                var distanza = InPianta(nascondiglio.transform.position, punto);
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = nascondiglio;
            }
            if (migliore == null) return null;
            var posizione = migliore.transform.position;
            return new Vector3(posizione.x, 0f, posizione.z);
        }

        static Vector3 NascondiglioPiuVicino(Vector3 punto)
        {
            Nascondiglio migliore = null;
            var minima = float.MaxValue;
            foreach (var nascondiglio in Nascondiglio.Attivi)
            {
                var distanza = InPianta(nascondiglio.transform.position, punto);
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = nascondiglio;
            }
            if (migliore == null) return new Vector3(punto.x, 0f, punto.z);
            var posizione = migliore.transform.position;
            return new Vector3(posizione.x, 0f, posizione.z);
        }

        static void VaiDaNerinaPapa(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (nerinaPapa == null) return;
            if (!s.DaNerinaPapa)
            {
                s.DaNerinaPapa = true;
                var posto = nerinaPapa.Posizione - nerinaPapa.transform.forward * 1.5f;
                Porta(lucio, posto, Imbardata(lucio.transform.position, nerinaPapa.Posizione));
                return;
            }
            if (!regista.InCorso) PremiE(t);
        }

        /// <summary>Il resto della missione 2 (dal canale a Nerina), uguale per le prove che ci arrivano.</summary>
        static void EseguiFugaFinale(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.IndiceObiettivo == 4)
            {
                if (canaleFuga != null && !s.AlCanaleFuga)
                {
                    s.AlCanaleFuga = true;
                    Porta(lucio, canaleFuga.Posizione);
                }
                return;
            }
            if (gestore.IndiceObiettivo == 5)
            {
                if (vascheFuga != null && !s.AlleVascheFuga)
                {
                    s.AlleVascheFuga = true;
                    Porta(lucio, vascheFuga.Posizione);
                }
                return;
            }
            if (nerinaFuga != null && !s.DaNerinaFuga)
            {
                s.DaNerinaFuga = true;
                Porta(lucio, nerinaFuga.Posizione);
            }
        }

        static void PortaAlRegistro(ControlloreLucio lucio)
        {
            if (registroFuga == null) return;
            s.ARegistroFuga = true;
            if (InPianta(lucio.transform.position, registroFuga.Posizione) > 1f)
                Porta(lucio, registroFuga.Posizione);
        }

        /// <summary>L'imbardata del punto di tuffo più vicino: porta verso l'acqua.</summary>
        static float AngoloDelTuffo(Vector3 piedi)
        {
            var punto = PuntoTuffo.Tutti().OrderBy(p => (p.Partenza - piedi).sqrMagnitude).FirstOrDefault();
            var avanti = punto.Avanti;
            return avanti.sqrMagnitude > 1e-4f ? Mathf.Atan2(avanti.x, avanti.z) * Mathf.Rad2Deg : 0f;
        }

        static Guardia UomoDellOrdine(ControlloreLucio lucio) =>
            Guardia.Attive.Where(g => g != null && g.name.StartsWith("Uomo dell'Ordine", StringComparison.Ordinal))
                .OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();

        static void OrientA(ControlloreLucio lucio, Vector3 punto)
        {
            var verso = punto - lucio.transform.position;
            verso.y = 0f;
            if (verso.sqrMagnitude < 0.01f) return;
            lucio.Telecamera.Orienta(Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg);
        }

        /// <summary>Foto da una telecamera libera: la scena è illuminata dalle lanterne vere della missione.</summary>
        static void FotoFuga(string nome, Vector3 occhi, Vector3 mira)
        {
            var cartella = ProvaGuardie.CartellaFotoProva;
            Directory.CreateDirectory(cartella);
            var go = new GameObject("Telecamera foto fuga");
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1000f;
            if (Camera.main != null)
            {
                camera.clearFlags = Camera.main.clearFlags;
                camera.backgroundColor = Camera.main.backgroundColor;
                camera.cullingMask = Camera.main.cullingMask;
            }
            go.transform.SetPositionAndRotation(occhi, Quaternion.LookRotation((mira - occhi).normalized, Vector3.up));
            righe.Add($"foto {FotografieBologna.Scatta(camera, Path.Combine(cartella, nome + ".png"))} in {cartella}");
            Object.Destroy(go);
        }

        static float prossimaInterazione;

        static void PremiE(float t)
        {
            if (t < prossimaInterazione) return;
            prossimaInterazione = t + PassoTraBattute;
            premiE = true;
        }

        static void GuidaDialogoFuga(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (!regista.InCorso)
            {
                if (gestore.IndiceObiettivo == 1 || gestore.IndiceObiettivo >= 6) PremiE(t);
                return;
            }
            var corrente = regista.Corrente;
            if (!corrente.HasValue) return;
            if (corrente.Value.Scelte.Count > 0) premiUno = true;
            else PremiE(t);
        }

        static void Pedina(ControlloreLucio lucio)
        {
            if (anselmo == null)
            {
                anselmo = Personaggio(MissioniDelGioco.SerAnselmo);
                if (anselmo == null) return;
            }
            var posto = Pedinamento(lucio, anselmo);
            Porta(lucio, posto, Imbardata(posto, anselmo.Posizione));
        }

        static void VaiAiTetti(ControlloreLucio lucio)
        {
            if (tetti == null || s.AiTetti) return;
            s.AiTetti = true;
            Porta(lucio, tetti.Posizione);
            righe.Add($"t {Time.time - inizio:0.00} ai tetti dei tintori {F(tetti.Posizione)}");
        }

        static void VaiDaNerina(ControlloreLucio lucio)
        {
            if (nerina == null || s.DaNerina) return;
            s.DaNerina = true;
            Porta(lucio, nerina.Posizione);
        }

        /// <summary>
        /// Il punto meno visto attorno a <paramref name="centro"/>, entro il raggio dato: cono, distanza e raggi verso il corpo,
        /// quindi anche una colonna del portico vale come nascondiglio. <paramref name="visibilita"/> è quella che resta.
        /// </summary>
        static Vector3 PostoNasco(Vector3 centro, float raggio, ControlloreLucio lucio, out float visibilita, Vector3 verso = default)
        {
            var migliore = centro;
            var minima = float.MaxValue;
            for (var anello = 0; anello < 3; anello++)
            {
                var distanza = raggio * anello / 2f;
                for (var i = 0; i < 16; i++)
                {
                    var punto = centro + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * distanza;
                    punto.y = 0f;
                    // Solo davanti al cartello (il portico scoperto): di dietro ci sono i muri del palazzo, non un nascondiglio.
                    if (verso != Vector3.zero && Vector3.Dot(punto - centro, verso) < 0f) continue;
                    if (!Libero(punto)) continue;
                    var vista = Nascondiglio.Cerca(punto) != TipoNascondiglio.Nessuno ? 0f : VisibilitaPrevista(punto, lucio);
                    if (vista >= minima) continue;
                    minima = vista;
                    migliore = punto;
                }
            }
            visibilita = minima == float.MaxValue ? 1f : minima;
            return migliore;
        }

        /// <summary>Dietro ser Anselmo, a 10-18 m, nel punto che le guardie vedrebbero meno: il pedinamento della prova.</summary>
        static Vector3 Pedinamento(ControlloreLucio lucio, PersonaggioMissione bersaglio)
        {
            var centro = bersaglio.Posizione;
            var avanti = bersaglio.transform.forward;
            var migliore = lucio.transform.position;
            var minima = float.MaxValue;
            foreach (var raggio in new[] { 10f, 14f, 18f })
                for (var i = -3; i <= 3; i++)
                {
                    var direzione = Quaternion.Euler(0f, 180f + i * 20f, 0f) * avanti;
                    var punto = centro + new Vector3(direzione.x, 0f, direzione.z) * raggio;
                    punto.y = 0f;
                    if (InPianta(punto, centro) > DistanzaPedinamento || !Libero(punto)) continue;
                    var visibilita = VisibilitaPrevista(punto, lucio);
                    if (visibilita >= minima) continue;
                    minima = visibilita;
                    migliore = punto;
                }
            return migliore;
        }

        /// <summary>Quanto lo vedono adesso: la previsione dei coni e l'ultima visibilità vera delle guardie.</summary>
        static float VistoOra(ControlloreLucio lucio)
        {
            if (lucio.Nascosto) return 0f;
            var visto = VisibilitaPrevista(lucio.transform.position, lucio);
            foreach (var guardia in Guardia.Attive)
                if (guardia != null) visto = Mathf.Max(visto, guardia.UltimaVisibilita);
            return visto;
        }

        /// <summary>La visibilità che le guardie avrebbero di Lucio lì, con i raggi verso il corpo: la stessa regola di Guardia.</summary>
        static float VisibilitaPrevista(Vector3 piedi, ControlloreLucio lucio)
        {
            var massima = 0f;
            foreach (var guardia in Guardia.Attive)
            {
                if (guardia == null || guardia.Config == null || guardia.Accecata) continue;
                var config = guardia.Config;
                var occhi = guardia.transform.position + Vector3.up * config.AltezzaOcchi;
                var busto = piedi + Vector3.up * (lucio.AltezzaCorpo * 0.5f);
                var attenta = guardia.Stato >= StatoGuardia.InAllerta;
                if (CampoVisivo.Visibilita(occhi, guardia.transform.forward, busto, 1f, false, attenta, config) <= 0f) continue;
                var visibilita = CampoVisivo.Visibilita(occhi, guardia.transform.forward, busto,
                    ParteScoperta(occhi, piedi, lucio.AltezzaCorpo, config), false, attenta, config);
                if (visibilita > massima) massima = visibilita;
            }
            return massima;
        }

        /// <summary>La frazione dei punti del corpo di Lucio che nessun muro copre, con la maschera delle guardie.</summary>
        static float ParteScoperta(Vector3 occhi, Vector3 piedi, float altezza, ConfigGuardie config)
        {
            var punti = config.PuntiDelCorpo;
            if (punti == null || punti.Length == 0) return 1f;
            var maschera = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(LivelliGioco.Giocatore, LivelliGioco.Guardie, LivelliGioco.Folla);
            var scoperti = 0;
            foreach (var frazione in punti)
                if (!Physics.Linecast(occhi, piedi + Vector3.up * (altezza * frazione), maschera, QueryTriggerInteraction.Ignore)) scoperti++;
            return (float)scoperti / punti.Length;
        }

        static bool Libero(Vector3 piedi) => !Physics.CheckSphere(piedi + Vector3.up * 0.9f, 0.45f, ~0, QueryTriggerInteraction.Ignore);

        static void Registra(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.IndiceObiettivo != s.Indice)
            {
                s.Indice = gestore.IndiceObiettivo;
                if (s.Indice == IndiceSegui) s.InizioSegui = t;
                if (s.Indice >= IndiceNerina && tetti != null)
                    s.CompletatoAlLuogo = InPianta(lucio.transform.position, tetti.Posizione) <= RaggioFuggi(gestore);
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} ora l'obiettivo {1}: \"{2}\" (stato {3})",
                    t, s.Indice, gestore.TestoObiettivo, gestore.Stato));
            }
            if (t < prossimaRiga) return;
            prossimaRiga = t + Passo;
            righe.Add(Riga(t, lucio, gestore));
        }

        static string Riga(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            var caccia = Object.FindAnyObjectByType<GestoreCaccia>();
            var interazioni = lucio.TryGetComponent<InterazioniLucio>(out var fatte) ? fatte.Fatte : -1;
            var visibilita = Guardia.Attive.Count == 0 ? 0f : Guardia.Attive.Max(g => g.UltimaVisibilita);
            var inCaccia = Guardia.Attive.Count(g => g.Stato == StatoGuardia.InCaccia);
            return string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} {1} indice {2} motivo {3} | lucio {4} nascosto {5} copertura {6} visto {7:0.00} in caccia {8} allarme {9}" +
                " sconfitte {19} salute {20:0} terra {21} interazioni {22} nuota {23} tuffo {24} tempoOb {25:0.0}" +
                " | anselmo {10} tappa {11} arrivato {12} distanza {13:0.0} | tetti {14:0.0} | hud \"{15}\" \"{16}\" msg \"{17}\"" +
                " | guardie {18}",
                t, gestore.Stato, gestore.IndiceObiettivo, gestore.Motivo, F(lucio.transform.position), lucio.Nascosto, lucio.Copertura,
                visibilita, inCaccia, caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso,
                anselmo == null ? "-" : F(anselmo.Posizione), anselmo?.IndiceTappa ?? -1, anselmo?.Arrivato ?? false,
                anselmo == null ? -1f : InPianta(lucio.transform.position, anselmo.Posizione),
                tetti == null ? -1f : InPianta(lucio.transform.position, tetti.Posizione),
                TestoHud("missione-titolo", ""), TestoHud("missione-obiettivo", ""), MessaggioHud(),
                string.Join("; ", Guardia.Attive.OrderBy(g => g.name, StringComparer.Ordinal).Select(g => string.Format(
                    CultureInfo.InvariantCulture, "{0} {1} sospetto {2:0.00} vede {3:0.00} a {4:0.0}", g.name, g.Stato, g.Sospetto,
                    g.UltimaVisibilita, InPianta(lucio.transform.position, g.transform.position)))), lucio.Sconfitte, lucio.SaluteAttuale,
                lucio.ATerra, interazioni, lucio.InAcqua, lucio.InTuffo, gestore.Avanzamento.SecondiObiettivo);
        }

        static bool Fine(string prova, float t, GestoreMissione gestore, out bool ok, out string messaggio)
        {
            ok = false;
            messaggio = "";
            var durata = Programmi[prova].Durata;
            if (prova == Bando || prova == PrimaOra)
            {
                // Il bando non si chiude alla vittoria: la riga "Oggi puoi vedere ..." arriva dopo la battuta del conto.
                var rigaVista = prova != Bando || rigaOggiVista;
                ok = gestore.Stato == StatoMissione.Riuscita && rigaVista &&
                     (prova != PrimaOra || PrimaOraFotoCompleta());
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, ultimo obiettivo \"{gestore.TestoObiettivo}\"" +
                            (prova == Bando ? $", {RiepilogoRigaOggi()}" : prova == PrimaOra ? $", {PrimaOraRiepilogo()}" : "");
                if (gestore.Stato == StatoMissione.Fallita) return true;
                return gestore.Stato == StatoMissione.Riuscita && rigaVista || t >= durata;
            }
            if (prova == Avvistato)
            {
                ok = s.Riprovato && s.IndiceRiprova == IndiceSegui && s.StatoRiprova == StatoMissione.InCorso &&
                     s.Motivo is CondizioneFallimento.Avvistato or CondizioneFallimento.Allarme;
                messaggio = $"fallita per {s.Motivo} a t {s.TempoFallimento:0.00}, Riprova a indice {s.IndiceRiprova} " +
                            $"({s.StatoRiprova}), ora {gestore.Stato}/{gestore.Motivo}";
                return s.Riprovato && t - s.TempoRiprova >= TempoDellaVerifica || t >= durata;
            }
            if (prova == Perso)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.BersaglioPerso;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, ser Anselmo arrivato {anselmo?.Arrivato ?? false}";
                return gestore.Stato == StatoMissione.Fallita || t >= durata;
            }
            if (prova == Fuga)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && s.InCacciaAllInizio > 0 && s.AllarmeAllInizio && s.CompletatoAlLuogo;
                messaggio = $"missione {gestore.Stato}, guardie in caccia all'inizio {s.InCacciaAllInizio}, allarme {s.AllarmeAllInizio}, " +
                            $"completato ai tetti {s.CompletatoAlLuogo}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == SottotitoliSpenti)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && !s.BandoMostrato && s.ScelteMostrate;
                messaggio = $"missione {gestore.Stato}, bando mostrato {s.BandoMostrato}, scelte mostrate {s.ScelteMostrate}";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == FugaFurtiva)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && !s.AllarmeMai;
                messaggio = $"missione {gestore.Stato}, allarme mai {s.AllarmeMai}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == FugaTempo)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.TempoScaduto;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == FugaRumorosa)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && s.AllarmeRumoroso;
                messaggio = $"missione {gestore.Stato}, allarme {s.AllarmeRumoroso}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == FugaTuffo)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && s.TuffoFatto && s.Nuotato;
                messaggio = $"missione {gestore.Stato}, tuffo {s.TuffoFatto}, nuoto {s.Nuotato}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == Passaggio)
            {
                var salvato = s.SalvataggioOk;
                ok = s.FaseDue && s.IdRipreso == IdFuga && Mathf.Abs(s.OraRipresa - 23f) <= 0.1f && salvato;
                messaggio = $"dopo il passaggio id {s.IdRipreso}, ora {s.OraRipresa:0.0}, salvataggio {salvato} ({s.Salvataggio})";
                return s.FaseDue || t >= durata;
            }
            if (prova == FugaFoto)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && s.FotoStrada && s.FotoCortile && s.FotoStudio &&
                     s.FotoOrdine && s.FotoCanale && s.FotoVasche;
                messaggio = $"missione {gestore.Stato}, foto strada {s.FotoStrada}, cortile {s.FotoCortile}, studio {s.FotoStudio}, " +
                            $"ordine {s.FotoOrdine}, canale {s.FotoCanale}, vasche {s.FotoVasche}";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == PapaFurtiva)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && !s.AllarmePapa && s.SassoferriUcciso;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, allarme {s.AllarmePapa}, " +
                            $"Sassoferri colpito {s.SassoferriUcciso}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == PapaCorteo)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.CorteoDisturbato;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == PapaRumorosa)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && s.AllarmePapa && s.SassoferriUcciso;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, allarme {s.AllarmePapa}, " +
                            $"Sassoferri colpito {s.SassoferriUcciso}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == PapaPerso)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.BersaglioPerso;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == PapaFoto)
            {
                ok = s.FotoPortaPapa && s.FotoAccoglienzaPapa && s.FotoCorteoPapa && s.FotoDallAltoPapa && s.FotoVicoloPapa;
                messaggio = $"missione {gestore.Stato}, foto porta {s.FotoPortaPapa}, accoglienza {s.FotoAccoglienzaPapa}, " +
                            $"corteo {s.FotoCorteoPapa}, dall'alto {s.FotoDallAltoPapa}, vicolo {s.FotoVicoloPapa}";
                return ok || t >= durata;
            }
            if (prova == AsinelliFurtiva)
            {
                var gherardoCade = s.GherardoUcciso || gherardo != null && !gherardo.Vivo;
                ok = gestore.Stato == StatoMissione.Riuscita && !s.AllarmeAsinelli && s.LanterneSpente && gherardoCade;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, allarme {s.AllarmeAsinelli}, " +
                            $"lanterne spente {s.LanterneSpente}, Gherardo {gherardoCade}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == AsinelliRumorosa)
            {
                var gherardoCade = s.GherardoUcciso || gherardo != null && !gherardo.Vivo;
                ok = gestore.Stato == StatoMissione.Riuscita && s.SalitaAsinelli && gherardoCade;
                messaggio = $"missione {gestore.Stato}, salita {s.SalitaAsinelli}, Gherardo {gherardoCade}, " +
                            $"allarme {s.AllarmeAsinelli}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == AsinelliPerso)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.LucioSconfitto;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == AsinelliFoto)
            {
                ok = s.FotoCortileAsinelli && s.FotoNerinaAsinelli && s.FotoBaseAsinelli && s.FotoSalitaAsinelli &&
                     s.FotoCimaAsinelli && s.FotoDallAltoAsinelli;
                messaggio = $"foto cortile {s.FotoCortileAsinelli}, Nerina {s.FotoNerinaAsinelli}, base {s.FotoBaseAsinelli}, " +
                            $"salita {s.FotoSalitaAsinelli}, cima {s.FotoCimaAsinelli}, dall'alto {s.FotoDallAltoAsinelli}";
                return ok || t >= durata;
            }
            if (EUnaGuasto(prova) || EUnaPassaggioGuasto(prova)) return FineGuasto(prova, t, gestore, out ok, out messaggio);
            if (EUnaTorrani(prova) || EUnSalvataggioTorrani(prova) || EUnPassaggioTorrani(prova))
                return FineTorrani(prova, t, gestore, out ok, out messaggio);
            if (EUnaRitorno(prova) || EUnPassaggioRitorno(prova))
                return FineRitorno(prova, t, gestore, out ok, out messaggio);
            if (EUnaEpilogo(prova)) return FineEpilogo(prova, t, gestore, out ok, out messaggio);
            ok = s.SalvataggioOk && s.SalvataggioLetto && s.IndiceRipreso == IndiceSegui && s.StatoRipreso == StatoMissione.InCorso;
            messaggio = $"salvataggio {s.Salvataggio}; dopo il rientro indice {s.IndiceRipreso} stato {s.StatoRipreso} " +
                        $"obiettivo \"{s.TestoRipreso}\"";
            return s.FaseDue && t >= 1f || t >= durata;
        }

        static string MessaggioHud() => TestoHud("missione-messaggio", "-");

        static string TestoHud(string nome, string predefinito)
        {
            var hud = Object.FindAnyObjectByType<HudLucio>();
            var radice = hud != null ? hud.GetComponent<UIDocument>()?.rootVisualElement : null;
            var etichetta = radice != null ? radice.Q<Label>(nome) : null;
            return etichetta != null ? etichetta.text : predefinito;
        }

        static bool CacciaInCorso()
        {
            var caccia = Object.FindAnyObjectByType<GestoreCaccia>();
            return caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso;
        }

        /// <summary>Il raggio del luogo di fuga, dai dati della missione (non un numero copiato qui).</summary>
        static float RaggioFuggi(GestoreMissione gestore)
        {
            var obiettivi = gestore.Avanzamento.Missione.Obiettivi;
            return obiettivi != null && IndiceFuggi < obiettivi.Count ? obiettivi[IndiceFuggi].Raggio : 0f;
        }

        static LuogoMissione Luogo(string id) =>
            Object.FindObjectsByType<LuogoMissione>(FindObjectsSortMode.None).FirstOrDefault(l => l.Id == id);

        /// <summary>Il luogo con quell'id più vicino a un punto: "nerina" esiste in due missioni della stessa scena.</summary>
        static LuogoMissione LuogoPiuVicino(string id, Vector3 punto) =>
            Object.FindObjectsByType<LuogoMissione>(FindObjectsSortMode.None).Where(l => l.Id == id)
                .OrderBy(l => InPianta(l.Posizione, punto)).FirstOrDefault();

        static PersonaggioMissione Personaggio(string id) =>
            Object.FindObjectsByType<PersonaggioMissione>(FindObjectsSortMode.None).FirstOrDefault(p => p.Id == id);

        static float InPianta(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        static void Porta(ControlloreLucio lucio, Vector3 piedi, float imbardata = 0f) =>
            lucio.PortaA(new Vector3(piedi.x, piedi.y, piedi.z), imbardata);

        static float Imbardata(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;

        static void ConcludiFase(string messaggio, bool ok)
        {
            righe.Add($"fase 1 finita {(ok ? "ok" : "no")}: {messaggio}; ora esco dal Play e ci rientro");
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            righe.Clear();
            EditorApplication.update -= Aggiorna;
            // Se il dominio non si ricarica, Aggiorna resta staccato e il rientro non parte mai: si riaggancia qui.
            EditorApplication.playModeStateChanged -= SuUscitaPlay;
            EditorApplication.playModeStateChanged += SuUscitaPlay;
            EditorApplication.isPlaying = false;
        }

        /// <summary>Usciti dal Play per la seconda fase, si rientra subito anche senza ricarica del dominio.</summary>
        static void SuUscitaPlay(PlayModeStateChange stato)
        {
            if (stato != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= SuUscitaPlay;
            SessionState.SetBool(ChiaveRiavviato, true);
            EditorApplication.update -= Aggiorna;
            EditorApplication.update += Aggiorna;
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        /// <summary>Una prova non può restare appesa: oltre il tempo massimo si chiude con ESITO no ed esce.</summary>
        static void ConcludiErrore(string messaggio)
        {
            InputSystem.onBeforeUpdate -= PremiTasti;
            EditorApplication.playModeStateChanged -= SuUscitaPlay;
            righe.Add($"ESITO no: {messaggio}");
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            righe.Clear();
            ProvaGuardie.ChiudiHudProva();
            EditorApplication.update -= Aggiorna;
            SessionState.EraseString(ChiaveProva);
            SessionState.EraseInt(ChiaveFase);
            SessionState.EraseBool(ChiaveRiavviato);
            SessionState.SetBool(ChiaveFine, true);
            SessionState.SetInt(ChiaveEsito, 1);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(1);
        }

        static void Concludi(bool ok, string messaggio)
        {
            InputSystem.onBeforeUpdate -= PremiTasti;
            righe.Add($"ESITO {(ok ? "ok" : "no")}: {messaggio}");
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            righe.Clear();
            ProvaGuardie.ChiudiHudProva();
            EditorApplication.update -= Aggiorna;
            SessionState.EraseString(ChiaveProva);
            SessionState.EraseInt(ChiaveFase);
            SessionState.EraseBool(ChiaveRiavviato);
            SessionState.EraseBool(ChiaveSalvataggioOk);
            SessionState.EraseString(ChiaveSalvataggioLetto);
            SessionState.SetBool(ChiaveFine, true);
            SessionState.SetInt(ChiaveEsito, ok ? 0 : 1);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// Manda avanti i dialoghi come farebbe un giocatore: E salta le battute senza scelte (una ogni <see cref="PassoTraBattute"/>
        /// secondi, così restano leggibili) e 1 sceglie. All'obiettivo Parla preme E sulla figura finché il dialogo non parte.
        /// </summary>
        static void GuidaDialogo(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (!regista.InCorso)
            {
                if (gestore.IndiceObiettivo == IndiceParlaNerina && t >= s.ProssimoSalto)
                {
                    s.ProssimoSalto = t + PassoTraBattute;
                    premiE = true;
                }
                return;
            }
            var corrente = regista.Corrente;
            if (!corrente.HasValue) return;
            var ascolta = gestore.IndiceObiettivo == IndiceAscolta;
            if (fotoDialoghi)
            {
                if (ascolta && s.InizioDialogoBando < 0f) s.InizioDialogoBando = t;
                if (ascolta && !s.FotoBando && t - s.InizioDialogoBando >= PassoFotografia)
                {
                    s.FotoBando = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva("dialogo-bando", 1));
                }
                var scelte = corrente.Value.Scelte.Count > 0;
                if (scelte && s.InizioScelte < 0f) s.InizioScelte = t;
                if (scelte && !s.FotoScelte && t - s.InizioScelte >= PassoFotografia)
                {
                    s.FotoScelte = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva("dialogo-nerina-scelte", 1));
                }
            }
            if (corrente.Value.Scelte.Count > 0) premiUno = true;
            else if (t >= s.ProssimoSalto)
            {
                s.ProssimoSalto = t + PassoTraBattute;
                premiE = true;
            }
        }

        /// <summary>
        /// I tasti entrano nell'aggiornamento dell'Input System del gioco: quelli accodati dall'aggiornamento dell'Editor
        /// finiscono nei buffer dell'Editor e il gioco non li vede (la stessa trappola di ProvaBologna).
        /// </summary>
        static void PreparaTastiera()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            tastiera = InputSystem.AddDevice<Keyboard>("Tastiera di prova");
            InputSystem.onBeforeUpdate += PremiTasti;
        }

        static void PremiTasti()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || tastiera == null) return;
            var tasti = new List<Key>();
            if (premiE)
            {
                tasti.Add(Key.E);
                premiE = false;
            }
            if (premiUno)
            {
                tasti.Add(Key.Digit1);
                premiUno = false;
            }
            if (premiDue)
            {
                tasti.Add(Key.Digit2);
                premiDue = false;
            }
            if (premiSalto)
            {
                tasti.Add(Key.Space);
                premiSalto = false;
            }
            if (premiAvanti) tasti.Add(Key.W);
            if (premiAttacco)
            {
                tasti.Add(Key.F);
                premiAttacco = false;
            }
            if (premiParata)
            {
                tasti.Add(Key.R);
                premiParata = false;
            }
            if (premiAccovacciata)
            {
                tasti.Add(Key.C);
                premiAccovacciata = false;
            }
            InputSystem.QueueStateEvent(tastiera, new KeyboardState(tasti.ToArray()));
        }

        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00})", v.x, v.y, v.z);
    }
}
