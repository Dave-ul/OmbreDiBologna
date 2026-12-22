using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Su Lucio: 1/2/3 e la rotella girano la <see cref="RuotaAttrezzi"/>, V usa l'attrezzo scelto se la
    /// <see cref="ScortaAttrezzi"/> lo permette. I coltelli partono anche in aria, la bomba di fumo solo con i piedi a terra;
    /// il rampino arriva col passo 3.
    /// </summary>
    [RequireComponent(typeof(ControlloreLucio))]
    public sealed class AttrezziLucio : MonoBehaviour
    {
        [SerializeField] ConfigAttrezzi config;
        [SerializeField] ComandiGiocatore comandi;
        [Tooltip("Livelli che fermano i lanci: tutto tranne Lucio, le guardie e i popolani.")]
        [SerializeField] LayerMask ostacoli = Physics.DefaultRaycastLayers;
        [SerializeField] Material materialeColtello;
        [SerializeField] Material materialeFumo;

        ControlloreLucio lucio;
        NotorietaLucio notorieta;
        float istanteUltimoLancio = float.NegativeInfinity;

        public float TempoDaUltimoLancio =>
            float.IsNegativeInfinity(istanteUltimoLancio) ? float.PositiveInfinity : Time.time - istanteUltimoLancio;
        public RuotaAttrezzi Ruota { get; } = new();
        public ScortaAttrezzi Scorta { get; private set; }
        public ConfigAttrezzi Config => config;
        /// <summary>L'ultimo attrezzo usato, per le prove.</summary>
        public string UltimoUso { get; private set; } = "";
        public int Usi { get; private set; }

        public void Imposta(ConfigAttrezzi config, ComandiGiocatore comandi, LayerMask ostacoli, Material coltello, Material fumo)
        {
            this.config = config;
            this.comandi = comandi;
            this.ostacoli = ostacoli;
            materialeColtello = coltello;
            materialeFumo = fumo;
        }

        void Awake()
        {
            lucio = GetComponent<ControlloreLucio>();
            Scorta = new ScortaAttrezzi(config);
            TryGetComponent(out notorieta);
        }

        void Update()
        {
            if (Scorta == null) return;
            ApplicaScelte();
            if (!comandi.ConsumaUsoAttrezzo()) return;
            var tipo = Ruota.Scelto;
            if (!PuoUsare(tipo)) return;
            if (tipo == TipoAttrezzo.Rampino)
            {
                // La scorta scala solo se il bordo è stato agganciato davvero.
                if (!lucio.LanciaRampino(DirezioneDelColtello())) return;
                Scorta.Usa(tipo, Time.time);
            }
            else
            {
                if (!Scorta.Usa(tipo, Time.time)) return;
                if (tipo == TipoAttrezzo.Coltelli) LanciaColtello();
                else LasciaFumo();
            }
            istanteUltimoLancio = Time.time;
            Usi++;
            UltimoUso = tipo.ToString();
        }

        /// <summary>Legge la ruota anche mentre Lucio non può usare niente: la scelta non si perde.</summary>
        void ApplicaScelte()
        {
            var scelta = comandi.ConsumaSceltaAttrezzo();
            if (scelta >= 0) Ruota.Scegli(scelta);
            var giro = comandi.ConsumaScorrimento();
            if (giro > 0) Ruota.Successivo();
            else if (giro < 0) Ruota.Precedente();
        }

        bool PuoUsare(TipoAttrezzo tipo)
        {
            if (lucio.Fermo || lucio.InAttaccoFurtivo) return false;
            return tipo != TipoAttrezzo.Fumo || lucio.ATerra;
        }

        void LanciaColtello()
        {
            var velocita = VoloColtello.VelocitaIniziale(DirezioneDelColtello(), config);
            if (velocita.sqrMagnitude < Mathf.Epsilon) return;
            var forma = GameObject.CreatePrimitive(PrimitiveType.Cube);
            forma.name = "Coltello";
            // Il volo cerca gli urti da sé: il collider della primitiva urterebbe Lucio.
            Destroy(forma.GetComponent<Collider>());
            forma.transform.SetPositionAndRotation(Partenza(velocita), Quaternion.LookRotation(velocita));
            forma.transform.localScale = new Vector3(0.04f, 0.04f, 0.3f);
            if (materialeColtello != null) forma.GetComponent<Renderer>().sharedMaterial = materialeColtello;
            forma.AddComponent<ColtelloLanciato>().Parti(config, velocita, ostacoli, notorieta);
        }

        void LasciaFumo()
        {
            var beccheggio = lucio.Telecamera != null ? lucio.Telecamera.Beccheggio : 0f;
            var velocita = LancioBomba.VelocitaIniziale(Imbardata, beccheggio, config);
            var forma = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            forma.name = "Bomba di fumo";
            Destroy(forma.GetComponent<Collider>());
            forma.transform.SetPositionAndRotation(Partenza(velocita), Quaternion.identity);
            forma.transform.localScale = Vector3.one * 0.12f;
            if (materialeFumo != null) forma.GetComponent<Renderer>().sharedMaterial = materialeFumo;
            forma.AddComponent<BombaFumo>().Parti(config, velocita, ostacoli, materialeFumo);
        }

        /// <summary>Verso dove guarda la telecamera, beccheggio compreso: più è alta, più il tiro scende.</summary>
        Vector3 DirezioneDelColtello()
        {
            var beccheggio = lucio.Telecamera != null ? lucio.Telecamera.Beccheggio : 0f;
            return Quaternion.Euler(beccheggio, Imbardata, 0f) * Vector3.forward;
        }

        float Imbardata => lucio.Telecamera != null ? lucio.Telecamera.Imbardata : transform.eulerAngles.y;

        Vector3 Partenza(Vector3 direzione)
        {
            var avanti = new Vector3(direzione.x, 0f, direzione.z);
            if (avanti.sqrMagnitude > Mathf.Epsilon) avanti.Normalize();
            return transform.position + Vector3.up * config.AltezzaLancio + avanti * config.AvantiLancio;
        }
    }
}
