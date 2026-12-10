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

    /// <summary>
    /// I ponteggi di San Petronio, senza scena: i pianerottoli salgono dalla strada alla base della statua a passi non più
    /// alti di <see cref="ConfigRitorno.PassoPonteggi"/>, e gli appigli stanno sul bordo esterno delle assi. Fra due
    /// pianerottoli troppo distanti per un salto si mette una traversa a metà, così ogni appiglio è a portata del
    /// precedente ma nessuno tocca quello di sopra. Solo l'appiglio in cima ha la sommità, per salire sul piano dove
    /// aspetta Torrani.
    /// </summary>
    public static class PonteggiSanPetronio
    {
        /// <summary>Quanto deve restare largo un ultimo tratto perché valga la pena di un pianerottolo in più.</summary>
        const float FrazioneUltimoTratto = 0.5f;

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
        /// Gli appigli sui bordi dei pianerottoli, più le traverse a metà dei tratti troppo alti per un salto. Uno per fila,
        /// larghi quanto le assi sul pianerottolo e quanto la traversa fra un piano e l'altro.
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
            var bordo = new Vector3(baseFacciata.x, 0f, baseFacciata.z) + fuori * config.DistanzaPonteggiDallaFacciata;
            var quote = new List<float>();
            for (var i = 1; i < piani.Count; i++)
                RiempiQuote(quote, i == 1 ? 0f : piani[i - 1].Quota, piani[i].Quota, config.PassoMassimoAppigli);

            var appigli = new List<AppiglioPonteggio>(quote.Count);
            for (var i = 0; i < quote.Count; i++)
            {
                var cima = i == quote.Count - 1;
                var suPiano = cima || SuUnPiano(piani, quote[i]);
                appigli.Add(new AppiglioPonteggio(new Vector3(bordo.x, quote[i], bordo.z),
                    suPiano ? config.LarghezzaPonteggi : config.LarghezzaTraversa, cima));
            }
            return appigli;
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
