using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il cantastorie sulla sua panca: pagato con E, canta un'altra storia per <see cref="ConfigNotorieta.DurataCanto"/> secondi e la
    /// notorietà di Lucio cala; mentre canta il gesto lo fa l'animazione (Racconta, vedi <see cref="AnimaPersonaggio"/>) e
    /// non prende altri soldi.
    /// </summary>
    public sealed class Cantastorie : Interazione
    {
        /// <summary>Dislivello massimo tra i piedi di Lucio e quelli del cantastorie, che sta sulla panca (m).</summary>
        const float Dislivello = 1f;

        [SerializeField] ConfigNotorieta config;

        float cantaFinoA = float.NegativeInfinity;

        public bool Canta => Time.time < cantaFinoA;
        /// <summary>Quante volte l'hanno pagato, per le prove.</summary>
        public int Pagato { get; private set; }

        public void Imposta(ConfigNotorieta config) => this.config = config;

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
    }
}
