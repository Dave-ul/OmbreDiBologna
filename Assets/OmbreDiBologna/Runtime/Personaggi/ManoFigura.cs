using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Attacca un'arma alla mano destra vera della figura (osso <c>hand_r</c>), orientata in modo che la lama (asse +Z
    /// dell'arma, come la fa <c>ArmiCombattimento.CreaArma</c>) esca dal pugno dalla parte del pollice (asse +Z dell'osso), come nelle clip di spada di Quaternius. Per il passo B delle animazioni:
    /// l'arma resta figlia dell'osso e segue lo scheletro.
    /// </summary>
    public static class ManoFigura
    {
        /// <summary>Nome dell'osso della mano destra nello scheletro Quaternius.</summary>
        public const string NomeOssoMano = "hand_r";
        /// <summary>Il centro del pugno: dal polso verso le dita e verso il palmo (m, scalati dalla figura).</summary>
        public const float ScostamentoPugno = 0.08f;
        public const float ScostamentoPalmo = 0.03f;

        /// <summary>Trova l'osso della mano destra dentro <paramref name="figura"/> (anche sotto "Corpo").</summary>
        public static Transform TrovaMano(Transform figura)
        {
            if (figura == null) return null;
            foreach (var t in figura.GetComponentsInChildren<Transform>(true))
                if (t.name == NomeOssoMano) return t;
            return null;
        }

        /// <summary>
        /// Mette <paramref name="arma"/> sotto l'osso della mano destra di <paramref name="figura"/>, con la lama (+Z)
        /// dalla parte del pollice. Falso se la mano non c'è.
        /// </summary>
        public static bool Attacca(Transform arma, Transform figura)
        {
            if (arma == null) return false;
            var mano = TrovaMano(figura);
            if (mano == null) return false;
            var scala = Mathf.Max(0.01f, figura.lossyScale.y);
            arma.SetParent(mano, true);
            arma.position = mano.position + (mano.up * ScostamentoPugno + mano.right * ScostamentoPalmo) * scala;
            arma.rotation = mano.rotation;
            return true;
        }
    }
}
