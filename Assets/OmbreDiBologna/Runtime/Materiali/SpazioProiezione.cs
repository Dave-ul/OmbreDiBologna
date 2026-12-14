using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Lo spazio in cui si proiettano le coordinate di un pezzo della città. Le case sono ruotate verso la loro strada:
    /// proiettare nello spazio dell'isolato stira i mattoni fino al 41% su una via a 45 gradi, perciò si proietta nello
    /// spazio del "corpo" che contiene il pezzo (la casa, il muro, la torre), con la sua scala. Un pezzo figlio diretto
    /// dell'isolato usa il pezzo stesso, senza la sua scala.
    /// </summary>
    public static class SpazioProiezione
    {
        /// <summary>La matrice che porta i vertici del pezzo nello spazio della proiezione.</summary>
        public static Matrix4x4 Matrice(Transform isolato, Transform pezzo)
        {
            if (isolato == null) throw new ArgumentException("Serve l'isolato.", nameof(isolato));
            if (pezzo == null) throw new ArgumentException("Serve il pezzo.", nameof(pezzo));
            var corpo = Corpo(isolato, pezzo);
            if (corpo == null)
                return isolato.worldToLocalMatrix * Matrix4x4.TRS(pezzo.position, pezzo.rotation, Vector3.one);
            return corpo.worldToLocalMatrix * pezzo.localToWorldMatrix;
        }

        /// <summary>
        /// La matrice per una primitiva (un cubo scalato): la sua scala è la misura vera del pezzo, quindi entra nella
        /// proiezione anche quando è figlia diretta dell'isolato. Senza, il corpo di un mulino da 8 m si proietta come un
        /// cubo da 1 m e i mattoni diventano giganti.
        /// </summary>
        public static Matrix4x4 MatricePrimitiva(Transform isolato, Transform pezzo)
        {
            if (isolato == null) throw new ArgumentException("Serve l'isolato.", nameof(isolato));
            if (pezzo == null) throw new ArgumentException("Serve il pezzo.", nameof(pezzo));
            var corpo = Corpo(isolato, pezzo);
            return (corpo != null ? corpo.worldToLocalMatrix : isolato.worldToLocalMatrix) * pezzo.localToWorldMatrix;
        }

        /// <summary>Il figlio diretto dell'isolato che contiene il pezzo; null se il pezzo è già figlio diretto.</summary>
        public static Transform Corpo(Transform isolato, Transform pezzo)
        {
            var t = pezzo.parent;
            while (t != null && t != isolato && t.parent != isolato) t = t.parent;
            return t == null || t == isolato ? null : t;
        }
    }
}
