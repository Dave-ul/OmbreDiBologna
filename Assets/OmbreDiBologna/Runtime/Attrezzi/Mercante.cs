using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il mercante di attrezzi: pagato con E, riempie la <see cref="ScortaAttrezzi"/> di Lucio con la <see cref="Bottega"/>
    /// spendendo dalla sua borsa. Se non c'è niente da comprare o non bastano i soldi non fa niente.
    /// </summary>
    public sealed class Mercante : Interazione
    {
        /// <summary>Dislivello massimo tra i piedi di Lucio e quelli del mercante (m).</summary>
        const float Dislivello = 1f;

        [SerializeField] ConfigAttrezzi config;

        public int Ricariche { get; private set; }
        public int UltimiAggiunti { get; private set; }
        public int UltimiSpesi { get; private set; }
        public int UltimoCosto { get; private set; }

        public void Imposta(ConfigAttrezzi config) => this.config = config;

        public override float Distanza(Vector3 piedi)
        {
            var verso = transform.position - piedi;
            if (Mathf.Abs(verso.y) > Dislivello) return -1f;
            var pianta = new Vector2(verso.x, verso.z).magnitude;
            return pianta <= config.DistanzaMercante ? pianta : -1f;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (!lucio.TryGetComponent<AttrezziLucio>(out var attrezzi) || !lucio.TryGetComponent<NotorietaLucio>(out var notorieta))
                return false;
            UltimoCosto = Bottega.CostoRicarica(attrezzi.Scorta, config);
            if (UltimoCosto <= 0) return false;
            var aggiunti = Bottega.Ricarica(attrezzi.Scorta, notorieta.Soldi, config, out var spesi);
            if (aggiunti <= 0 || !notorieta.Spendi(spesi)) return false;
            Ricariche++;
            UltimiAggiunti = aggiunti;
            UltimiSpesi = spesi;
            return true;
        }
    }
}
