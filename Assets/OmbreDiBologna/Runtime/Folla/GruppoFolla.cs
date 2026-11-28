using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Gruppo di popolani: la guida, un <see cref="PercorsoGruppo"/> senza corpo, gira sulle tappe come la ronda di una guardia
    /// (<see cref="RondaGuardia"/>), sosta dove serve (davanti ai banchi) e segue i percorsi calcolati sulla NavMesh; ogni membro va
    /// al suo posto del crocchio (<see cref="FormazioneGruppo"/>). La guida aspetta chi resta indietro, chi è lontano allunga il passo.
    /// </summary>
    public sealed class GruppoFolla : MonoBehaviour
    {
        static readonly Color ColoreGizmo = new(0.9f, 0.75f, 0.3f);
        const float RaggioGizmo = 0.2f;

        [SerializeField] ConfigFolla config;
        [SerializeField] TappaRonda[] tappe;
        [SerializeField] Popolano[] membri;
        [Tooltip("Passo del gruppo (m/s).")]
        [SerializeField, Min(0.1f)] float passo = 1.2f;

        RondaGuardia ronda;
        PercorsoGruppo guida;
        NavMeshPath cammino;
        int tappaDelCammino = -1;
        float imbardata;

        /// <summary>Il punto attorno a cui stanno i membri.</summary>
        public Vector3 Guida => guida?.Posizione ?? transform.position;
        public float Imbardata => imbardata;
        public IReadOnlyList<Popolano> Membri => membri;
        public bool InSosta => ronda?.InSosta ?? false;

        public void Imposta(ConfigFolla config, TappaRonda[] tappe, Popolano[] membri, float passo)
        {
            this.config = config;
            this.tappe = tappe;
            this.membri = membri;
            this.passo = passo;
        }

        void Awake()
        {
            ronda = new RondaGuardia(tappe, config.DistanzaArrivo);
            guida = new PercorsoGruppo(SullaNavMesh(tappe[0].Posizione));
            cammino = new NavMeshPath();
            imbardata = transform.eulerAngles.y;
        }

        void Update()
        {
            var dt = Time.deltaTime;
            // Finito il cammino la guida è arrivata anche se la tappa è fuori dalla NavMesh di qualche centimetro.
            var arrivata = guida.Finito && tappaDelCammino == ronda.Indice;
            ronda.Aggiorna(arrivata ? ronda.Destinazione : guida.Posizione, dt);
            if (!ronda.InSosta) Avanza(dt);
            GuidaMembri();
        }

        void Avanza(float dt)
        {
            if (tappaDelCammino != ronda.Indice) NuovoCammino();
            guida.Avanza(FormazioneGruppo.VelocitaGuida(Ritardo(), passo, config) * dt);
            var voluta = Mathf.Atan2(guida.Direzione.x, guida.Direzione.z) * Mathf.Rad2Deg;
            imbardata = Mathf.MoveTowardsAngle(imbardata, voluta, config.VelocitaRotazioneGruppo * dt);
        }

        void NuovoCammino()
        {
            tappaDelCammino = ronda.Indice;
            var arrivo = SullaNavMesh(ronda.Destinazione);
            if (NavMesh.CalculatePath(guida.Posizione, arrivo, NavMesh.AllAreas, cammino) && cammino.status == NavMeshPathStatus.PathComplete)
                guida.Imposta(cammino.corners);
            else
                guida.Imposta(new[] { arrivo });
        }

        void GuidaMembri()
        {
            var riposo = ronda.InSosta && ronda.Tappa.Orienta ? ronda.Tappa.Imbardata : imbardata;
            for (var i = 0; i < membri.Length; i++)
            {
                if (membri[i] == null) continue;
                var posto = Posto(i);
                var distanza = DistanzaPiana(membri[i].transform.position, posto);
                membri[i].Segui(posto, FormazioneGruppo.VelocitaMembro(distanza, passo, config), riposo);
            }
        }

        /// <summary>Quanto è lontano dal suo posto il membro più indietro.</summary>
        float Ritardo()
        {
            var massimo = 0f;
            for (var i = 0; i < membri.Length; i++)
                if (membri[i] != null) massimo = Mathf.Max(massimo, DistanzaPiana(membri[i].transform.position, Posto(i)));
            return massimo;
        }

        Vector3 Posto(int indice) =>
            FormazioneGruppo.InMondo(guida.Posizione, imbardata, FormazioneGruppo.Posto(indice, membri.Length, config));

        Vector3 SullaNavMesh(Vector3 punto) =>
            NavMesh.SamplePosition(punto, out var colpo, config.RaggioCampionamento, NavMesh.AllAreas) ? colpo.position : punto;

        static float DistanzaPiana(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void OnDrawGizmosSelected()
        {
            if (tappe == null || tappe.Length == 0) return;
            Gizmos.color = ColoreGizmo;
            for (var i = 0; i < tappe.Length; i++) Gizmos.DrawLine(tappe[i].Posizione, tappe[(i + 1) % tappe.Length].Posizione);
            Gizmos.DrawWireSphere(Guida, RaggioGizmo);
        }
    }
}
