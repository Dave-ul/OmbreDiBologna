using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Panni stesi su una corda tra due case, legata a un gancio sul muro ad altezza di mano. Tagliata (<see cref="CordaPanni"/>), corda e
    /// panni cadono; a terra il rumore è una distrazione, e il mucchio (collider e <see cref="NavMeshObstacle"/> che scava la NavMesh)
    /// chiude il vicolo alle guardie. È basso perché Lucio lo scavalchi in corsa libera. Tagliare la corda davanti a una guardia è un reato.
    /// </summary>
    public sealed class PanniStesi : Interazione
    {
        static readonly List<PanniStesi> attivi = new();

        [SerializeField] ConfigDistrazioni config;
        [SerializeField] Transform capoA;
        [SerializeField] Transform capoB;
        [SerializeField] Transform gancio;
        [Tooltip("La corda e i panni appesi: scendono insieme durante la caduta.")]
        [SerializeField] Transform appesi;
        [Tooltip("Il mucchio a terra, spento finché la corda è tesa.")]
        [SerializeField] GameObject mucchio;
        [SerializeField] float terra;

        CordaPanni corda;
        Vector3 partenzaAppesi;

        public static IReadOnlyList<PanniStesi> Attivi => attivi;
        public StatoPanni Stato => corda?.Stato ?? StatoPanni.Tesa;
        public Vector3 Gancio => gancio.position;

        public void Imposta(ConfigDistrazioni config, Transform capoA, Transform capoB, Transform gancio, Transform appesi, GameObject mucchio,
            float terra)
        {
            this.config = config;
            this.capoA = capoA;
            this.capoB = capoB;
            this.gancio = gancio;
            this.appesi = appesi;
            this.mucchio = mucchio;
            this.terra = terra;
        }

        void Awake()
        {
            corda = new CordaPanni(config);
            partenzaAppesi = appesi.position;
            mucchio.SetActive(false);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            attivi.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            attivi.Remove(this);
        }

        public override float Distanza(Vector3 piedi)
        {
            if (!PuoTagliare(piedi)) return -1f;
            var verso = gancio.position - piedi;
            return new Vector2(verso.x, verso.z).magnitude;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (!Taglia(lucio.transform.position)) return false;
            if (lucio.TryGetComponent<NotorietaLucio>(out var notorieta)) notorieta.Segnala(Reato.TaglioPanni);
            return true;
        }

        public bool PuoTagliare(Vector3 piedi) => corda.PuoTagliare(piedi, gancio.position);

        /// <summary>Taglia la corda se Lucio arriva al gancio.</summary>
        public bool Taglia(Vector3 piedi) => corda.PuoTagliare(piedi, gancio.position) && corda.Taglia();

        void Update()
        {
            if (corda.Stato != StatoPanni.InCaduta) return;
            var aTerra = corda.Aggiorna(Time.deltaTime);
            var discesa = partenzaAppesi.y - terra - config.AltezzaMucchio * 0.5f;
            appesi.position = partenzaAppesi + Vector3.down * (discesa * corda.Caduta);
            if (aTerra) Atterra();
        }

        /// <summary>Prima il rumore, poi il mucchio: altrimenti il mucchio stesso farebbe da muro tra il rumore e le guardie.</summary>
        void Atterra()
        {
            var forma = CordaPanni.Mucchio(capoA.position, capoB.position, terra, config);
            CanaleRumori.Emetti(new Rumore { Posizione = forma.Centro, Raggio = config.RaggioRumorePanni, Distrazione = true });
            appesi.gameObject.SetActive(false);
            mucchio.SetActive(true);
        }
    }
}
