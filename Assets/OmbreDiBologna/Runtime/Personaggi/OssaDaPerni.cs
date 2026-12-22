using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Matematica pura del perno che guida un osso: lo scarto della posa di riposo e la rotazione dell'osso.</summary>
    public static class PernoOsso
    {
        /// <summary>Lo scarto da tenere nella posa di riposo: osso = perno * scarto.</summary>
        public static Quaternion Scarto(Quaternion perno, Quaternion osso) => Quaternion.Inverse(perno) * osso;

        /// <summary>La rotazione dell'osso quando il perno ha la rotazione data.</summary>
        public static Quaternion Ruota(Quaternion perno, Quaternion scarto) => perno * scarto;
    }

    /// <summary>
    /// Sopra i <see cref="MonoBehaviour"/> che animano una figura: ogni coppia lega un perno vuoto a un osso dello scheletro,
    /// con lo scarto calcolato dal builder nella posa di riposo. A fine fotogramma l'osso prende la rotazione del perno
    /// nello spazio del mondo, così la figura inclinata, sdraiata o scalata in Y segue lo stesso.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class OssaDaPerni : MonoBehaviour
    {
        [Serializable]
        public struct Coppia
        {
            public Transform Perno;
            public Transform Osso;
            public Quaternion Scarto;
        }

        [SerializeField] Coppia[] coppie = Array.Empty<Coppia>();

        public void Imposta(Coppia[] valore) => coppie = valore ?? Array.Empty<Coppia>();

        /// <summary>Aggiunge una coppia con lo scarto calcolato adesso, sulla posa di riposo corrente.</summary>
        public void Aggiungi(Transform perno, Transform osso)
        {
            if (perno == null || osso == null) return;
            var nuovo = new Coppia[coppie.Length + 1];
            Array.Copy(coppie, nuovo, coppie.Length);
            nuovo[coppie.Length] = new Coppia
            {
                Perno = perno, Osso = osso, Scarto = PernoOsso.Scarto(perno.rotation, osso.rotation),
            };
            coppie = nuovo;
        }

        void LateUpdate()
        {
            for (var i = 0; i < coppie.Length; i++)
            {
                var coppia = coppie[i];
                if (coppia.Perno == null || coppia.Osso == null) continue;
                coppia.Osso.rotation = PernoOsso.Ruota(coppia.Perno.rotation, coppia.Scarto);
            }
        }
    }
}
