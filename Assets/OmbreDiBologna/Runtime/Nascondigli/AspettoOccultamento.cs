using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Finché manca l'HUD (prompt 5.1) dice al giocatore che Lucio è nascosto: scurisce le parti della figura verso
    /// <see cref="ConfigOccultamento.ColoreNascosto"/> con un MaterialPropertyBlock, senza toccare i materiali condivisi.
    /// </summary>
    public sealed class AspettoOccultamento : MonoBehaviour
    {
        static readonly int ColoreBase = Shader.PropertyToID("_BaseColor");

        [SerializeField] ControlloreLucio lucio;
        [SerializeField] ConfigOccultamento config;
        [SerializeField] Renderer[] parti;

        Color[] originali;
        MaterialPropertyBlock blocco;
        bool scurito;

        public void Imposta(ControlloreLucio lucio, ConfigOccultamento config, Renderer[] parti)
        {
            this.lucio = lucio;
            this.config = config;
            this.parti = parti;
        }

        void Awake()
        {
            blocco = new MaterialPropertyBlock();
            originali = new Color[parti.Length];
            for (var i = 0; i < parti.Length; i++) originali[i] = parti[i].sharedMaterial.GetColor(ColoreBase);
        }

        void LateUpdate()
        {
            if (lucio == null || config == null || lucio.Nascosto == scurito) return;
            scurito = lucio.Nascosto;
            for (var i = 0; i < parti.Length; i++)
            {
                var colore = scurito ? Color.Lerp(originali[i], config.ColoreNascosto, config.IntensitaNascosto) : originali[i];
                parti[i].GetPropertyBlock(blocco);
                blocco.SetColor(ColoreBase, colore);
                parti[i].SetPropertyBlock(blocco);
            }
        }
    }
}
