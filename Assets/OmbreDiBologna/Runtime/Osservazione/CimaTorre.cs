using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La terrazza in cima a una torre di osservazione (metri di gioco): centro sulla pianta, quota, imbardata, misure lungo X
    /// (larghezza) e Z (profondità) locali, e il raggio entro cui si scoprono i punti d'interesse.
    /// </summary>
    [Serializable]
    public struct CimaTorre
    {
        public string Nome;
        public Vector2 Centro;
        public float Quota;
        public float Imbardata;
        public float Larghezza;
        public float Profondita;
        public float Raggio;

        /// <summary>Piedi sopra la terrazza (anche sulla cupoletta) e non più in basso della tolleranza, dentro i lati più il margine.</summary>
        public bool Contiene(Vector3 piedi, float tolleranzaSotto, float margine)
        {
            if (piedi.y < Quota - tolleranzaSotto) return false;
            var locale = Quaternion.Euler(0f, -Imbardata, 0f) * new Vector3(piedi.x - Centro.x, 0f, piedi.z - Centro.y);
            return Mathf.Abs(locale.x) <= Larghezza * 0.5f + margine && Mathf.Abs(locale.z) <= Profondita * 0.5f + margine;
        }

        public bool Vede(Vector2 punto) => (punto - Centro).sqrMagnitude <= Raggio * Raggio;

        /// <summary>Più la torre è alta, più lontano si vede, tra il raggio minimo e il massimo.</summary>
        public static float RaggioDa(float altezza, ConfigOsservazione config) =>
            Mathf.Clamp(altezza * config.RaggioPerMetro, config.RaggioMinimo, config.RaggioMassimo);

        public static CimaTorre DaTorre(TorrePosata torre, ConfigOsservazione config) => new()
        {
            Nome = torre.Nome, Centro = torre.Centro, Quota = torre.Altezza, Imbardata = torre.Imbardata, Larghezza = torre.Lato,
            Profondita = torre.Lato, Raggio = RaggioDa(torre.Altezza, config),
        };

        public static CimaTorre DaLuogo(string nome, ImprontaLuogo impronta, float altezza, ConfigOsservazione config) => new()
        {
            Nome = nome, Centro = impronta.Centro, Quota = altezza, Imbardata = impronta.Fronte, Larghezza = impronta.Larghezza,
            Profondita = impronta.Profondita, Raggio = RaggioDa(altezza, config),
        };
    }
}
