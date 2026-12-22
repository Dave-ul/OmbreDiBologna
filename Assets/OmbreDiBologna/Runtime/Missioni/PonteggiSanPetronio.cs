using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un pianerottolo dei ponteggi: la quota, il centro dell'asse e il bordo esterno dove vanno le mani.</summary>
    public readonly struct PianoPonteggio
    {
        public readonly float Quota;
        public readonly Vector3 Centro;
        public readonly Vector3 Bordo;

        public PianoPonteggio(float quota, Vector3 centro, Vector3 bordo)
        {
            Quota = quota;
            Centro = centro;
            Bordo = bordo;
        }
    }

    /// <summary>Un appiglio dei ponteggi: le mani sul bordo, la larghezza e se sopra c'è il piano in cima.</summary>
    public readonly struct AppiglioPonteggio
    {
        public readonly Vector3 Posizione;
        public readonly float Larghezza;
        public readonly bool Sommita;

        public AppiglioPonteggio(Vector3 posizione, float larghezza, bool sommita)
        {
            Posizione = posizione;
            Larghezza = larghezza;
            Sommita = sommita;
        }
    }

    /// <summary>Che cosa è un pezzo dei ponteggi: un'asse di un pianerottolo, un montante o una traversa.</summary>
    public enum TipoPezzoPonteggio { Asse, Montante, Traversa }

    /// <summary>
    /// Un pezzo dei ponteggi come scatola, nello spazio locale dei ponteggi: x verso destra, y in alto, z fuori dalla
    /// facciata. Serve al builder per montarlo e alla prova pura che la statua non lo attraversi.
    /// </summary>
    public readonly struct PezzoPonteggio
    {
        public readonly TipoPezzoPonteggio Tipo;
        public readonly Vector3 CentroLocale;
        public readonly Vector3 Dimensioni;

        public PezzoPonteggio(TipoPezzoPonteggio tipo, Vector3 centroLocale, Vector3 dimensioni)
        {
            Tipo = tipo;
            CentroLocale = centroLocale;
            Dimensioni = dimensioni;
        }

        public Vector3 CentroMondo(Vector3 baseFacciata, Vector3 destra, Vector3 avanti) =>
            baseFacciata + destra * CentroLocale.x + Vector3.up * CentroLocale.y + avanti * CentroLocale.z;

        public bool Contiene(Vector3 puntoLocale) =>
            Mathf.Abs(puntoLocale.x - CentroLocale.x) <= Dimensioni.x * 0.5f + 1e-4f &&
            Mathf.Abs(puntoLocale.y - CentroLocale.y) <= Dimensioni.y * 0.5f + 1e-4f &&
            Mathf.Abs(puntoLocale.z - CentroLocale.z) <= Dimensioni.z * 0.5f + 1e-4f;
    }

    /// <summary>
    /// I ponteggi di San Petronio, senza scena: i pianerottoli salgono dalla strada alla base della statua a passi non più
    /// alti di <see cref="ConfigRitorno.PassoPonteggi"/>, e gli appigli stanno sul bordo esterno delle assi. Davanti alla
    /// statua resta un varco largo <see cref="ConfigRitorno.LarghezzaVarcoPonteggi"/>: le assi sono due pezzi ai lati, con
    /// montanti e traverse fuori dal varco, così la statua cade senza attraversare i ponteggi e la salita resta tutta sul
    /// lato destro, dove aspetta Torrani. Fra due pianerottoli troppo distanti per un salto si mette una traversa a metà.
    /// Solo l'appiglio in cima ha la sommità, per salire sul piano dove aspetta Torrani.
    /// </summary>
    public static class PonteggiSanPetronio
    {
        /// <summary>Quanto deve restare largo un ultimo tratto perché valga la pena di un pianerottolo in più.</summary>
        const float FrazioneUltimoTratto = 0.5f;
        /// <summary>Spessore e profondità della traversa che si vede, e quanto sta sotto il bordo delle mani.</summary>
        public const float SpessoreTraversa = 0.12f;
        public const float ProfonditaTraversa = 0.1f;
        public const float TraversaSottoIlBordo = 0.06f;

        /// <summary>
        /// I pianerottoli dal suolo alla statua: il primo a terra, l'ultimo esattamente all'altezza della statua. Se l'ultimo
        /// tratto è troppo corto, il pianerottolo di prima si sposta in alto invece di lasciare un passo sbagliato.
        /// </summary>
        public static List<PianoPonteggio> Piani(Vector3 baseFacciata, Vector3 avanti, float altezza, ConfigRitorno config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (altezza <= 0f) throw new ArgumentOutOfRangeException(nameof(altezza), "i ponteggi devono salire");
            if (avanti.sqrMagnitude < 1e-6f || Mathf.Abs(avanti.y) > 0.01f)
                throw new ArgumentException("i ponteggi salgono lungo un muro: la direzione deve essere in pianta", nameof(avanti));
            var fuori = new Vector3(avanti.x, 0f, avanti.z).normalized;
            var distanza = config.DistanzaPonteggiDallaFacciata;
            var passo = Mathf.Max(0.1f, config.PassoPonteggi);

            var quote = new List<float> { 0f };
            while (altezza - quote[^1] > passo + 1e-4f)
            {
                var prossima = quote[^1] + passo;
                // Un ultimo tratto più corto di mezzo passo non è un pianerottolo: si allunga quello prima.
                if (altezza - prossima < passo * FrazioneUltimoTratto && quote.Count > 1) break;
                quote.Add(prossima);
            }
            if (altezza - quote[^1] > 1e-4f) quote.Add(altezza);

            var piani = new List<PianoPonteggio>(quote.Count);
            foreach (var quota in quote)
                piani.Add(new PianoPonteggio(quota,
                    baseFacciata + fuori * (distanza * 0.5f) + Vector3.up * quota,
                    baseFacciata + fuori * distanza + Vector3.up * quota));
            return piani;
        }

        /// <summary>
        /// Gli appigli della salita, sul lato destro del varco: uno per fila, largo quanto il pezzo d'asse su cui si mettono
        /// le mani e quanto la traversa fra un piano e l'altro. La fila è una sola, dal basso alla cima.
        /// </summary>
        public static List<AppiglioPonteggio> Appigli(Vector3 baseFacciata, Vector3 avanti,
            IReadOnlyList<PianoPonteggio> piani, ConfigRitorno config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (piani == null) throw new ArgumentNullException(nameof(piani));
            if (piani.Count == 0) throw new ArgumentException("i ponteggi non hanno pianerottoli", nameof(piani));
            if (avanti.sqrMagnitude < 1e-6f || Mathf.Abs(avanti.y) > 0.01f)
                throw new ArgumentException("i ponteggi salgono lungo un muro: la direzione deve essere in pianta", nameof(avanti));

            var fuori = new Vector3(avanti.x, 0f, avanti.z).normalized;
            var destra = Vector3.Cross(Vector3.up, fuori).normalized;
            var bordo = new Vector3(baseFacciata.x, 0f, baseFacciata.z) + fuori * config.DistanzaPonteggiDallaFacciata;
            var varco = Varco(config);
            var pezzo = (config.LarghezzaPonteggi - varco) * 0.5f;
            var offsetPiano = varco * 0.5f + pezzo * 0.5f;
            var offsetTraversa = varco * 0.5f + config.LarghezzaTraversa * 0.5f;

            var quote = new List<float>();
            for (var i = 1; i < piani.Count; i++)
                RiempiQuote(quote, i == 1 ? 0f : piani[i - 1].Quota, piani[i].Quota, config.PassoMassimoAppigli);

            var appigli = new List<AppiglioPonteggio>(quote.Count);
            for (var i = 0; i < quote.Count; i++)
            {
                var cima = i == quote.Count - 1;
                var suPiano = cima || SuUnPiano(piani, quote[i]);
                var offset = suPiano ? offsetPiano : offsetTraversa;
                appigli.Add(new AppiglioPonteggio(
                    new Vector3(bordo.x + destra.x * offset, quote[i], bordo.z + destra.z * offset),
                    suPiano ? pezzo : config.LarghezzaTraversa, cima));
            }
            return appigli;
        }

        /// <summary>
        /// I pezzi dei ponteggi, senza scena: due assi per pianerottolo ai lati del varco, quattro montanti (i due estremi e
        /// i due bordi del varco) e le traverse a metà dei tratti, anch'esse fuori dal varco. Il builder li monta così e la
        /// prova della statua li usa per controllare che il volume non li attraversi.
        /// </summary>
        public static List<PezzoPonteggio> Pezzi(Vector3 baseFacciata, Vector3 avanti,
            IReadOnlyList<PianoPonteggio> piani, ConfigRitorno config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (piani == null) throw new ArgumentNullException(nameof(piani));
            if (piani.Count == 0) throw new ArgumentException("i ponteggi non hanno pianerottoli", nameof(piani));
            if (avanti.sqrMagnitude < 1e-6f || Mathf.Abs(avanti.y) > 0.01f)
                throw new ArgumentException("i ponteggi salgono lungo un muro: la direzione deve essere in pianta", nameof(avanti));

            var fuori = new Vector3(avanti.x, 0f, avanti.z).normalized;
            var varco = Varco(config);
            var pezzo = (config.LarghezzaPonteggi - varco) * 0.5f;
            var offsetPiano = varco * 0.5f + pezzo * 0.5f;
            var centroZ = config.DistanzaPonteggiDallaFacciata * 0.5f;
            var cima = piani[^1].Quota;
            var lista = new List<PezzoPonteggio>();

            foreach (var piano in piani)
            {
                if (piano.Quota <= 0f) continue;
                foreach (var lato in new[] { -1f, 1f })
                    lista.Add(new PezzoPonteggio(TipoPezzoPonteggio.Asse,
                        new Vector3(lato * offsetPiano, piano.Quota, centroZ),
                        new Vector3(pezzo, config.SpessoreAsse, config.DistanzaPonteggiDallaFacciata)));
            }

            var meta = config.LarghezzaPonteggi * 0.5f;
            var metaVarco = varco * 0.5f;
            foreach (var x in new[] { -meta, -metaVarco, metaVarco, meta })
                lista.Add(new PezzoPonteggio(TipoPezzoPonteggio.Montante,
                    new Vector3(x, cima * 0.5f, centroZ),
                    new Vector3(config.LatoPalo, cima, config.LatoPalo)));

            var quote = new List<float>();
            for (var i = 1; i < piani.Count; i++)
                RiempiQuote(quote, i == 1 ? 0f : piani[i - 1].Quota, piani[i].Quota, config.PassoMassimoAppigli);
            var offsetTraversa = varco * 0.5f + config.LarghezzaTraversa * 0.5f;
            foreach (var quota in quote)
            {
                if (SuUnPiano(piani, quota)) continue;
                foreach (var lato in new[] { -1f, 1f })
                    lista.Add(new PezzoPonteggio(TipoPezzoPonteggio.Traversa,
                        new Vector3(lato * offsetTraversa, quota - TraversaSottoIlBordo,
                            config.DistanzaPonteggiDallaFacciata),
                        new Vector3(config.LarghezzaTraversa, SpessoreTraversa, ProfonditaTraversa)));
            }
            return lista;
        }

        /// <summary>La larghezza del varco davanti alla statua; zero o troppo largo è un errore nei dati.</summary>
        public static float Varco(ConfigRitorno config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var varco = config.LarghezzaVarcoPonteggi;
            if (varco <= 0f || varco >= config.LarghezzaPonteggi)
                throw new ArgumentOutOfRangeException(nameof(config),
                    "il varco dei ponteggi deve stare dentro la larghezza delle assi");
            return varco;
        }

        /// <summary>Le righe di un tratto: dimezzato finché è troppo alto per un salto, poi il bordo di sopra.</summary>
        static void RiempiQuote(List<float> quote, float da, float a, float passoMassimo)
        {
            var altezza = a - da;
            if (altezza > passoMassimo + 1e-4f)
            {
                var mezzo = da + altezza * 0.5f;
                RiempiQuote(quote, da, mezzo, passoMassimo);
                RiempiQuote(quote, mezzo, a, passoMassimo);
                return;
            }
            quote.Add(a);
        }

        static bool SuUnPiano(IReadOnlyList<PianoPonteggio> piani, float quota)
        {
            foreach (var piano in piani)
                if (Mathf.Abs(piano.Quota - quota) < 1e-3f) return true;
            return false;
        }
    }
}
