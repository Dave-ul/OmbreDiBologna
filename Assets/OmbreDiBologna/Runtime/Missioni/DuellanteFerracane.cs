using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Chi para i colpi al posto di una guardia normale. Lo usa solo Ferracane: le altre guardie non hanno un duellante e
    /// si comportano come prima.
    /// </summary>
    public interface IDuellante
    {
        /// <summary>Vero per chi non si coglie alle spalle: l'attacco silenzioso non parte.</summary>
        bool RifiutaFurtivo { get; }

        /// <summary>Vero quando il duello è vinto e il duellante è a terra.</summary>
        bool Abbattuto { get; }

        /// <summary>Un colpo di Lucio: parato, a segno o abbatte.</summary>
        EsitoDuello RiceviColpo(bool contrattacco);

        /// <summary>Lucio ha parato un colpo del duellante: si sbilancia e si apre.</summary>
        void ParataDiLucio();
    }

    /// <summary>
    /// Il capitano Ferracane in scena: una <see cref="Guardia"/> che combatte normalmente, ma i colpi li decide il
    /// <see cref="RegoleDuello"/> (para tutto fuori dall'apertura, si apre quando Lucio para un suo colpo, cade dopo
    /// <see cref="ConfigRitorno.ContrattacchiPerVincerlo"/> contrattacchi e rifiuta l'attacco silenzioso). Vicino a Lucio
    /// lo provoca, così il duello comincia anche se non lo ha ancora visto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DuellanteFerracane : MonoBehaviour, IDuellante
    {
        [SerializeField] ConfigRitorno config;
        [SerializeField] Guardia guardia;

        RegoleDuello regole;
        ControlloreLucio lucio;
        bool provocato;

        public bool RifiutaFurtivo => true;
        public bool Abbattuto => regole != null && regole.Abbattuto;
        public RegoleDuello Regole => regole;
        public int Contrattacchi => regole != null ? regole.Contrattacchi : 0;
        public bool Aperto => regole != null && regole.Aperto;

        public void Imposta(ConfigRitorno configRitorno, Guardia guardiaDelDuello)
        {
            config = configRitorno;
            guardia = guardiaDelDuello;
        }

        void Awake()
        {
            if (config == null)
            {
                Debug.LogError("DuellanteFerracane: manca ConfigRitorno.");
                enabled = false;
                return;
            }
            regole = new RegoleDuello(config);
            if (guardia == null) guardia = GetComponent<Guardia>();
            if (guardia != null) guardia.Duellante = this;
            lucio = FindAnyObjectByType<ControlloreLucio>();
        }

        void Update()
        {
            if (regole == null || guardia == null || guardia.Abbattuta) return;
            regole.Aggiorna(Time.deltaTime);
            Provoca();
        }

        /// <summary>Vicino abbastanza, Ferracane lo chiama a duello: da lì lo caccia e carica i colpi.</summary>
        void Provoca()
        {
            if (provocato || lucio == null || config == null) return;
            var verso = lucio.transform.position - transform.position;
            verso.y = 0f;
            if (verso.sqrMagnitude > config.DistanzaProvocazione * config.DistanzaProvocazione) return;
            provocato = true;
            guardia.Richiama(lucio.transform.position);
        }

        public EsitoDuello RiceviColpo(bool contrattacco) =>
            regole != null ? regole.ColpoDiLucio() : EsitoDuello.Rifiutato;

        public void ParataDiLucio() => regole?.ParataDiLucio();
    }
}
