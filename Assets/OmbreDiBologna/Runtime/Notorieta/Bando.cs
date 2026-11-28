using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un bando con la descrizione di Lucio, su un muro. Lo affigge l'<see cref="AlboBandi"/> secondo la notorietà; con E Lucio lo
    /// strappa se ci arriva da terra: senza testimoni la notorietà cala, davanti a una guardia è un reato.
    /// </summary>
    public sealed class Bando : Interazione
    {
        [SerializeField] ConfigNotorieta config;
        [Tooltip("Il foglio sul muro, acceso solo quando il bando è affisso.")]
        [SerializeField] GameObject foglio;

        public bool Affisso { get; private set; }
        /// <summary>Secondi di gioco dell'ultimo strappo; meno infinito se mai.</summary>
        public float UltimoStrappo { get; private set; } = float.NegativeInfinity;

        public void Imposta(ConfigNotorieta config, GameObject foglio)
        {
            this.config = config;
            this.foglio = foglio;
        }

        void Awake() => Affiggi(false);

        public void Affiggi(bool affisso)
        {
            Affisso = affisso;
            foglio.SetActive(affisso);
        }

        public override float Distanza(Vector3 piedi)
        {
            if (!Affisso) return -1f;
            var verso = transform.position - piedi;
            if (verso.y < 0f || verso.y > config.SottoIlBando) return -1f;
            var pianta = new Vector2(verso.x, verso.z).magnitude;
            return pianta <= config.DistanzaBando ? pianta : -1f;
        }

        public override bool Esegui(GameObject lucio)
        {
            if (!Affisso || !lucio.TryGetComponent<NotorietaLucio>(out var notorieta)) return false;
            notorieta.StrappaBando();
            Affiggi(false);
            UltimoStrappo = Time.time;
            return true;
        }
    }
}
