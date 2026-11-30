using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La figura con cui Lucio parla con E (Nerina sui tetti): l'interazione c'è solo mentre l'obiettivo attivo è il Parla con
    /// quel dialogo e solo da vicino, e avvia il dialogo per id nel <see cref="RegistaDialoghi"/>.
    /// </summary>
    public sealed class ParlaCon : Interazione
    {
        const float RaggioPredefinito = 3f;

        [SerializeField] string idBersaglio;
        [SerializeField] string idDialogo;
        [SerializeField] float raggio = RaggioPredefinito;
        [SerializeField] GestoreMissione gestore;
        [SerializeField] RegistaDialoghi regista;

        public void Imposta(string idBersaglio, string idDialogo, float raggio, GestoreMissione gestore, RegistaDialoghi regista)
        {
            this.idBersaglio = idBersaglio;
            this.idDialogo = idDialogo;
            this.raggio = raggio > 0f ? raggio : RaggioPredefinito;
            this.gestore = gestore;
            this.regista = regista;
        }

        /// <summary>La distanza dai piedi di Lucio, o -1 se l'obiettivo giusto non è attivo o si è troppo lontani.</summary>
        public override float Distanza(Vector3 piedi)
        {
            if (gestore == null || regista == null) return -1f;
            if (!RegoleParlaCon.Attiva(gestore.ObiettivoCorrente, idBersaglio, idDialogo)) return -1f;
            var distanza = Vector3.Distance(piedi, transform.position);
            return distanza <= raggio ? distanza : -1f;
        }

        public override bool Esegui(GameObject lucio) => regista != null && regista.Avvia(idDialogo);
    }
}
