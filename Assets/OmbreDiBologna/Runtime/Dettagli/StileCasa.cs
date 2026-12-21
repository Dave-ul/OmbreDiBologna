using System;

namespace OmbreDiBologna
{
    /// <summary>Finitura del muro di una casa.</summary>
    public enum TipoMuro
    {
        Intonaco,
        MattoneAVista,
        IntonacoScrostato,
    }

    /// <summary>Porta a terra: portone o bottega con il banco.</summary>
    public enum TipoPortaCasa
    {
        Portone,
        Bottega,
    }

    /// <summary>Materiale dei sostegni del portico lungo un tratto di fronte.</summary>
    public enum TipoSostegno
    {
        Legno,
        Mattone,
        Macigno,
    }

    /// <summary>Soffitto del portico: travi di legno o volte a crociera semplificate.</summary>
    public enum TipoSoffitto
    {
        Travi,
        Volte,
    }

    /// <summary>Cornice di gronda: dentelli di cotto o travetti di legno (la grondaia non è documentata).</summary>
    public enum TipoGronda
    {
        Dentelli,
        Travetti,
    }

    /// <summary>Forma del comignolo.</summary>
    public enum FormaComignolo
    {
        Semplice,
        ADado,
        ATorretta,
    }

    /// <summary>Ruolo del materiale di un pezzo di dettaglio: il builder lo veste con il materiale della guida di stile.</summary>
    public enum RuoloMateriale
    {
        Legno,
        Pietra,
        Mattone,
        Cornice,
        Atlante,
        Coppi,
        Stemmi,
    }

    /// <summary>
    /// Le scelte di stile di una casa, decise una volta da <see cref="SceltaStileCasa"/>: muro, finestre per piano,
    /// porta, sostegno e soffitto del portico, sporto, buche, gronda, comignolo, abbaino e coppi rialzati.
    /// </summary>
    public sealed class StileCasa
    {
        public TipoMuro Muro;
        public int Tinta;
        public TipoPortaCasa Porta;
        public bool BancoInMuratura;
        public bool HaInsegna;
        /// <summary>Riquadro dell'atlante per ogni piano, da 0 (piano terra) a Piani - 1; vuoto se il piano non ha finestre.</summary>
        public string[] Finestre = Array.Empty<string>();
        public TipoSostegno Sostegno;
        public TipoSoffitto Soffitto;
        public bool Sporto;
        public bool BuchePontaie;
        public TipoGronda Gronda;
        public FormaComignolo Comignolo;
        public bool Abbaino;
        public bool CoppiRialzati;
    }
}
