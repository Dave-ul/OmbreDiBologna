using System.Globalization;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una riga della misura per un fotogramma lento: dice quando è caduto, quanto è durato e cosa stava facendo la
    /// missione (indice dell'obiettivo, dialogo in corso e ultimo suggerimento), per trovare la causa degli intoppi
    /// della build Web. I numeri usano sempre il punto: la lingua del browser non deve cambiarli.
    /// </summary>
    public readonly struct DatiLento
    {
        public const string Prefisso = "[Misura] lento";
        public const string PrefissoMemoria = "[Misura] gc";
        public const string Nessuno = "-";
        public const float SogliaMillisecondi = 50f;

        public DatiLento(float secondi, float millisecondi, int indiceObiettivo, string dialogo, string suggerimento,
            float imbardata = 0f, double monoMb = 0.0)
        {
            Secondi = secondi;
            Millisecondi = millisecondi;
            IndiceObiettivo = indiceObiettivo;
            Dialogo = dialogo;
            Suggerimento = suggerimento;
            Imbardata = imbardata;
            MonoMb = monoMb;
        }

        /// <summary>I secondi dall'avvio del gioco a quando è cominciato il fotogramma lento.</summary>
        public float Secondi { get; }

        /// <summary>Quanto è durato il fotogramma.</summary>
        public float Millisecondi { get; }

        /// <summary>L'indice dell'obiettivo attivo; negativo se la missione non c'è.</summary>
        public int IndiceObiettivo { get; }

        /// <summary>L'id del dialogo in corso; null se nessuno.</summary>
        public string Dialogo { get; }

        /// <summary>L'ultimo suggerimento mostrato; null se nessuno.</summary>
        public string Suggerimento { get; }

        /// <summary>Dove guardava la telecamera (gradi); serve a dire se l'intoppo viene dall'inquadratura.</summary>
        public float Imbardata { get; }

        /// <summary>La memoria managed in uso; serve a dire se l'intoppo viene da una raccolta di rifiuti.</summary>
        public double MonoMb { get; }

        /// <summary>Se il fotogramma supera la soglia, così in console si scrive solo quello lento.</summary>
        public bool Lento => Millisecondi >= SogliaMillisecondi;

        /// <summary>La riga da scrivere in console, con un trattino dove non c'è dialogo o suggerimento.</summary>
        public string Riga()
        {
            return $"{Prefisso} t={Numero(Secondi)} ms={Numero(Millisecondi)} obiettivo={IndiceObiettivo}"
                   + $" dialogo={Nome(Dialogo)} suggerimento={Nome(Suggerimento)}"
                   + $" imbardata={Numero(Imbardata)} monoMB={Numero(MonoMb)}";
        }

        /// <summary>La riga di una raccolta di rifiuti vista dalla memoria managed scesa di colpo.</summary>
        public static string RigaMemoria(float secondi, double primaMb, double dopoMb) =>
            $"{PrefissoMemoria} t={Numero(secondi)} primaMB={Numero(primaMb)} dopoMB={Numero(dopoMb)}";

        static string Nome(string valore) => string.IsNullOrWhiteSpace(valore) ? Nessuno : valore;

        static string Numero(double valore) => valore.ToString("F1", CultureInfo.InvariantCulture);
    }
}
