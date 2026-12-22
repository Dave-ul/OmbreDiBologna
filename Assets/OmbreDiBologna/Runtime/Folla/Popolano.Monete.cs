using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Monete gettate: il popolano richiamato lascia il gruppo, corre al suo posto attorno alle monete (<see cref="RichiamoMonete"/>),
    /// si china a raccoglierle e poi torna al gruppo, che intanto lo aspetta (<see cref="GruppoFolla"/> rallenta per chi resta indietro).
    /// </summary>
    public sealed partial class Popolano
    {
        /// <summary>Secondi per chinarsi o rialzarsi del tutto.</summary>
        const float RitmoChinarsi = 0.5f;

        ConfigDistrazioni configMonete;
        RaccoltaMonete raccolta;
        Vector3 postoMonete;
        Vector3 monete;
        float abbassamento;

        /// <summary>Corre alle monete o le sta raccogliendo: il gruppo non lo guida.</summary>
        public bool Attratto => raccolta != null;
        public FaseRaccolta FaseMonete => raccolta?.Fase ?? FaseRaccolta.Finita;
        /// <summary>Quanto è chinato a raccogliere, da 0 in piedi a 1 abbassato del tutto.</summary>
        public float ProgressoChinarsi => configMonete != null && configMonete.AbbassamentoRaccolta > 0f
            ? Mathf.Clamp01(abbassamento / configMonete.AbbassamentoRaccolta)
            : 0f;

        /// <summary>Lo manda a <paramref name="posto"/>, attorno alle <paramref name="monete"/>. Chi le sta già raccogliendo non cambia.</summary>
        public bool Richiama(Vector3 posto, Vector3 monete, ConfigDistrazioni config)
        {
            if (Attratto || agente == null || !agente.isOnNavMesh) return false;
            configMonete = config;
            raccolta = new RaccoltaMonete(config);
            postoMonete = posto;
            this.monete = monete;
            agente.speed = config.VelocitaRichiamo;
            var arrivo = NavMesh.SamplePosition(posto, out var colpo, this.config.RaggioCampionamento, NavMesh.AllAreas) ? colpo.position : posto;
            agente.SetDestination(arrivo);
            destinazione = Vector3.positiveInfinity;
            return true;
        }

        void AggiornaRaccolta(float dt)
        {
            var bersaglio = raccolta?.Fase == FaseRaccolta.Raccoglie ? configMonete.AbbassamentoRaccolta : 0f;
            var velocita = configMonete != null ? configMonete.AbbassamentoRaccolta / RitmoChinarsi : 0f;
            abbassamento = Mathf.MoveTowards(abbassamento, bersaglio, velocita * dt);
            if (raccolta == null) return;
            var verso = postoMonete - transform.position;
            verso.y = 0f;
            var fase = raccolta.Aggiorna(verso.magnitude, dt);
            if (fase == FaseRaccolta.Raccoglie)
            {
                var alleMonete = monete - transform.position;
                if (alleMonete.sqrMagnitude > 0f) imbardataRiposo = Mathf.Atan2(alleMonete.x, alleMonete.z) * Mathf.Rad2Deg;
            }
            else if (fase == FaseRaccolta.Finita)
            {
                // Il prossimo Segui del gruppo lo rimanda al suo posto.
                raccolta = null;
                destinazione = Vector3.positiveInfinity;
            }
        }
    }
}
