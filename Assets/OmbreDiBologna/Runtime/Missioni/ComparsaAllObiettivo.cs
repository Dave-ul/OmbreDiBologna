using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Tiene spento un gruppo (per esempio gli uomini dell'Ordine) finché la missione non arriva all'obiettivo indicato:
    /// allora lo accende una volta sola e le guardie cominciano la loro ronda dalla strada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ComparsaAllObiettivo : MonoBehaviour
    {
        [SerializeField] GestoreMissione gestore;
        [SerializeField] GameObject gruppo;
        [SerializeField] int indiceObiettivo;

        bool comparsa;

        public void Imposta(GestoreMissione gestore, GameObject gruppo, int indiceObiettivo)
        {
            this.gestore = gestore;
            this.gruppo = gruppo;
            this.indiceObiettivo = indiceObiettivo;
        }

        void Update()
        {
            if (comparsa || gestore == null || gruppo == null) return;
            if (gestore.IndiceObiettivo < indiceObiettivo) return;
            comparsa = true;
            gruppo.SetActive(true);
        }
    }
}
