using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le missioni scritte a mano, in memoria: il passo B le salva in asset e le lega alla scena. Gli identificativi dei luoghi sono
    /// stringhe chiare, gli stessi che userà il builder.
    /// </summary>
    public static class MissioniDelGioco
    {
        public const string PiazzaMaggiore = "piazza-maggiore";
        public const string BandiPiazzaMaggiore = "bandi-piazza-maggiore";
        public const string SerAnselmo = "ser-anselmo-guarnaschi";
        public const string TettiTintori = "tetti-dei-tintori";
        public const string Nerina = "nerina";
        /// <summary>I dialoghi in Dati/Dialoghi: il bando letto in piazza e la lezione di Nerina sui tetti.</summary>
        public const string DialogoBando = "bando";
        public const string DialogoNerina = "nerina";

        /// <summary>
        /// Missione 1 di Docs/design.md: ottobre 1506, giorno, Piazza Maggiore. Lucio va a vedere la bolla e la taglia affisse, ascolta
        /// chi le affigge e chi prende i nomi (ser Anselmo Guarnaschi), lo segue senza farsi vedere e fugge sui tetti dei tintori,
        /// dove lo aspetta Nerina.
        /// </summary>
        public static Missione IlBando()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = "il-bando";
            missione.Titolo = "Il bando";
            missione.Anno = "1506";
            missione.Data = "20 ottobre 1506";
            missione.Ora = "giorno";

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
    }
}
