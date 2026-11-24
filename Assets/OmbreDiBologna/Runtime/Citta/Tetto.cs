using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Tetto a capanna con il colmo parallelo alla strada. Le quote sono misurate dalla linea di gronda (la cima
    /// della facciata); Z è lo spazio locale della casa: 0 la facciata, -profondità il cortile.
    /// </summary>
    public static class Tetto
    {
        public static float AltezzaColmo(float profondita, float gronda, float pendenza) =>
            MezzaLarghezza(profondita, gronda) * Mathf.Tan(pendenza * Mathf.Deg2Rad);

        /// <summary>Quota della falda sopra il punto <paramref name="z"/>; zero sul bordo delle gronde.</summary>
        public static float QuotaFalda(float z, float profondita, float gronda, float pendenza)
        {
            var dalColmo = Mathf.Abs(z + profondita * 0.5f);
            var dallaGronda = Mathf.Max(0f, MezzaLarghezza(profondita, gronda) - dalColmo);
            return dallaGronda * Mathf.Tan(pendenza * Mathf.Deg2Rad);
        }

        /// <summary>Dal colmo al bordo di una gronda, in pianta.</summary>
        static float MezzaLarghezza(float profondita, float gronda) => profondita * 0.5f + gronda;
    }

    /// <summary>Mesh dei tetti a capanna.</summary>
    public static class MeshTetto
    {
        /// <summary>
        /// Prisma chiuso: due falde, due timpani e il fondo, con l'origine sulla linea di gronda al centro della
        /// facciata. Sulle falde u corre lungo il colmo e v giù per la falda, in metri.
        /// </summary>
        public static DatiMesh Capanna(float larghezza, float profondita, float gronda, float pendenza)
        {
            var mesh = new DatiMesh();
            var x = larghezza * 0.5f;
            var davanti = gronda;
            var dietro = -profondita - gronda;
            var colmo = new Vector2(Tetto.AltezzaColmo(profondita, gronda, pendenza), -profondita * 0.5f);
            var radianti = pendenza * Mathf.Deg2Rad;
            var lunghezzaFalda = (profondita * 0.5f + gronda) / Mathf.Cos(radianti);

            Falda(mesh, x, davanti, colmo, new Vector3(0f, Mathf.Cos(radianti), Mathf.Sin(radianti)), lunghezzaFalda);
            Falda(mesh, x, dietro, colmo, new Vector3(0f, Mathf.Cos(radianti), -Mathf.Sin(radianti)), lunghezzaFalda);
            Timpano(mesh, -x, davanti, dietro, colmo, Vector3.left);
            Timpano(mesh, x, davanti, dietro, colmo, Vector3.right);
            mesh.Quadrilatero(new Vector3(-x, 0f, davanti), new Vector3(x, 0f, davanti), new Vector3(x, 0f, dietro),
                new Vector3(-x, 0f, dietro), Vector3.down,
                new Vector2(-x, davanti), new Vector2(x, davanti), new Vector2(x, dietro), new Vector2(-x, dietro));
            return mesh;
        }

        static void Falda(DatiMesh mesh, float x, float zGronda, Vector2 colmo, Vector3 normale, float lunghezza)
        {
            mesh.Quadrilatero(new Vector3(-x, 0f, zGronda), new Vector3(x, 0f, zGronda),
                new Vector3(x, colmo.x, colmo.y), new Vector3(-x, colmo.x, colmo.y), normale,
                new Vector2(-x, 0f), new Vector2(x, 0f), new Vector2(x, lunghezza), new Vector2(-x, lunghezza));
        }

        static void Timpano(DatiMesh mesh, float x, float davanti, float dietro, Vector2 colmo, Vector3 normale)
        {
            mesh.Triangolo(new Vector3(x, 0f, davanti), new Vector3(x, colmo.x, colmo.y), new Vector3(x, 0f, dietro), normale,
                new Vector2(davanti, 0f), new Vector2(colmo.y, colmo.x), new Vector2(dietro, 0f));
        }
    }
}
