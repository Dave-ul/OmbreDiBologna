using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come si muove il passo: parametro della miscela 1D (0 fermo, poi le voci in ordine), ritmo e velocità naturale.</summary>
    public struct MiscelaLocomozione
    {
        public float Parametro;
        public float Ritmo;
        public float VelocitaNaturale;
    }

    /// <summary>
    /// Dalla velocità vera dà il parametro di miscela fra le voci della locomozione e il ritmo di riproduzione perché il
    /// piede non scivoli: (velocità naturale miscelata * scala figura) * ritmo = velocità vera, col ritmo limitato in config.
    /// </summary>
    public static class PassoLocomozione
    {
        public static MiscelaLocomozione Calcola(ConfigAnimazioni config, float velocita, float scalaFigura)
        {
            var voci = config.Locomozione;
            if (voci == null || voci.Length == 0) return new MiscelaLocomozione { Ritmo = 1f };
            var vel = Mathf.Max(0f, velocita);
            var scala = Mathf.Max(0.01f, scalaFigura);
            if (vel <= config.SogliaFermo || voci.Length == 1) return new MiscelaLocomozione { Ritmo = 1f };

            var primo = Mathf.Max(0f, voci[0].VelocitaNaturale);
            var segmento = voci.Length - 1;
            var frazione = 0f;
            for (var i = 0; i < voci.Length - 1; i++)
            {
                var a = i == 0 ? primo : voci[i].VelocitaNaturale;
                var b = voci[i + 1].VelocitaNaturale;
                if (vel <= b || i == voci.Length - 2)
                {
                    segmento = i;
                    frazione = b > a + 1e-4f ? Mathf.Clamp01((vel - a) / (b - a)) : 0f;
                    break;
                }
            }
            var naturaleA = segmento == 0 ? primo : voci[segmento].VelocitaNaturale;
            var naturaleB = voci[segmento + 1].VelocitaNaturale;
            var naturale = Mathf.Lerp(naturaleA, naturaleB, frazione);
            if (naturale < 1e-4f) naturale = Mathf.Max(1e-4f, naturaleB);
            var ritmo = Mathf.Clamp(vel / (naturale * scala), config.RitmoMinimo, config.RitmoMassimo);
            return new MiscelaLocomozione
            {
                Parametro = segmento + frazione,
                Ritmo = ritmo,
                VelocitaNaturale = naturale,
            };
        }
    }
}
