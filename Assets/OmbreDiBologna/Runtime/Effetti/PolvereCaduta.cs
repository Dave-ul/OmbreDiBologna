using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La polvere delle cadute, senza scena: sotto <see cref="ConfigEffetti.AltezzaMinimaPolvere"/> non se ne alza, poi
    /// cresce con l'altezza fino a <see cref="ConfigEffetti.AltezzaPolverePiena"/>. La stessa regola vale per Lucio che
    /// atterra e per il corpo di una guardia abbattuta (che usa il minimo).
    /// </summary>
    public static class PolvereCaduta
    {
        public static bool SopraSoglia(float altezza, ConfigEffetti config)
        {
            if (config == null) return false;
            return altezza > config.AltezzaMinimaPolvere;
        }

        public static int Particelle(float altezza, ConfigEffetti config)
        {
            if (config == null || !SopraSoglia(altezza, config)) return 0;
            var frazione = Mathf.InverseLerp(config.AltezzaMinimaPolvere,
                Mathf.Max(config.AltezzaMinimaPolvere + 0.01f, config.AltezzaPolverePiena), altezza);
            return Mathf.RoundToInt(Mathf.Lerp(config.ParticellePolvereCorpo, config.ParticellePolvereCaduta, frazione));
        }

        public static float Dimensione(float altezza, ConfigEffetti config)
        {
            if (config == null || !SopraSoglia(altezza, config)) return 0f;
            var frazione = Mathf.InverseLerp(config.AltezzaMinimaPolvere,
                Mathf.Max(config.AltezzaMinimaPolvere + 0.01f, config.AltezzaPolverePiena), altezza);
            return Mathf.Lerp(config.DimensionePolvere * 0.6f, config.DimensionePolvere, frazione);
        }

        /// <summary>Quanta parte di uno sbuffo, dal centro in giù, si vede ancora: sotto è trasparente.</summary>
        const float RaggioVisibile = 0.45f;

        /// <summary>
        /// La quota a cui far nascere uno sbuffo largo <paramref name="dimensione"/> perché il pavimento non lo tagli a riga.
        /// </summary>
        public static float SopraIlSuolo(float quota, float suolo, float dimensione) =>
            Mathf.Max(quota, suolo + dimensione * RaggioVisibile);
    }
}
