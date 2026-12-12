using System.Globalization;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una riga della misura per la build Web: prefisso <c>[Misura]</c> e poi chiave=valore separati da spazi, da
    /// riconoscere nella console del browser. I numeri usano sempre il punto: la lingua del browser non deve cambiarli.
    /// </summary>
    public readonly struct DatiMisura
    {
        public const string Prefisso = "[Misura]";
        public const string Nessuna = "nessuna";
        const float AvvioAssente = -1f;

        public DatiMisura(string scena, string missione, float secondiDaAvvio, float fpsMedio, float fpsMinimo,
            float millisecondiPeggiore, double monoMb, double totaleMb, double heapMb, float avvio = AvvioAssente,
            string contatori = null)
        {
            Scena = scena;
            Missione = missione;
            SecondiDaAvvio = secondiDaAvvio;
            FpsMedio = fpsMedio;
            FpsMinimo = fpsMinimo;
            MillisecondiPeggiore = millisecondiPeggiore;
            MonoMb = monoMb;
            TotaleMb = totaleMb;
            HeapMb = heapMb;
            Avvio = avvio;
            Contatori = contatori;
        }

        public string Scena { get; }
        public string Missione { get; }
        public float SecondiDaAvvio { get; }
        public float FpsMedio { get; }
        public float FpsMinimo { get; }
        public float MillisecondiPeggiore { get; }
        public double MonoMb { get; }
        public double TotaleMb { get; }
        public double HeapMb { get; }

        /// <summary>I secondi dall'avvio del gioco al caricamento della scena di gioco; negativo se non è questa la riga.</summary>
        public float Avvio { get; }

        /// <summary>Rendering e memoria della finestra (<c>dc=… triK=…</c>), già formattati; null se non ci sono.</summary>
        public string Contatori { get; }

        /// <summary>La riga da scrivere in console, con <c>avvio</c> solo nella prima dopo il caricamento del gioco.</summary>
        public string Riga()
        {
            var riga = $"{Prefisso} scena={Nome(Scena)} missione={Nome(Missione)} t={Numero(SecondiDaAvvio)}"
                       + $" fpsMedio={Numero(FpsMedio)} fpsMinimo={Numero(FpsMinimo)}"
                       + $" msPeggiore={Numero(MillisecondiPeggiore)} monoMB={Numero(MonoMb)}"
                       + $" totMB={Numero(TotaleMb)} heapMB={Numero(HeapMb)}";
            if (Avvio >= 0f) riga += $" avvio={Numero(Avvio)}";
            return string.IsNullOrWhiteSpace(Contatori) ? riga : riga + " " + Contatori;
        }

        static string Nome(string valore) => string.IsNullOrWhiteSpace(valore) ? Nessuna : valore;

        static string Numero(double valore) => valore.ToString("F1", CultureInfo.InvariantCulture);
    }
}
