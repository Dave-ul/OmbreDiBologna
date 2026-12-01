using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un oggetto che Lucio prende con E, come il registro dei debiti: avvisa il <see cref="GestoreMissione"/> dell'id
    /// dell'oggetto e sparisce. L'obiettivo Ruba si chiude al passo dopo del gestore.
    /// </summary>
    public sealed class InterazioneFurto : Interazione
    {
        const float DistanzaPredefinita = 2.5f;
        const float AltezzaMassimaPredefinita = 2f;

        [SerializeField] string idOggetto;
        [SerializeField] GestoreMissione gestore;
        [SerializeField] float distanza = DistanzaPredefinita;
        [SerializeField] float altezzaMassima = AltezzaMassimaPredefinita;
        [Tooltip("L'oggetto che si vede e sparisce col furto.")]
        [SerializeField] GameObject aspetto;

        public bool Rubato { get; private set; }

        public void Imposta(string idOggetto, GestoreMissione gestore, GameObject aspetto)
        {
            this.idOggetto = idOggetto;
            this.gestore = gestore;
            this.aspetto = aspetto;
        }

        public override float Distanza(Vector3 piedi)
        {
            if (Rubato || gestore == null) return -1f;
            var verso = transform.position - piedi;
            if (verso.y < 0f || verso.y > altezzaMassima) return -1f;
            var pianta = new Vector2(verso.x, verso.z).magnitude;
            return pianta <= distanza ? pianta : -1f;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (Rubato || gestore == null) return false;
            Rubato = true;
            gestore.NotificaFurto(idOggetto);
            if (aspetto != null) aspetto.SetActive(false);
            return true;
        }
    }
}
