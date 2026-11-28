using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Torre di osservazione marcata: il pennone con il drappo sta su un angolo della terrazza, e il drappo cambia colore quando
    /// la torre è scoperta. L'oggetto sta sulla cima, girato come la torre; la cima vera è nei dati.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TorreOsservazione : MonoBehaviour
    {
        static readonly List<TorreOsservazione> attive = new();

        [SerializeField] CimaTorre cima;
        [SerializeField] Renderer drappo;
        [SerializeField] Material daScoprire;
        [SerializeField] Material scoperta;

        public static IReadOnlyList<TorreOsservazione> Attive => attive;

        public CimaTorre Cima => cima;

        public void Imposta(CimaTorre cima, Renderer drappo, Material daScoprire, Material scoperta)
        {
            this.cima = cima;
            this.drappo = drappo;
            this.daScoprire = daScoprire;
            this.scoperta = scoperta;
        }

        /// <summary>La cima sotto i piedi, null se non sono in cima a nessuna torre.</summary>
        public static CimaTorre? Sotto(Vector3 piedi, float tolleranzaSotto, float margine)
        {
            foreach (var torre in attive)
                if (torre.cima.Contiene(piedi, tolleranzaSotto, margine))
                    return torre.cima;
            return null;
        }

        public static void SegnaTutte(ScoperteCitta scoperte)
        {
            foreach (var torre in attive) torre.Segna(scoperte.TorreScoperta(torre.cima.Nome));
        }

        public void Segna(bool scoperto)
        {
            if (drappo != null) drappo.sharedMaterial = scoperto ? scoperta : daScoprire;
        }

        void OnEnable() => attive.Add(this);

        void OnDisable() => attive.Remove(this);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(new Vector3(cima.Centro.x, cima.Quota, cima.Centro.y), cima.Raggio);
        }
    }
}
