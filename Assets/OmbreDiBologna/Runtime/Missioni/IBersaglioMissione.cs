using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un bersaglio di missione in scena: un luogo fermo (<see cref="LuogoMissione"/>) o un personaggio che cammina
    /// (<see cref="PersonaggioMissione"/>). L'id è quello scritto nei dati della missione.
    /// </summary>
    public interface IBersaglioMissione
    {
        string Id { get; }
        Vector3 Posizione { get; }
        /// <summary>Falso quando il bersaglio è stato abbattuto.</summary>
        bool Vivo { get; }
        /// <summary>Vero quando un personaggio ha finito le sue tappe; un luogo è sempre arrivato.</summary>
        bool Arrivato { get; }
        /// <summary>Vero se questo personaggio vede Lucio in questo fotogramma (i nascondigli lo fermano).</summary>
        bool VedeLucio { get; }
    }
}
