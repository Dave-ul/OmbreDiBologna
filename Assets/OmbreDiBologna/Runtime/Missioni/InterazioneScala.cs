using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La porta della rocchetta e i pianerottoli della salita a tratti: con E, solo quando le guardie richieste
    /// sono state superate, porta Lucio al punto successivo. Non è una scala continua: è una salita a tratti.
    /// </summary>
    public sealed class InterazioneScala : Interazione
    {
        const float DistanzaMassima = 2.5f;

        [SerializeField] Vector3 destinazione;
        [SerializeField] float imbardata;
        [SerializeField] string[] guardieRichieste = System.Array.Empty<string>();
        [SerializeField] string[] guardieDopo = System.Array.Empty<string>();
        bool usata;

        /// <summary>La porta o il pianerottolo, per il resoconto delle prove.</summary>
        public string Nome => name;

        public void Imposta(Vector3 destinazione, float imbardata, string[] guardieRichieste, string[] guardieDopo = null)
        {
            this.destinazione = destinazione;
            this.imbardata = imbardata;
            this.guardieRichieste = guardieRichieste ?? System.Array.Empty<string>();
            this.guardieDopo = guardieDopo ?? System.Array.Empty<string>();
        }

        /// <summary>Le guardie di questo tratto sono state superate: abbattute o non ancora in scena.</summary>
        public bool Superate()
        {
            foreach (var nome in guardieRichieste)
            {
                var guardia = Guardia.Attive.FirstOrDefault(g => g != null && g.name == nome);
                if (guardia != null && !guardia.Abbattuta) return false;
            }
            return true;
        }

        public override float Distanza(Vector3 piedi)
        {
            if (usata || !Superate()) return -1f;
            var verso = transform.position - piedi;
            if (verso.y < -0.5f || verso.y > DistanzaMassima) return -1f;
            var pianta = new Vector2(verso.x, verso.z).magnitude;
            return pianta <= DistanzaMassima ? pianta : -1f;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (usata || !Superate()) return false;
            var controllore = lucio.GetComponent<ControlloreLucio>();
            if (controllore == null) return false;
            usata = true;
            controllore.PortaA(destinazione, imbardata);
            enabled = false;
            return true;
        }
    }
}
