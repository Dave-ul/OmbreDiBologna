using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le missioni scritte a mano, in memoria: il passo B le salva in asset e le lega alla scena. Gli identificativi dei luoghi sono
    /// stringhe chiare, gli stessi che userà il builder. <see cref="Ordine"/>, <see cref="PerId"/> e <see cref="Successiva"/> sono
    /// l'unico punto da cui si sceglie la missione all'avvio e si passa alla successiva.
    /// </summary>
    public static partial class MissioniDelGioco
    {
        public const string IdIlBando = "il-bando";
        public const string IdLaNotteDellaFuga = "la-notte-della-fuga";
        public const string IdLIngressoDelPapa = "l-ingresso-del-papa";
        public const string IdIlLumeDellAsinelli = "il-lume-dell-asinelli";
        public const string IdIlGuasto = "il-guasto";
        public const string IdIlBancoDiTorrani = "il-banco-di-torrani";
        public const string IdIlRitornoRocca = "il-ritorno-rocca";
        public const string IdIlRitornoStatua = "il-ritorno-statua";

        public const string PiazzaMaggiore = "piazza-maggiore";
        public const string BandiPiazzaMaggiore = "bandi-piazza-maggiore";
        public const string SerAnselmo = "ser-anselmo-guarnaschi";
        public const string TettiTintori = "tetti-dei-tintori";
        public const string Nerina = "nerina";

        /// <summary>Luoghi e persone della missione 2 "La notte della fuga" (1 novembre 1506, palazzo Bentivoglio).</summary>
        public const string CortileBentivoglio = "cortile-bentivoglio";
        public const string Ermes = "ermes";
        public const string StudioBentivoglio = "studio-bentivoglio";
        public const string RegistroDebiti = "registro-debiti";
        public const string CanaleMoline = "canale-moline";
        public const string VascheTintori = "vasche-tintori";

        /// <summary>Metri in pianta dal papa: più vicino di così un allarme disturba il corteo.</summary>
        public const float RaggioCorteo = 25f;

        /// <summary>Luoghi e persone della missione 3 "L'ingresso del papa" (11 novembre 1506, da Porta Maggiore alla piazza).</summary>
        public const string FollaAllaPorta = "folla-alla-porta-maggiore";
        public const string Sassoferri = "messer-raimondo-sassoferri";
        public const string VicoloDellaFuga = "vicolo-della-fuga";
        /// <summary>Il papa in mezzo al corteo: non è un bersaglio, ma le guardie che inseguono si misurano da lui.</summary>
        public const string Papa = "papa";

        /// <summary>Luoghi e persone della missione 4 "Il lume dell'Asinelli" (inverno 1506-1507, notte, Due Torri).</summary>
        public const string CortileSanPetronio = "cortile-san-petronio";
        public const string Michelangelo = "michelangelo";
        public const string BaseAsinelli = "base-asinelli";
        public const string RocchettaAsinelli = "rocchetta-asinelli";
        public const string ScalaAsinelli = "scala-asinelli";
        public const string CimaAsinelli = "cima-asinelli";
        public const string Gherardo = "mastro-gherardo";
        public const string PuntoDiFugaAsinelli = "punto-di-fuga-asinelli";

        /// <summary>Luoghi e persone della missione 5 "Il Guasto" (5 maggio 1507, sera, Strada San Donato).</summary>
        public const string FollaSanDonato = "folla-san-donato";
        public const string Marescotti = "ercole-marescotti";
        public const string UscitaTetti = "uscita-sui-tetti";
        public const string PuntoFugaGuasto = "punto-di-fuga-guasto";
        public const string Reliquiario = "reliquiario-della-cappella";
        public const string ServaPalazzo = "serva-del-palazzo";
        public const string CarteStudio = "carte-dello-studio";

        /// <summary>Secondi del crollo finale: lo stesso tempo dell'obiettivo del salvataggio (ConfigGuasto.CrolloFinale).</summary>
        public const float SecondiDelCrollo = 150f;

        /// <summary>Luoghi e persone della missione 6 "Il banco di Torrani" (15 giugno 1510, Mercato di Mezzo e piazza).</summary>
        public const string Bice = "bice";
        public const string CantoDiBice = "canto-di-bice";
        public const string MercatoDiMezzo = "mercato-di-mezzo";
        public const string LettereTorrani = "lettere-torrani";
        public const string Torrani = "messer-ludovico-torrani";

        /// <summary>Luoghi e persone della missione 7, parte A "Il ritorno: la rocca" (27 maggio 1511, rocca di Galliera).</summary>
        public const string FollaAllaRocca = "folla-alla-rocca";
        public const string CapopopoloRocca = "capopopolo-della-rocca";
        public const string Ferracane = "ferracane";
        public const string PuntoFugaRocca = "punto-di-fuga-rocca";

        /// <summary>Luoghi e persone della missione 7, parte B "Il ritorno: la statua" (30 dicembre 1511, San Petronio).</summary>
        public const string PiazzaPiena = "piazza-piena";
        public const string CadutaDellaStatua = "caduta-della-statua";
        public const string CimaDeiPonteggi = "cima-dei-ponteggi";
        /// <summary>Torrani sui ponteggi: l'id chiesto dal prompt per la seconda parte, diverso da quello del suo banco.</summary>
        public const string TorraniDeiPonteggi = "torrani";
        public const string PuntoFugaStatua = "punto-di-fuga-statua";

        /// <summary>I dialoghi in Dati/Dialoghi, col nome del file.</summary>
        public const string DialogoBando = "bando";
        public const string DialogoNerina = "nerina";
        public const string DialogoCongedo = "congedo";
        public const string DialogoRegistro = "registro";
        public const string DialogoTuffo = "tuffo";
        public const string DialogoAccoglienza = "accoglienza";
        public const string DialogoNerinaPapa = "nerina-papa";
        public const string DialogoMichelangelo = "michelangelo";
        public const string DialogoAttrezzi = "nerina-attrezzi";
        public const string DialogoAsinelli = "nerina-asinelli";
        public const string DialogoMarescotti = "marescotti";
        public const string DialogoNerinaGuasto = "nerina-guasto";
        public const string DialogoBiceLettere = "bice-lettere";
        public const string DialogoBiceCanto = "bice-canto";
        public const string DialogoNerinaTorrani = "nerina-torrani";
        public const string DialogoRitornoRocca = "ritorno-rocca";
        public const string DialogoNerinaRitornoRocca = "nerina-ritorno-rocca";
        public const string DialogoCadutaStatua = "caduta-statua";
        public const string DialogoNerinaRitornoStatua = "nerina-ritorno-statua";

        /// <summary>L'ordine di gioco delle missioni: la successiva di ciascuna è quella dopo, null per l'ultima.</summary>
        public static readonly IReadOnlyList<string> Ordine = new[]
        {
            IdIlBando, IdLaNotteDellaFuga, IdLIngressoDelPapa, IdIlLumeDellAsinelli, IdIlGuasto, IdIlBancoDiTorrani,
            IdIlRitornoRocca, IdIlRitornoStatua, IdEpilogo,
        };

        /// <summary>L'indice della missione in <see cref="Ordine"/>; -1 se l'id non è nell'elenco.</summary>
        public static int IndiceDi(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return -1;
            for (var i = 0; i < Ordine.Count; i++)
                if (string.Equals(Ordine[i], id.Trim(), StringComparison.Ordinal)) return i;
            return -1;
        }

        /// <summary>
        /// Vero dalla quarta missione in poi: è lì che Nerina dà a Lucio gli attrezzi, quindi solo da lì i suggerimenti ne
        /// parlano (prima, solo con una guardia in caccia e la scorta non vuota).
        /// </summary>
        public static bool DaMissioneConAttrezzi(string id) =>
            IndiceDi(id) >= IndiceDi(IdIlLumeDellAsinelli);

        /// <summary>La missione con quell'id, nuova e in memoria; null se l'id non è nell'elenco.</summary>
        public static Missione PerId(string id) => id switch
        {
            IdIlBando => IlBando(),
            IdLaNotteDellaFuga => LaNotteDellaFuga(),
            IdLIngressoDelPapa => LIngressoDelPapa(),
            IdIlLumeDellAsinelli => IlLumeDellAsinelli(),
            IdIlGuasto => IlGuasto(),
            IdIlBancoDiTorrani => IlBancoDiTorrani(),
            IdIlRitornoRocca => IlRitornoRocca(),
            IdIlRitornoStatua => IlRitornoStatua(),
            IdEpilogo => Epilogo(),
            _ => null,
        };

        /// <summary>L'id della missione dopo quella data; null se è l'ultima o se l'id non è nell'elenco.</summary>
        public static string Successiva(string id)
        {
            for (var i = 0; i < Ordine.Count; i++)
                if (string.Equals(Ordine[i], id, StringComparison.Ordinal))
                    return i + 1 < Ordine.Count ? Ordine[i + 1] : null;
            return null;
        }

        /// <summary>
        /// Missione 1 di Docs/design.md: ottobre 1506, giorno, Piazza Maggiore. Lucio va a vedere la bolla e la taglia affisse, ascolta
        /// chi le affigge e chi prende i nomi (ser Anselmo Guarnaschi), lo segue senza farsi vedere e fugge sui tetti dei tintori,
        /// dove lo aspetta Nerina.
        /// </summary>
        public static Missione IlBando()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdIlBando;
            missione.Titolo = "Il bando";
            missione.Anno = "1506";
            missione.Data = "20 ottobre 1506";
            missione.Giorno = new DataStorica(1506, 10, 20);
            missione.Ora = "giorno";
            missione.OraDelGiorno = 10f;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            var raggiungi = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi i bandi affissi sotto i portici di Piazza Maggiore",
                IdBersaglio = BandiPiazzaMaggiore,
                Raggio = 6f,
            };
            raggiungi.Fallimenti.Add(CondizioneFallimento.Allarme);
            missione.Obiettivi.Add(raggiungi);

            var ascolta = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Ascolta chi affigge i bandi e chi prende i nomi",
                IdBersaglio = BandiPiazzaMaggiore,
                Raggio = 5f,
                IdDialogo = DialogoBando,
            };
            ascolta.Fallimenti.Add(CondizioneFallimento.Allarme);
            missione.Obiettivi.Add(ascolta);

            var segui = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Segui,
                Descrizione = "Segui ser Anselmo Guarnaschi senza farti vedere",
                IdBersaglio = SerAnselmo,
                Raggio = 20f,
            };
            segui.Fallimenti.Add(CondizioneFallimento.Avvistato);
            segui.Fallimenti.Add(CondizioneFallimento.BersaglioUcciso);
            segui.Fallimenti.Add(CondizioneFallimento.Allarme);
            missione.Obiettivi.Add(segui);

            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi sui tetti fino ai tetti dei tintori",
                IdBersaglio = TettiTintori,
                Raggio = 8f,
            });
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi Nerina",
                IdBersaglio = Nerina,
                Raggio = 2.5f,
            });
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina",
                IdBersaglio = Nerina,
                IdDialogo = DialogoNerina,
            });
            return missione;
        }

        /// <summary>
        /// Missione 2 di Docs/design.md: 1 novembre 1506, notte, palazzo Bentivoglio in Strada San Donato.
        /// Lucio resta quando la famiglia parte per la Lombardia; ruba il registro dei debiti e fugge al Canale delle Moline.
        /// </summary>
        public static Missione LaNotteDellaFuga()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdLaNotteDellaFuga;
            missione.Titolo = "La notte della fuga";
            missione.Anno = "1506";
            missione.Data = "1 novembre 1506";
            missione.Giorno = new DataStorica(1506, 11, 1);
            missione.Ora = "notte";
            missione.OraDelGiorno = 23f;
            // La fuga notturna può restare silenziosa: la caccia parte solo se una guardia lo vede.
            missione.InseguimentoAlFuggi = false;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. Il cortile del palazzo: nessuna fretta.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi il cortile del palazzo Bentivoglio",
                IdBersaglio = CortileBentivoglio,
                Raggio = 15f,
            });

            // 2. Il congedo da Ermes alle scuderie.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Ermes alle scuderie",
                IdBersaglio = Ermes,
                Raggio = 3f,
                IdDialogo = DialogoCongedo,
            });

            // 3. Il registro dei debiti: gli uomini dell'Ordine arrivano allo studio, quindi il tempo è contato.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ruba,
                Descrizione = "Ruba il registro dei debiti dello studio",
                IdBersaglio = RegistroDebiti,
                TempoLimite = 90f,
            });

            // 4. Leggere il registro.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Leggi il registro dei debiti",
                IdBersaglio = RegistroDebiti,
                Raggio = 5f,
                IdDialogo = DialogoRegistro,
            });

            // 5. La fuga verso il Canale delle Moline.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi verso il Canale delle Moline",
                IdBersaglio = CanaleMoline,
                Raggio = 25f,
            });

            // 6. Il tuffo e il nuoto fino alle vasche dei tintori.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Tuffati e nuota fino alle vasche dei tintori",
                IdBersaglio = VascheTintori,
                Raggio = 8f,
            });

            // 7. Nerina aspetta alle vasche: la lezione del tuffo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina alle vasche",
                IdBersaglio = Nerina,
                Raggio = 2.5f,
                IdDialogo = DialogoTuffo,
            });
            return missione;
        }

        /// <summary>
        /// Missione 3 di Docs/design.md: 11 novembre 1506, mattina, da Porta Maggiore a Piazza Maggiore. Settantamila persone in
        /// strada e il papa che entra: tra chi lo accoglie c'è messer Raimondo Sassoferri, il primo dei traditori del registro.
        /// Lucio lo segue nella folla e lo elimina senza disturbare il corteo, poi fugge per un vicolo dove l'aspetta Nerina.
        /// </summary>
        public static Missione LIngressoDelPapa()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdLIngressoDelPapa;
            missione.Titolo = "L'ingresso del papa";
            missione.Anno = "1506";
            missione.Data = "11 novembre 1506";
            missione.Giorno = new DataStorica(1506, 11, 11);
            missione.Ora = "mattina";
            missione.OraDelGiorno = 10f;
            // Chi si è mescolato alla folla non si porta dietro tutta la città: la caccia parte solo se lo vedono.
            missione.InseguimentoAlFuggi = false;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. La folla ammassata davanti alla porta.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi la folla davanti a Porta Maggiore",
                IdBersaglio = FollaAllaPorta,
                Raggio = 10f,
            });

            // 2. L'accoglienza alla porta: dalle voci Lucio capisce chi ha davanti.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Ascolta l'accoglienza di messer Sassoferri alla porta",
                IdBersaglio = Sassoferri,
                Raggio = 10f,
                IdDialogo = DialogoAccoglienza,
            });

            // 3. Il pedinamento lungo Strada Maggiore, dentro il corteo.
            var segui = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Segui,
                Descrizione = "Segui messer Sassoferri lungo Strada Maggiore",
                IdBersaglio = Sassoferri,
                Raggio = 28f,
                RaggioCorteo = RaggioCorteo,
            };
            segui.Fallimenti.Add(CondizioneFallimento.CorteoDisturbato);
            missione.Obiettivi.Add(segui);

            // 4. L'eliminazione: vale vicino o lontano dal papa, purché il corteo non se ne accorga.
            var elimina = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Elimina,
                Descrizione = "Elimina messer Sassoferri senza disturbare il corteo",
                IdBersaglio = Sassoferri,
                RaggioCorteo = RaggioCorteo,
            };
            elimina.Fallimenti.Add(CondizioneFallimento.CorteoDisturbato);
            missione.Obiettivi.Add(elimina);

            // 5. La fuga per il vicolo laterale, lontano dagli occhi del corteo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi nel vicolo laterale",
                IdBersaglio = VicoloDellaFuga,
                Raggio = 10f,
            });

            // 6. Nerina aspetta in fondo al vicolo: la lezione della folla e dei nascondigli.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina",
                IdBersaglio = Nerina,
                Raggio = 2.5f,
                IdDialogo = DialogoNerinaPapa,
            });
            return missione;
        }

        /// <summary>
        /// Missione 4 di Docs/design.md: inverno 1506-1507, notte, Due Torri. Nel cortile dietro San Petronio Michelangelo
        /// lavora alla statua del papa e si ascolta senza toccarlo; Nerina insegna gli attrezzi alle Due Torri; Lucio sale
        /// in cima all'Asinelli dai tetti con il rampino o dalla scala interna, spegnendo le lanterne di ronda, ed elimina
        /// mastro Gherardo; poi fugge e chiude con Nerina.
        /// </summary>
        public static Missione IlLumeDellAsinelli()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdIlLumeDellAsinelli;
            missione.Titolo = "Il lume dell'Asinelli";
            missione.Anno = "1507";
            missione.Data = "7 gennaio 1507";
            missione.Giorno = new DataStorica(1507, 1, 7);
            missione.Ora = "notte";
            missione.OraDelGiorno = 22f;
            // Nella notte la discesa dai tetti resta silenziosa: la caccia parte solo se una guardia lo vede.
            missione.InseguimentoAlFuggi = false;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. Il cortile dietro San Petronio, dove lavora la bottega di Michelangelo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi il cortile dietro San Petronio",
                IdBersaglio = CortileSanPetronio,
                Raggio = 5f,
            });

            // 2. Michelangelo si vede e si ascolta, non si tocca: è un ascolto, mai un bersaglio.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Ascolta Michelangelo che lavora alla statua del papa",
                IdBersaglio = Michelangelo,
                Raggio = 6f,
                IdDialogo = DialogoMichelangelo,
            });

            // 3. Nerina aspetta alle Due Torri, dal lato lontano dalla Garisenda.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi Nerina alle Due Torri",
                IdBersaglio = Nerina,
                Raggio = 4f,
            });

            // 4. La lezione degli attrezzi: coltelli, fumo e rampino, e le due vie per salire.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina: la lezione degli attrezzi",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = DialogoAttrezzi,
            });

            // 5. La salita: via furtiva sui tetti col rampino, o via rumorosa per la scala interna tra le guardie.
            var salita = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Sali in cima all'Asinelli, dai tetti o dalla scala interna",
                IdBersaglio = CimaAsinelli,
                Raggio = 3f,
            };
            // La via rumorosa è lecita: si combatte, la città va in allarme, Gherardo cade con le armi vere.
            // La via furtiva resta possibile ma la prova la controlla da sé (senza allarme).
            missione.Obiettivi.Add(salita);

            // 6. Mastro Gherardo manda i segnali con le lanterne fuori dalle mura.
            var elimina = new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Elimina,
                Descrizione = "Elimina mastro Gherardo, che segnala con le lanterne dalla cima",
                IdBersaglio = Gherardo,
            };
            missione.Obiettivi.Add(elimina);

            // 7. La fuga giù dalla torre, fino al punto dove Nerina aspetta.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi dalla cima fino al punto di fuga",
                IdBersaglio = PuntoDiFugaAsinelli,
                Raggio = 8f,
            });

            // 8. Nerina chiude la missione.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina dopo la discesa",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = DialogoAsinelli,
            });
            return missione;
        }

        /// <summary>
        /// Missione 5 di Docs/design.md: 5 maggio 1507, sera, Strada San Donato. Il ritorno dei fratelli è fallito a
        /// Casalecchio e non si può cambiare: Ercole Marescotti guida la folla contro il palazzo Bentivoglio mentre gli
        /// uomini di Ferracane portano via quello che resta. Lucio salva cappella, serva o carte mentre il palazzo crolla a
        /// tratti, Fugge sui tetti con la notorietà al massimo e chiude con Nerina.
        /// </summary>
        public static Missione IlGuasto()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdIlGuasto;
            missione.Titolo = "Il Guasto";
            missione.Anno = "1507";
            missione.Data = "5 maggio 1507";
            missione.Giorno = new DataStorica(1507, 5, 5);
            missione.Ora = "sera";
            missione.OraDelGiorno = 18f;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. La folla in Strada San Donato, davanti al palazzo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi la folla in Strada San Donato, davanti al palazzo",
                IdBersaglio = FollaSanDonato,
                Raggio = 10f,
            });

            // 2. L'arringa di Ercole Marescotti: la folla vuole il palazzo, e Lucio non può cambiarlo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Ascolta Ercole Marescotti che arringa la folla",
                IdBersaglio = Marescotti,
                Raggio = 8f,
                IdDialogo = DialogoMarescotti,
            });

            // 3. Il cortile del palazzo, come nella notte della fuga.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi il cortile del palazzo",
                IdBersaglio = CortileBentivoglio,
                Raggio = 15f,
            });

            // 4. Il crollo finale: da qui scatta il tempo per salvarsi sui tetti.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Salva ciò che puoi: raggiungi l'uscita sui tetti",
                IdBersaglio = UscitaTetti,
                Raggio = 6f,
                TempoLimite = SecondiDelCrollo,
            });

            // 5. La fuga sui tetti: la città sa chi è, e la notorietà va al massimo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi sui tetti con la notorietà al massimo",
                IdBersaglio = PuntoFugaGuasto,
                Raggio = 8f,
                NotorietaMassima = true,
            });

            // 6. Nerina aspetta sul tetto della casa accanto: cosa ha salvato Lucio conta.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina di quello che hai salvato",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = DialogoNerinaGuasto,
            });

            // I facoltativi: si possono prendere solo durante il crollo, in qualsiasi ordine, senza far fallire niente.
            missione.Facoltativi.Add(new ObiettivoMissione
            {
                Id = "cappella",
                Tipo = TipoObiettivo.Ruba,
                Descrizione = "Prendi il reliquiario dall'altare della cappella",
                IdBersaglio = Reliquiario,
                DaObiettivo = 3,
                AObiettivo = 3,
            });
            missione.Facoltativi.Add(new ObiettivoMissione
            {
                Id = "serva",
                Tipo = TipoObiettivo.Ruba,
                Descrizione = "Raggiungi la serva e liberala",
                IdBersaglio = ServaPalazzo,
                DaObiettivo = 3,
                AObiettivo = 3,
            });
            missione.Facoltativi.Add(new ObiettivoMissione
            {
                Id = "carte",
                Tipo = TipoObiettivo.Ruba,
                Descrizione = "Prendi le carte dal forziere dello studio",
                IdBersaglio = CarteStudio,
                DaObiettivo = 3,
                AObiettivo = 3,
            });
            return missione;
        }

        /// <summary>
        /// Missione 6 di Docs/design.md: 15 giugno 1510, mattina, Mercato di Mezzo e Piazza Maggiore. Sulla facciata di San
        /// Petronio c'è la statua di Giulio II; Bice spiega le lettere che provano chi ha venduto la città e a quanto. Lucio le
        /// ruba dal banco di Torrani nella folla del mercato, le porta a Bice e ascolta il canto che lo fa dimenticare, poi chiude
        /// con Nerina. Ser Anselmo Guarnaschi, che prende nota di chi compra, è il bersaglio facoltativo dal mercato alla consegna.
        /// </summary>
        public static Missione IlBancoDiTorrani()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdIlBancoDiTorrani;
            missione.Titolo = "Il banco di Torrani";
            missione.Anno = "1510";
            missione.Data = "15 giugno 1510";
            missione.Giorno = new DataStorica(1510, 6, 15);
            missione.Ora = "mattina";
            missione.OraDelGiorno = 10f;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. Bice in piazza, davanti a San Petronio: le lettere provano chi ha venduto la città e a quanto.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Bice davanti a San Petronio",
                IdBersaglio = Bice,
                IdDialogo = DialogoBiceLettere,
            });

            // 2. La folla del Mercato di Mezzo.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi la folla del Mercato di Mezzo",
                IdBersaglio = MercatoDiMezzo,
                Raggio = 8f,
            });

            // 3. Le lettere sul banco di Torrani: tende e distrazioni sono gli strumenti, non gli obiettivi.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ruba,
                Descrizione = "Ruba le lettere dal banco di messer Ludovico Torrani",
                IdBersaglio = LettereTorrani,
            });

            // 4. Il ritorno da Bice, dall'altra parte della piazza: solo con le guardie seminate, se no Bice non conta.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Porta le lettere a Bice",
                IdBersaglio = Bice,
                Raggio = 4f,
                SenzaInseguitori = true,
            });

            // 5. Il canto in piazza: la notorietà cala come pagando un cantastorie, ma Bice non prende soldi.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Ascolta il canto di Bice in piazza",
                IdBersaglio = CantoDiBice,
                Raggio = 6f,
                IdDialogo = DialogoBiceCanto,
                CantoDiBice = true,
            });

            // 6. Nerina aspetta su un tetto vicino alla piazza.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina sul tetto",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = DialogoNerinaTorrani,
            });

            // Il facoltativo: Guarnaschi, scoperto mentre prende nota di chi compra al mercato.
            missione.Facoltativi.Add(new ObiettivoMissione
            {
                Id = "guarnaschi",
                Tipo = TipoObiettivo.Elimina,
                Descrizione = "Elimina ser Anselmo Guarnaschi, che prende nota di chi compra",
                IdBersaglio = SerAnselmo,
                DaObiettivo = 1,
                AObiettivo = 3,
            });
            return missione;
        }
    }
}
