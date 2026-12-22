using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Danno di una caduta: nullo fino alla soglia, tutta la salute dall'altezza mortale in su, in linea in mezzo.</summary>
    public static class DanniCaduta
    {
        public static float Calcola(float altezza, ConfigSalute config)
        {
            if (altezza <= config.AltezzaSenzaDanni) return 0f;
            var frazione = Mathf.InverseLerp(config.AltezzaSenzaDanni, config.AltezzaMortale, altezza);
            return config.SaluteMassima * frazione;
        }
    }

    /// <summary>
    /// Misura quanto è caduto Lucio: dall'apice del volo alla quota dove tocca terra. Un appiglio, uno scavalco
    /// o l'acqua interrompono il volo e la misura riparte dal volo dopo.
    /// </summary>
    public sealed class MisuraCaduta
    {
        bool inVolo;
        float apice;

        /// <summary>Vero mentre Lucio è in volo, dall'ultimo punto toccato a terra.</summary>
        public bool InVolo => inVolo;

        /// <summary>Altezza della caduta nel fotogramma in cui Lucio tocca terra, zero negli altri.</summary>
        public float Aggiorna(bool aTerra, float quota)
        {
            if (!aTerra)
            {
                apice = inVolo ? Mathf.Max(apice, quota) : quota;
                inVolo = true;
                return 0f;
            }
            if (!inVolo) return 0f;
            inVolo = false;
            return Mathf.Max(0f, apice - quota);
        }

        public void Interrompi() => inVolo = false;
    }

    public sealed class Salute
    {
        public Salute(float massima)
        {
            Massima = massima;
            Valore = massima;
        }

        public float Massima { get; }
        public float Valore { get; private set; }
        public bool Esaurita => Valore <= 0f;

        public void Subisci(float danno) => Valore = Mathf.Max(0f, Valore - Mathf.Max(0f, danno));

        public void Ripristina() => Valore = Massima;
    }
}
