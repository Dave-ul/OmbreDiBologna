namespace OmbreDiBologna
{
    /// <summary>Sassi e manciate di monete che Lucio ha con sé; tra due lanci passa almeno <see cref="ConfigDistrazioni.IntervalloLanci"/>.</summary>
    public sealed class ScortaDistrazioni
    {
        readonly ConfigDistrazioni config;
        float prossimoLancio = float.NegativeInfinity;

        public ScortaDistrazioni(ConfigDistrazioni config)
        {
            this.config = config;
            Sassi = config.SassiIniziali;
            Manciate = config.ManciateIniziali;
        }

        public int Sassi { get; private set; }
        public int Manciate { get; private set; }

        public int Quanti(TipoLancio tipo) => tipo == TipoLancio.Sasso ? Sassi : Manciate;

        /// <summary>Toglie un sasso o una manciata se ce n'è e se è passato abbastanza dall'ultimo lancio.</summary>
        /// <param name="ora">Secondi di gioco.</param>
        public bool Usa(TipoLancio tipo, float ora)
        {
            if (ora < prossimoLancio || Quanti(tipo) <= 0) return false;
            if (tipo == TipoLancio.Sasso) Sassi--;
            else Manciate--;
            prossimoLancio = ora + config.IntervalloLanci;
            return true;
        }
    }
}
