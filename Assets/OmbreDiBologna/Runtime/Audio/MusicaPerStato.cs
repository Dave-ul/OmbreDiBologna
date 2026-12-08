namespace OmbreDiBologna
{
    /// <summary>I brani del gioco: esplorazione di giorno e di notte, la caccia, il menu.</summary>
    public enum BranoMusica { Nessuno, Menu, EsplorazioneGiorno, EsplorazioneNotte, Caccia }

    /// <summary>
    /// La musica secondo il momento: tranquilla di giorno (Tmeiskin) e di notte (Pavana), la caccia (Saltarello) in allerta
    /// e in caccia, il menu (El Grillo). Il brano cambia solo dopo che il nuovo stato è durato
    /// <see cref="ConfigAudio.IsteresiMusica"/>: così una guardia che sospetta e si calma non fa saltellare la musica.
    /// </summary>
    public sealed class MusicaPerStato
    {
        readonly ConfigAudio config;
        BranoMusica candidato;
        float tempoCandidato;

        public MusicaPerStato(ConfigAudio config, StatoGuardia stato, bool notte)
        {
            this.config = config;
            Brano = Scegli(stato, notte);
            candidato = Brano;
        }

        /// <summary>Il brano che sta suonando.</summary>
        public BranoMusica Brano { get; private set; }
        /// <summary>Il brano che suonerà se lo stato dura ancora.</summary>
        public BranoMusica Candidato => candidato;

        /// <summary>Fa passare <paramref name="dt"/> secondi con lo stato dato; restituisce il brano che deve suonare.</summary>
        public BranoMusica Aggiorna(StatoGuardia stato, bool notte, float dt)
        {
            var voluto = Scegli(stato, notte);
            if (voluto != candidato)
            {
                candidato = voluto;
                tempoCandidato = 0f;
            }
            if (candidato == Brano) return Brano;
            tempoCandidato += dt;
            if (tempoCandidato < config.IsteresiMusica) return Brano;
            Brano = candidato;
            return Brano;
        }

        /// <summary>Il brano per lo stato peggiore delle guardie e per il giorno o la notte, senza isteresi.</summary>
        public static BranoMusica Scegli(StatoGuardia stato, bool notte)
        {
            if (stato is StatoGuardia.InAllerta or StatoGuardia.InCaccia) return BranoMusica.Caccia;
            return notte ? BranoMusica.EsplorazioneNotte : BranoMusica.EsplorazioneGiorno;
        }
    }
}
