using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Gli attrezzi di Lucio in scena, uguali nella piazza delle guardie e in Bologna 1506.</summary>
    public static class AttrezziScena
    {
        static readonly Color ColoreFumo = new(0.4f, 0.4f, 0.42f, 0.55f);

        public static AttrezziLucio Monta(ControlloreLucio lucio, ConfigAttrezzi config, LayerMask ostacoli)
        {
            var coltello = MaterialiPalestra.TintaUnita("Attrezzi_Coltello", MaterialiPalestra.Ferro);
            var fumo = MaterialiPalestra.Trasparente("Attrezzi_Fumo", ColoreFumo);
            var attrezzi = lucio.gameObject.AddComponent<AttrezziLucio>();
            attrezzi.Imposta(config, lucio.GetComponent<ComandiGiocatore>(), ostacoli, coltello, fumo);
            var corda = MaterialiPalestra.TintaUnita("Attrezzi_Corda", MaterialiPalestra.Legno);
            lucio.ImpostaRampino(config, ostacoli, corda);
            return attrezzi;
        }
    }
}
