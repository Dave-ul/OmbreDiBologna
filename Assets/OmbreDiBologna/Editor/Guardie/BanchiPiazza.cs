using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Banchi del mercato della piazza di prova, in due file con il davanti verso il corridoio di mezzo: il piano di vendita davanti,
    /// dietro lo spazio del venditore chiuso dalle tende sul retro e sui fianchi, la tenda sopra. Tende e pali sono senza collider
    /// (Lucio ci passa attraverso); lo spazio dietro il piano è un <see cref="Nascondiglio"/> per chi sta accovacciato.
    /// </summary>
    public static class BanchiPiazza
    {
        static readonly float[] BanchiX = { 6f, 12f, 18f };
        /// <summary>Le due file: z del centro e imbardata del davanti (la fila nord guarda a sud, verso il corridoio).</summary>
        static readonly (float Z, float Imbardata)[] File = { (-6f, 180f), (-13f, 0f) };

        const float Larghezza = 3f;
        const float ProfonditaPiano = 0.8f;
        const float AltezzaPiano = 1f;
        const float ProfonditaRetro = 1.2f;
        const float QuotaTenda = 2.3f;
        const float SporgenzaTenda = 0.2f;
        const float SpessoreTenda = 0.08f;
        const float SpessoreTelo = 0.04f;
        /// <summary>I teli si fermano un poco sopra il selciato.</summary>
        const float TeloDaTerra = 0.3f;
        const float LatoPalo = 0.08f;
        /// <summary>Il nascondiglio sta dentro le tende di tanto, perché non valga chi le sfiora da fuori.</summary>
        const float RientroNascondiglio = 0.1f;
        const float AltezzaNascondiglio = 2.2f;

        static float Profondita => ProfonditaPiano + ProfonditaRetro;

        /// <summary>Dietro il piano del banco di mezzo della fila sud.</summary>
        public static Vector3 DentroIlBanco => Banco(BanchiX[1], File[1].Z, File[1].Imbardata, new Vector3(0f, 0f, CentroRetro));

        static float CentroRetro => -Profondita * 0.5f + ProfonditaRetro * 0.5f;

        public static int Crea(Transform radice, Material legno, Material[] teli)
        {
            var mercato = Gruppo("Mercato", radice);
            var banchi = 0;
            foreach (var (z, imbardata) in File)
            foreach (var x in BanchiX)
                CreaBanco($"Banco {x}/{z}", mercato, x, z, imbardata, legno, teli[banchi++ % teli.Length]);
            return banchi;
        }

        /// <summary>Il banco con il centro in (x, z): spazio locale con Z verso i clienti, il piano davanti e il retro chiuso dalle tende.</summary>
        static void CreaBanco(string nome, Transform genitore, float x, float z, float imbardata, Material legno, Material telo)
        {
            var banco = Gruppo(nome, genitore);
            var mezza = Profondita * 0.5f;
            var piano = new Vector3(Larghezza, AltezzaPiano, ProfonditaPiano);
            Pezzo("Piano", banco, x, z, imbardata, new Vector3(0f, AltezzaPiano * 0.5f, mezza - ProfonditaPiano * 0.5f), piano, legno, true);
            var pali = new Vector3(Larghezza - LatoPalo, 0f, Profondita - LatoPalo) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
            foreach (var verso in new[] { -1f, 1f })
                Pezzo("Palo", banco, x, z, imbardata, new Vector3(lato * pali.x, QuotaTenda * 0.5f, verso * pali.z),
                    new Vector3(LatoPalo, QuotaTenda, LatoPalo), legno, false);
            Pezzo("Tenda", banco, x, z, imbardata, new Vector3(0f, QuotaTenda + SpessoreTenda * 0.5f, 0f),
                new Vector3(Larghezza + 2f * SporgenzaTenda, SpessoreTenda, Profondita + 2f * SporgenzaTenda), telo, false);
            CreaTeli(banco, x, z, imbardata, telo);
            CreaNascondiglio(banco, x, z, imbardata);
        }

        static void CreaTeli(Transform banco, float x, float z, float imbardata, Material telo)
        {
            var altezza = QuotaTenda - TeloDaTerra;
            var quota = TeloDaTerra + altezza * 0.5f;
            var mezza = Profondita * 0.5f;
            Pezzo("Telo dietro", banco, x, z, imbardata, new Vector3(0f, quota, -mezza + SpessoreTelo * 0.5f),
                new Vector3(Larghezza, altezza, SpessoreTelo), telo, false);
            foreach (var lato in new[] { -1f, 1f })
                Pezzo("Telo di fianco", banco, x, z, imbardata, new Vector3(lato * (Larghezza - SpessoreTelo) * 0.5f, quota, CentroRetro),
                    new Vector3(SpessoreTelo, altezza, ProfonditaRetro), telo, false);
        }

        static void CreaNascondiglio(Transform banco, float x, float z, float imbardata)
        {
            var nascondiglio = Gruppo("Dietro il banco", banco);
            nascondiglio.SetPositionAndRotation(Banco(x, z, imbardata, new Vector3(0f, AltezzaNascondiglio * 0.5f, CentroRetro)),
                Quaternion.Euler(0f, imbardata, 0f));
            nascondiglio.localScale = new Vector3(Larghezza - 2f * RientroNascondiglio, AltezzaNascondiglio, ProfonditaRetro - RientroNascondiglio);
            nascondiglio.gameObject.AddComponent<Nascondiglio>().Imposta(TipoNascondiglio.Tenda);
        }

        /// <summary>Un blocco del banco dato nello spazio locale del banco, girato con lui; solo il piano ha il collider.</summary>
        static void Pezzo(string nome, Transform genitore, float x, float z, float imbardata, Vector3 centro, Vector3 dimensioni, Material materiale,
            bool solido)
        {
            var pezzo = solido
                ? Blocco(nome, genitore, Banco(x, z, imbardata, centro), dimensioni, materiale)
                : Decoro(nome, genitore, Banco(x, z, imbardata, centro), dimensioni, materiale);
            pezzo.rotation = Quaternion.Euler(0f, imbardata, 0f);
        }

        static Vector3 Banco(float x, float z, float imbardata, Vector3 locale) =>
            new Vector3(x, 0f, z) + Quaternion.Euler(0f, imbardata, 0f) * locale;
    }
}
