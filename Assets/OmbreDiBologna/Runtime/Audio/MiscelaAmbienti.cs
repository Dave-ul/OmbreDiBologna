using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Quanto si sente ognuno degli ambienti (0-1).</summary>
    public struct PesiAmbienti
    {
        public float Folla;
        public float Acqua;
        public float Mulino;
        public float Grilli;
    }

    /// <summary>
    /// La miscela degli ambienti: la folla cresce con i <see cref="Popolano"/> vicini (entro
    /// <see cref="ConfigAudio.RaggioFolla"/> in pianta), l'acqua e il mulino calano con la distanza dal più vicino, i
    /// grilli seguono il peso della notte. Sotto <see cref="ConfigAudio.SogliaUdibile"/> l'ambiente è spento.
    /// </summary>
    public static class MiscelaAmbienti
    {
        public static PesiAmbienti Calcola(int popolaniVicini, float distanzaAcqua, float distanzaMulino, float pesoNotte,
            ConfigAudio config)
        {
            var folla = popolaniVicini <= 0 ? 0f : Mathf.Clamp01((float)popolaniVicini / Mathf.Max(1, config.PopolaniPieni));
            return new PesiAmbienti
            {
                Folla = SopraSoglia(folla, config),
                Acqua = SopraSoglia(Vicino(distanzaAcqua, config.RaggioAcqua), config),
                Mulino = SopraSoglia(Vicino(distanzaMulino, config.RaggioMulino), config),
                Grilli = SopraSoglia(Mathf.Clamp01(pesoNotte), config),
            };
        }

        /// <summary>1 sulla sorgente, 0 al raggio, 0 se la sorgente non c'è (distanza infinita).</summary>
        static float Vicino(float distanza, float raggio)
        {
            if (float.IsPositiveInfinity(distanza) || raggio <= 0f) return 0f;
            return Mathf.Clamp01(1f - Mathf.Max(0f, distanza) / raggio);
        }

        static float SopraSoglia(float peso, ConfigAudio config) => peso < config.SogliaUdibile ? 0f : peso;
    }
}
