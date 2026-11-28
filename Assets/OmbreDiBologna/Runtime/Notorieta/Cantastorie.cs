using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il cantastorie sulla sua panca: pagato con E, canta un'altra storia per <see cref="ConfigNotorieta.DurataCanto"/> secondi e la
    /// notorietà di Lucio cala; mentre canta alza e abbassa il braccio e non prende altri soldi.
    /// </summary>
    public sealed class Cantastorie : Interazione
    {
        /// <summary>Dislivello massimo tra i piedi di Lucio e quelli del cantastorie, che sta sulla panca (m).</summary>
        const float Dislivello = 1f;
        const float DuePi = Mathf.PI * 2f;

        [SerializeField] ConfigNotorieta config;
        [Tooltip("Il perno della spalla che gesticola.")]
        [SerializeField] Transform braccio;

        float cantaFinoA = float.NegativeInfinity;
        Quaternion riposo;

        public bool Canta => Time.time < cantaFinoA;
        /// <summary>Quante volte l'hanno pagato, per le prove.</summary>
        public int Pagato { get; private set; }

        public void Imposta(ConfigNotorieta config, Transform braccio)
        {
            this.config = config;
            this.braccio = braccio;
        }

        void Awake()
        {
            if (braccio != null) riposo = braccio.localRotation;
        }

        public override float Distanza(Vector3 piedi)
        {
            if (Canta) return -1f;
            var verso = transform.position - piedi;
            if (Mathf.Abs(verso.y) > Dislivello) return -1f;
            var pianta = new Vector2(verso.x, verso.z).magnitude;
            return pianta <= config.DistanzaCantastorie ? pianta : -1f;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (Canta || !lucio.TryGetComponent<NotorietaLucio>(out var notorieta) || !notorieta.PagaCantastorie()) return false;
            cantaFinoA = Time.time + config.DurataCanto;
            Pagato++;
            return true;
        }

        void Update()
        {
            if (braccio == null) return;
            // Un angolo negativo attorno a X porta avanti il braccio che pende.
            var alzato = Canta ? config.AmpiezzaGesto * (0.5f + 0.5f * Mathf.Sin(Time.time * config.GestiAlSecondo * DuePi)) : 0f;
            braccio.localRotation = riposo * Quaternion.Euler(-alzato, 0f, 0f);
        }
    }
}
