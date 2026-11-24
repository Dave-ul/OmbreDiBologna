using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Trasforma lo spigolo di un muro senza Appiglio in una presa, a partire da due raggi: uno che tocca
    /// la faccia davanti alle mani e uno che scende sulla cima appena dietro.
    /// </summary>
    public static class RilevaBordo
    {
        public static bool Valuta(Vector3 puntoMuro, Vector3 normaleMuro, Vector3 puntoCima, Vector3 normaleCima,
            Vector3 mani, int id, ConfigParkour config, out PresaAppiglio presa)
        {
            presa = default;
            var orizzontale = Vector3.ProjectOnPlane(normaleMuro, Vector3.up);
            if (orizzontale.sqrMagnitude < Mathf.Epsilon) return false;
            if (Vector3.Angle(normaleMuro, orizzontale) > config.InclinazioneMassimaMuro) return false;
            if (Vector3.Angle(normaleCima, Vector3.up) > config.PendenzaMassimaCima) return false;
            var sopra = puntoCima.y - mani.y;
            if (sopra < 0f || sopra > config.SopraMani) return false;
            var centro = new Vector3(puntoMuro.x, puntoCima.y, puntoMuro.z);
            presa = new PresaAppiglio(id, centro, orizzontale, 0f, true);
            return true;
        }
    }
}
