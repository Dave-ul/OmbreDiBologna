using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Tiene sui muri tanti bandi quanti ne chiede la notorietà di Lucio (<see cref="AffissioneBandi"/>).</summary>
    public sealed class AlboBandi : MonoBehaviour
    {
        [SerializeField] NotorietaLucio notorieta;
        [SerializeField] Bando[] bandi;

        bool[] affissi;
        float[] strappati;

        public int Affissi => bandi.Count(b => b.Affisso);
        public int Totale => bandi.Length;

        public void Imposta(NotorietaLucio notorieta, Bando[] bandi)
        {
            this.notorieta = notorieta;
            this.bandi = bandi;
        }

        void Awake()
        {
            affissi = new bool[bandi.Length];
            strappati = new float[bandi.Length];
        }

        void LateUpdate()
        {
            if (notorieta == null) return;
            for (var i = 0; i < bandi.Length; i++)
            {
                affissi[i] = bandi[i].Affisso;
                strappati[i] = bandi[i].UltimoStrappo;
            }
            var scelta = AffissioneBandi.Scegli(affissi, strappati, notorieta.BandiDaAffiggere);
            for (var i = 0; i < bandi.Length; i++)
                if (scelta[i] != affissi[i]) bandi[i].Affiggi(scelta[i]);
        }
    }
}
