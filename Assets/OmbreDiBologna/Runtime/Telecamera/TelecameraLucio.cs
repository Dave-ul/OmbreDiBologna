using Unity.Cinemachine;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Porta lo SguardoOrbitale sugli assi della CinemachineOrbitalFollow e alza o abbassa la mira.</summary>
    public sealed class TelecameraLucio : MonoBehaviour
    {
        [SerializeField] ConfigTelecamera config;
        [SerializeField] ComandiGiocatore comandi;
        [SerializeField] CinemachineOrbitalFollow orbita;
        [SerializeField] ControlloreLucio lucio;
        [Tooltip("Punto seguito e inquadrato dalla telecamera, figlio di Lucio.")]
        [SerializeField] Transform mira;

        SguardoOrbitale sguardo;

        /// <summary>Gradi attorno all'asse verticale da cui la telecamera guarda Lucio.</summary>
        public float Imbardata => sguardo.Imbardata;

        public void Imposta(ConfigTelecamera config, ComandiGiocatore comandi, CinemachineOrbitalFollow orbita,
            ControlloreLucio lucio, Transform mira)
        {
            this.config = config;
            this.comandi = comandi;
            this.orbita = orbita;
            this.lucio = lucio;
            this.mira = mira;
        }

        void Awake() => sguardo = new SguardoOrbitale(config);

        void Update()
        {
            sguardo.Ruota(comandi.SguardoMouse, comandi.SguardoStick, Time.deltaTime);
            orbita.HorizontalAxis.Value = sguardo.Imbardata;
            orbita.VerticalAxis.Value = sguardo.Beccheggio;
            mira.localPosition = Vector3.up * (lucio.AltezzaCorpo - config.AbbassamentoMira);
        }
    }
}
