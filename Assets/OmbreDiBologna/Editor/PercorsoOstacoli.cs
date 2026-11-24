using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Fila di ostacoli bassi verso +X: muretti e una staccionata da volteggiare, un cassone su cui salire
    /// e un muro troppo alto, da prendere al bordo con un salto.
    /// </summary>
    public static class PercorsoOstacoli
    {
        const float CentroZ = -24f;
        const float Larghezza = 3f;

        /// <summary>Ostacoli in fila: centro lungo X, altezza, spessore lungo X.</summary>
        static readonly Vector3[] Muretti =
        {
            new(-26f, 0.5f, 0.3f),
            new(-20f, 0.8f, 0.4f),
            new(-14f, 1.1f, 0.5f),
            new(-2f, 1f, 3f),
            new(6f, 1.6f, 0.5f),
        };

        static readonly Vector3 Staccionata = new(-8f, 1f, 0.15f);

        public static void Crea(Transform radice, Material pietra, Material legno)
        {
            var gruppo = Gruppo("Percorso degli ostacoli", radice);
            foreach (var muretto in Muretti) Ostacolo(NomeDi(muretto), gruppo, muretto, pietra);
            Ostacolo($"Staccionata {Staccionata.y} m", gruppo, Staccionata, legno);
        }

        static string NomeDi(Vector3 muretto) =>
            muretto.z > 1f ? $"Cassone {muretto.y} m" : $"Muretto {muretto.y} m";

        static void Ostacolo(string nome, Transform genitore, Vector3 ostacolo, Material materiale) =>
            Appoggiato(nome, genitore, new Vector3(ostacolo.x, 0f, CentroZ), new Vector3(ostacolo.z, ostacolo.y, Larghezza), materiale);
    }
}
