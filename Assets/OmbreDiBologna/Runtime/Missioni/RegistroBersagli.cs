using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I bersagli delle missioni presenti nella scena, per id. Si registrano da soli in OnEnable e si tolgono in OnDisable;
    /// un oggetto distrutto esce dalla lista alla prima ricerca. Per le prove c'è <see cref="Svuota"/>.
    /// </summary>
    public static class RegistroBersagli
    {
        static readonly List<IBersaglioMissione> bersagli = new();

        public static IReadOnlyList<IBersaglioMissione> Tutti
        {
            get
            {
                Pulisci();
                return bersagli;
            }
        }

        public static void Registra(IBersaglioMissione bersaglio)
        {
            if (bersaglio == null || bersagli.Contains(bersaglio)) return;
            bersagli.Add(bersaglio);
        }

        public static void Dimentica(IBersaglioMissione bersaglio) => bersagli.Remove(bersaglio);

        /// <summary>Il bersaglio con quell'id, o null; gli id vuoti non si cercano.</summary>
        public static IBersaglioMissione Trova(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            Pulisci();
            foreach (var bersaglio in bersagli)
                if (string.Equals(bersaglio.Id, id, StringComparison.Ordinal)) return bersaglio;
            return null;
        }

        /// <summary>Vero se un personaggio della scena vede Lucio in questo fotogramma.</summary>
        public static bool QualcunoVedeLucio()
        {
            Pulisci();
            foreach (var bersaglio in bersagli)
                if (bersaglio.VedeLucio) return true;
            return false;
        }

        /// <summary>Per le prove: dimentica tutto.</summary>
        public static void Svuota() => bersagli.Clear();

        /// <summary>Gli oggetti Unity distrutti restano nella lista come riferimenti finti: si scartano.</summary>
        static void Pulisci() => bersagli.RemoveAll(b => b == null || b is UnityEngine.Object oggetto && oggetto == null);
    }
}
