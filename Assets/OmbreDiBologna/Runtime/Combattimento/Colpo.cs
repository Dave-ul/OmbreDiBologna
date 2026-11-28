using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Geometria di un colpo in pianta: dove guarda chi colpisce, cosa ha davanti e cosa raggiunge.</summary>
    public static class Colpo
    {
        /// <summary>Distanza in pianta sotto cui due punti sono lo stesso punto (m).</summary>
        public const float Coincidenza = 0.001f;

        /// <summary>Arco che vale come tutto il giro (gradi).</summary>
        public const float GiroTondo = 360f;

        /// <summary>Sui bordi degli archi, delle portate e dei dislivelli, per non perderli per un arrotondamento.</summary>
        const float MargineBordo = 1e-3f;

        /// <summary>Imbardata in pianta per guardare da <paramref name="da"/> verso <paramref name="a"/>; 0 se coincidono in pianta.</summary>
        public static float ImbardataVerso(Vector3 da, Vector3 a)
        {
            var dx = a.x - da.x;
            var dz = a.z - da.z;
            if (dx * dx + dz * dz < Coincidenza * Coincidenza) return 0f;
            return Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
        }

        /// <summary>Distanza in pianta fra due punti (m).</summary>
        public static float DistanzaInPianta(Vector3 da, Vector3 a)
        {
            var dx = a.x - da.x;
            var dz = a.z - da.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Vero se <paramref name="punto"/> sta nell'arco di <paramref name="angolo"/> gradi davanti a chi guarda a <paramref name="imbardata"/>.</summary>
        public static bool DiFronte(Vector3 da, float imbardata, Vector3 punto, float angolo)
        {
            if (angolo >= GiroTondo) return true;
            if (DistanzaInPianta(da, punto) < Coincidenza) return true;
            var scarto = Mathf.Abs(Mathf.DeltaAngle(imbardata, ImbardataVerso(da, punto)));
            return scarto <= angolo * 0.5f + MargineBordo;
        }

        /// <summary>Vero se il bersaglio è entro portata, davanti e non troppo sopra o sotto.</summary>
        public static bool Raggiunge(Vector3 da, float imbardata, Vector3 bersaglio, float portata, float angolo, float dislivelloMassimo) =>
            DistanzaInPianta(da, bersaglio) <= portata + MargineBordo
            && Mathf.Abs(bersaglio.y - da.y) <= dislivelloMassimo + MargineBordo
            && DiFronte(da, imbardata, bersaglio, angolo);
    }

    /// <summary>Quale bersaglio si prende quando si attacca o si para: il più vicino dentro l'arco della mira.</summary>
    public static class SceltaBersaglio
    {
        /// <summary>Nessun bersaglio scelto.</summary>
        public const int Nessuno = -1;

        /// <summary>Distanze che differiscono meno di tanto valgono uguali e decide la mira (m).</summary>
        const float ParitaDistanza = 0.01f;

        /// <summary>L'indice del bersaglio più vicino dentro raggio, dislivello e arco; <see cref="Nessuno"/> se non ce n'è.</summary>
        public static int Scegli(Vector3 da, float imbardataMira, IReadOnlyList<Vector3> bersagli, float raggio, float angolo,
            float dislivelloMassimo)
        {
            if (bersagli == null) return Nessuno;
            var scelto = Nessuno;
            var distanzaScelta = 0f;
            var scartoScelto = 0f;
            for (var i = 0; i < bersagli.Count; i++)
            {
                var bersaglio = bersagli[i];
                if (!Colpo.Raggiunge(da, imbardataMira, bersaglio, raggio, angolo, dislivelloMassimo)) continue;
                var distanza = Colpo.DistanzaInPianta(da, bersaglio);
                var scarto = Mathf.Abs(Mathf.DeltaAngle(imbardataMira, Colpo.ImbardataVerso(da, bersaglio)));
                if (scelto != Nessuno && !Migliore(distanza, scarto, distanzaScelta, scartoScelto)) continue;
                scelto = i;
                distanzaScelta = distanza;
                scartoScelto = scarto;
            }
            return scelto;
        }

        /// <summary>A parità di distanza vince chi è più vicino alla mira.</summary>
        static bool Migliore(float distanza, float scarto, float distanzaScelta, float scartoScelto) =>
            Mathf.Abs(distanza - distanzaScelta) > ParitaDistanza ? distanza < distanzaScelta : scarto < scartoScelto;
    }
}
