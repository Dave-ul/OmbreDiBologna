using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una cosa che Lucio fa con E quando ci arriva: tagliare la corda dei panni, strappare un bando, pagare il cantastorie.
    /// <see cref="InterazioniLucio"/> sceglie la più vicina tra quelle che si raggiungono.
    /// </summary>
    public abstract class Interazione : MonoBehaviour
    {
        static readonly List<Interazione> disponibili = new();

        public static IReadOnlyList<Interazione> Disponibili => disponibili;

        protected virtual void OnEnable() => disponibili.Add(this);

        protected virtual void OnDisable() => disponibili.Remove(this);

        /// <summary>Quanto è lontana dai piedi di Lucio, o -1 se da lì non si fa.</summary>
        public abstract float Distanza(Vector3 piedi);

        /// <summary>La fa; falso se non è riuscita.</summary>
        public abstract bool Esegui(GameObject lucio);
    }
}
