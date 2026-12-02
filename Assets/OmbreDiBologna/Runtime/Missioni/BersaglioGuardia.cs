using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un bersaglio di missione che è anche una guardia: per la missione è vivo finché la guardia non è abbattuta.
    /// Serve a mastro Gherardo, che si elimina con l'attacco vero o con un coltello, non con un comando di prova.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BersaglioGuardia : MonoBehaviour, IBersaglioMissione
    {
        [SerializeField] string id;
        [SerializeField] Guardia guardia;

        public string Id => id;
        public Vector3 Posizione => guardia != null ? guardia.transform.position : transform.position;
        public bool Vivo => guardia != null && !guardia.Abbattuta;
        public bool Arrivato => true;
        /// <summary>Le guardie vedono con la loro macchina: qui non si deve contare due volte.</summary>
        public bool VedeLucio => false;
        public Guardia Guardia => guardia;

        public void Imposta(string id, Guardia guardia)
        {
            this.id = id;
            this.guardia = guardia;
            RegistroBersagli.Registra(this);
        }

        void OnEnable() => RegistroBersagli.Registra(this);
        void OnDisable() => RegistroBersagli.Dimentica(this);
    }
}
