using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Come sta il corpo in combattimento: angoli locali del braccio che tiene l'arma (x = beccheggio, 0 arma dritta in
    /// avanti, negativo alzata, positivo abbassata; y = verso destra positivo), inclinazione del corpo all'indietro e
    /// figura a terra.
    /// </summary>
    public struct PosaCorpo
    {
        public Vector3 Braccio;
        public float Inclinazione;
        public bool Sdraiato;
        /// <summary>A terra a faccia in giù.</summary>
        public bool Prono;
        /// <summary>A riposo fuori dal combattimento: il braccio pende lungo il fianco e l'arma non sporge davanti.</summary>
        public bool Riposo;
    }

    /// <summary>
    /// Le pose delle figure in combattimento, ricavate dalla fase delle due macchine e dal progresso della fase: in guardia
    /// da fermi, il braccio sale nel caricamento e ricade nel recupero, la parata lo porta a sinistra, barcollo e
    /// sbilanciamento piegano il corpo all'indietro e chi è abbattuto sta sulla schiena.
    /// </summary>
    public static class PoseCombattimento
    {
        /// <summary>Arma in avanti e un po' in basso: la posa di chi aspetta.</summary>
        public static readonly Vector3 InGuardia = new(35f, 0f, 0f);
        /// <summary>Il colpo è caricato sopra la testa.</summary>
        public static readonly Vector3 Caricato = new(-110f, 0f, 0f);
        /// <summary>Il colpo è appena calato in basso.</summary>
        public static readonly Vector3 Calato = new(70f, 0f, 0f);
        /// <summary>Il braccio porta l'arma di traverso, verso sinistra.</summary>
        public static readonly Vector3 Parando = new(-20f, -70f, 0f);
        /// <summary>La guardia parata ha il braccio buttato indietro, di lato.</summary>
        public static readonly Vector3 Sbilanciato = new(-60f, 50f, 0f);
        /// <summary>Di quanto si piega all'indietro chi barcolla, all'inizio (gradi).</summary>
        public const float InclinazioneBarcollo = 15f;
        /// <summary>Di quanto si piega all'indietro una guardia sbilanciata, all'inizio (gradi).</summary>
        public const float InclinazioneSbilanciata = 10f;
        /// <summary>Di quanto si china in avanti Lucio mentre attacca silenziosamente (gradi).</summary>
        public const float ChinoFurtivo = -12f;
        /// <summary>Quanto si piega in avanti la vittima dell'attacco silenzioso, alla fine (gradi).</summary>
        public const float PiegataFurtiva = -90f;

        /// <summary>La parte del recupero in cui il braccio ricade dopo il colpo: il resto torna piano in guardia.</summary>
        const float FrazioneCalo = 0.25f;
        /// <summary>Di quanto il perno del braccio si abbassa perché, a riposo, l'osso penda lungo il fianco.</summary>
        const float PernoAvanti = -90f;

        /// <summary>
        /// Rotazione locale del perno del braccio: a riposo è ferma (l'osso pende), in combattimento porta l'osso
        /// che pendeva a puntare lungo il braccio voluto, con Braccio a zero dritto in avanti (+Z del perno).
        /// </summary>
        public static Quaternion RotazionePerno(in PosaCorpo posa) => posa.Riposo
            ? Quaternion.identity
            : Quaternion.Euler(posa.Braccio.x + PernoAvanti, posa.Braccio.y, posa.Braccio.z);

        /// <summary>La posa di Lucio per la fase in corso, con il progresso della fase da 0 a 1.</summary>
        public static PosaCorpo DiLucio(FaseLucio fase, float progresso)
        {
            var quanto = Mathf.Clamp01(progresso);
            switch (fase)
            {
                case FaseLucio.Anticipo:
                    return new PosaCorpo { Braccio = Vector3.Lerp(InGuardia, Caricato, quanto) };
                case FaseLucio.Recupero:
                    return new PosaCorpo { Braccio = Vector3.Lerp(Calato, InGuardia, quanto) };
                case FaseLucio.Parata:
                    return new PosaCorpo { Braccio = Parando };
                case FaseLucio.RecuperoParata:
                    return new PosaCorpo { Braccio = Vector3.Lerp(Parando, InGuardia, quanto) };
                case FaseLucio.Barcollo:
                    return new PosaCorpo { Braccio = InGuardia, Inclinazione = InclinazioneBarcollo * (1f - quanto) };
                default:
                    return new PosaCorpo { Braccio = InGuardia, Riposo = true };
            }
        }

        /// <summary>La posa della guardia per la fase in corso, con il progresso della fase da 0 a 1.</summary>
        public static PosaCorpo DellaGuardia(FaseCombattimento fase, float progresso)
        {
            var quanto = Mathf.Clamp01(progresso);
            switch (fase)
            {
                case FaseCombattimento.Anticipo:
                    return new PosaCorpo { Braccio = Vector3.Lerp(InGuardia, Caricato, quanto) };
                case FaseCombattimento.Recupero:
                    return new PosaCorpo { Braccio = Vector3.Lerp(Calato, InGuardia, quanto) };
                case FaseCombattimento.Sbilanciata:
                    return new PosaCorpo { Braccio = Sbilanciato, Inclinazione = InclinazioneSbilanciata * (1f - quanto) };
                case FaseCombattimento.Barcollo:
                    return new PosaCorpo { Braccio = InGuardia, Inclinazione = InclinazioneBarcollo * (1f - quanto) };
                case FaseCombattimento.Abbattuta:
                    return new PosaCorpo { Braccio = InGuardia, Sdraiato = true };
                default:
                    return new PosaCorpo { Braccio = InGuardia, Riposo = true };
            }
        }

        /// <summary>
        /// La posa di Lucio nell'attacco silenzioso, con il progresso dell'animazione e la frazione in cui cade il colpo:
        /// il braccio sale fino al colpo, ricade e torna piano in guardia, con il corpo un po' chinato in avanti.
        /// </summary>
        public static PosaCorpo DiLucioFurtivo(float progresso, float frazioneColpo) => new()
        {
            Braccio = BraccioFurtivo(Mathf.Clamp01(progresso), Mathf.Clamp01(frazioneColpo)),
            Inclinazione = ChinoFurtivo,
        };

        /// <summary>
        /// La posa della vittima dell'attacco silenzioso: dritta fino al colpo, poi si piega in avanti e alla fine resta
        /// prona a faccia in giù.
        /// </summary>
        public static PosaCorpo DellaVittimaFurtiva(float progresso, float frazioneColpo)
        {
            var quanto = Mathf.Clamp01(progresso);
            var colpo = Mathf.Clamp01(frazioneColpo);
            if (quanto < colpo) return new PosaCorpo { Braccio = InGuardia };
            var caduta = colpo >= 1f ? 1f : (quanto - colpo) / (1f - colpo);
            return new PosaCorpo
            {
                Braccio = InGuardia,
                Inclinazione = PiegataFurtiva * caduta,
                Prono = quanto >= 1f,
            };
        }

        static Vector3 BraccioFurtivo(float quanto, float colpo)
        {
            if (quanto <= colpo) return colpo <= 0f ? Caricato : Vector3.Lerp(InGuardia, Caricato, quanto / colpo);
            if (colpo >= 1f) return InGuardia;
            var dopo = (quanto - colpo) / (1f - colpo);
            return dopo < FrazioneCalo
                ? Vector3.Lerp(Caricato, Calato, dopo / FrazioneCalo)
                : Vector3.Lerp(Calato, InGuardia, (dopo - FrazioneCalo) / (1f - FrazioneCalo));
        }
    }
}
