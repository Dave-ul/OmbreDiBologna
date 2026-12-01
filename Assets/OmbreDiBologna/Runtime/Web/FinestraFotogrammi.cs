namespace OmbreDiBologna
{
    /// <summary>
    /// Una finestra di fotogrammi da cui ricavare gli fps: il medio (fotogrammi fratto secondi), il minimo (il fotogramma
    /// peggiore della finestra) e i suoi millisecondi. Si svuota a ogni riga della misura.
    /// </summary>
    public sealed class FinestraFotogrammi
    {
        double secondi;
        int fotogrammi;
        float peggiore;

        public double Secondi => secondi;
        public int Fotogrammi => fotogrammi;

        /// <summary>Fotogrammi al secondo nella finestra: zero finché non c'è tempo misurato.</summary>
        public float FpsMedio => secondi > 0.0 ? (float)(fotogrammi / secondi) : 0f;

        /// <summary>Gli fps del fotogramma peggiore: quello che si sente come uno scatto.</summary>
        public float FpsMinimo => peggiore > 0f ? 1f / peggiore : 0f;

        /// <summary>La durata del fotogramma peggiore, in millisecondi.</summary>
        public float MillisecondiPeggiore => peggiore * 1000f;

        /// <summary>Un fotogramma durato <paramref name="deltaSecondi"/>: tempi nulli o negativi non contano.</summary>
        public void Aggiungi(float deltaSecondi)
        {
            if (deltaSecondi <= 0f) return;
            secondi += deltaSecondi;
            fotogrammi++;
            if (deltaSecondi > peggiore) peggiore = deltaSecondi;
        }

        /// <summary>Ricomincia la finestra (dopo una riga della misura).</summary>
        public void Svuota()
        {
            secondi = 0.0;
            fotogrammi = 0;
            peggiore = 0f;
        }
    }
}
