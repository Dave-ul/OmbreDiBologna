using System;
using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>Quali scene dei quartieri caricare, date quelle già aperte.</summary>
    public static class PianoCaricamento
    {
        /// <summary>Le scene richieste non ancora caricate, nell'ordine dato e senza doppioni.</summary>
        public static IReadOnlyList<string> DaCaricare(IReadOnlyList<string> richieste, IEnumerable<string> caricate)
        {
            if (richieste == null) throw new ArgumentNullException(nameof(richieste));
            if (caricate == null) throw new ArgumentNullException(nameof(caricate));
            if (richieste.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("Nome di scena vuoto.", nameof(richieste));
            var aperte = new HashSet<string>(caricate);
            return richieste.Where(aperte.Add).ToList();
        }
    }
}
