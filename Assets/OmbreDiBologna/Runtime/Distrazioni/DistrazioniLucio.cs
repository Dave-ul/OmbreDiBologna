using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Su Lucio: con G lancia un sasso e con Q getta una manciata di monete verso dove guarda la telecamera (<see cref="VoloLancio"/>),
    /// finché la <see cref="ScortaDistrazioni"/> ne ha; con E taglia la corda dei <see cref="PanniStesi"/> se arriva al gancio. Solo con i
    /// piedi a terra: non appeso, non in acqua, non in un movimento di parkour.
    /// </summary>
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class DistrazioniLucio : MonoBehaviour
    {
        [SerializeField] ConfigDistrazioni config;
        [SerializeField] ComandiGiocatore comandi;
        [Tooltip("Livelli che fermano i lanci: tutto tranne Lucio, le guardie e i popolani.")]
        [SerializeField] LayerMask ostacoli = Physics.DefaultRaycastLayers;
        [SerializeField] Material materialeSasso;
        [SerializeField] Material materialeMonete;
        [Tooltip("Grandezza del sasso e della manciata di monete in volo (m).")]
        [SerializeField] Vector3 formaSasso = new(0.12f, 0.1f, 0.12f);
        [SerializeField] Vector3 formaMonete = new(0.16f, 0.03f, 0.16f);

        ControlloreLucio lucio;
        ScortaDistrazioni scorta;

        public ScortaDistrazioni Scorta => scorta;
        /// <summary>Quante corde ha tagliato, per le prove.</summary>
        public int CordeTagliate { get; private set; }

        public void Imposta(ConfigDistrazioni config, ComandiGiocatore comandi, LayerMask ostacoli, Material sasso, Material monete)
        {
            this.config = config;
            this.comandi = comandi;
            this.ostacoli = ostacoli;
            materialeSasso = sasso;
            materialeMonete = monete;
        }

        void Awake()
        {
            lucio = GetComponent<ControlloreLucio>();
            scorta = new ScortaDistrazioni(config);
        }

        void Update()
        {
            var sasso = comandi.ConsumaSasso();
            var monete = comandi.ConsumaMonete();
            var taglia = comandi.ConsumaInterazione();
            if (!lucio.ATerra || lucio.Fermo) return;
            if (taglia) TagliaCorda();
            if (sasso) Lancia(TipoLancio.Sasso);
            else if (monete) Lancia(TipoLancio.Monete);
        }

        void TagliaCorda()
        {
            foreach (var panni in PanniStesi.Attivi)
            {
                if (!panni.Taglia(transform.position)) continue;
                CordeTagliate++;
                return;
            }
        }

        void Lancia(TipoLancio tipo)
        {
            if (!scorta.Usa(tipo, Time.time)) return;
            var telecamera = lucio.Telecamera;
            var parametri = tipo == TipoLancio.Sasso ? config.Sasso : config.Monete;
            var velocita = VoloLancio.VelocitaIniziale(telecamera.Imbardata, telecamera.Beccheggio, parametri, config);
            var avanti = new Vector3(velocita.x, 0f, velocita.z).normalized;
            var partenza = transform.position + Vector3.up * config.AltezzaLancio + avanti * config.AvantiLancio;
            CreaLanciato(tipo, partenza).Parti(config, tipo, velocita, ostacoli);
        }

        Lanciato CreaLanciato(TipoLancio tipo, Vector3 partenza)
        {
            var sasso = tipo == TipoLancio.Sasso;
            var forma = GameObject.CreatePrimitive(sasso ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
            forma.name = sasso ? "Sasso" : "Monete";
            // Il volo cerca gli urti da sé: il collider della primitiva urterebbe Lucio.
            Destroy(forma.GetComponent<Collider>());
            forma.transform.SetPositionAndRotation(partenza, Quaternion.identity);
            forma.transform.localScale = sasso ? formaSasso : formaMonete;
            var materiale = sasso ? materialeSasso : materialeMonete;
            if (materiale != null) forma.GetComponent<Renderer>().sharedMaterial = materiale;
            return forma.AddComponent<Lanciato>();
        }
    }
}
