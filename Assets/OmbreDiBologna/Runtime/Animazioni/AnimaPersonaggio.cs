using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'animazione di un personaggio delle missioni (ser Anselmo, Nerina, Bice, Michelangelo, il mercante): il passo,
    /// la battuta se parla in un dialogo, il racconto del cantastorie e la caduta se è abbattuto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimaPersonaggio : MonoBehaviour
    {
        [SerializeField] PersonaggioMissione personaggio;
        [SerializeField] Cantastorie cantastorie;
        [SerializeField] AnimatoreFigura animatore;
        [SerializeField] RegistaDialoghi regista;
        [SerializeField] string idPersonaggio = "";

        public void Imposta(AnimatoreFigura animatore, RegistaDialoghi regista = null, string idPersonaggio = "",
            PersonaggioMissione personaggio = null, Cantastorie cantastorie = null)
        {
            this.animatore = animatore;
            this.regista = regista;
            this.idPersonaggio = idPersonaggio ?? "";
            this.personaggio = personaggio;
            this.cantastorie = cantastorie;
        }

        void Awake()
        {
            if (personaggio == null) personaggio = GetComponentInParent<PersonaggioMissione>();
            if (cantastorie == null) cantastorie = GetComponentInParent<Cantastorie>();
        }

        void LateUpdate()
        {
            if (animatore == null) return;
            var velocita = personaggio != null ? personaggio.Velocita : Vector3.zero;
            var r = regista != null ? regista : RegistaDialoghi.Attivo;
            var inDialogo = r != null && r.InCorso;
            var stato = new StatoFiguraPersonaggio
            {
                VelocitaOrizzontale = new Vector3(velocita.x, 0f, velocita.z).magnitude,
                Parla = r != null && !string.IsNullOrEmpty(idPersonaggio) && r.Parla(idPersonaggio),
                Racconta = cantastorie != null && cantastorie.Canta,
                Sconfitto = personaggio != null && !personaggio.Vivo,
                InDialogo = inDialogo,
            };
            animatore.Mostra(SceltaAnimazionePersonaggio.Di(stato));
        }
    }
}
