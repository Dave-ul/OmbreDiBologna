using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Mesh dei corpi d'angolo e dei blocchi unici, nello spazio del corpo: il contorno (x, z) in senso antiorario visto
    /// dall'alto, le quote in y. Le coordinate di texture sono in metri, come quelle dei tetti a capanna.
    /// </summary>
    public static class MeshCorpo
    {
        static Vector3 A(Vector2 p, float y) => new(p.x, y, p.y);

        /// <summary>Una parete per lato, da terra all'altezza, con la normale verso fuori.</summary>
        public static DatiMesh Pareti(IReadOnlyList<Vector2> contorno, float altezza)
        {
            var mesh = new DatiMesh();
            var verso = Mathf.Sign(Geometria2D.AreaConSegno(contorno));
            for (var i = 0; i < contorno.Count; i++)
            {
                var a = contorno[i];
                var b = contorno[(i + 1) % contorno.Count];
                var d = (b - a).normalized;
                var fuori = new Vector3(d.y, 0f, -d.x) * verso;
                var lunghezza = Vector2.Distance(a, b);
                mesh.Quadrilatero(A(a, 0f), A(b, 0f), A(b, altezza), A(a, altezza), fuori,
                    Vector2.zero, new Vector2(lunghezza, 0f), new Vector2(lunghezza, altezza), new Vector2(0f, altezza));
            }
            return mesh;
        }

        /// <summary>
        /// Una falda per lato, dalla gronda (all'altezza) al colmo sopra il baricentro. Il colmo è alto quanto serve perché la
        /// falda del lato più vicino abbia la pendenza data: le altre sono più dolci. Solo per contorni convessi.
        /// </summary>
        public static DatiMesh Padiglione(IReadOnlyList<Vector2> contorno, float altezza, float pendenza)
        {
            var mesh = new DatiMesh();
            var centro = Geometria2D.Baricentro(contorno);
            var vicina = Facciate.DistanzaDalBordo(contorno, centro);
            var colmo = A(centro, altezza + vicina * Mathf.Tan(pendenza * Mathf.Deg2Rad));
            for (var i = 0; i < contorno.Count; i++)
            {
                var a = contorno[i];
                var b = contorno[(i + 1) % contorno.Count];
                var pa = A(a, altezza);
                var pb = A(b, altezza);
                var normale = Vector3.Cross(pb - pa, colmo - pa).normalized;
                if (normale.y < 0f) normale = -normale;
                var lunghezza = Vector2.Distance(a, b);
                var lungo = Geometria2D.Proiezione(a, b, centro, out var dalLato) * lunghezza;
                var falda = Mathf.Sqrt(dalLato * dalLato + (colmo.y - altezza) * (colmo.y - altezza));
                mesh.Triangolo(pa, pb, colmo, normale, Vector2.zero, new Vector2(lunghezza, 0f), new Vector2(lungo, falda));
            }
            return mesh;
        }

        /// <summary>Tetto piano all'altezza data su un contorno anche concavo.</summary>
        public static DatiMesh Terrazza(IReadOnlyList<Vector2> contorno, float altezza)
        {
            var mesh = new DatiMesh();
            var triangoli = Facciate.Triangola(contorno);
            for (var t = 0; t < triangoli.Count; t += 3)
            {
                var a = contorno[triangoli[t]];
                var b = contorno[triangoli[t + 1]];
                var c = contorno[triangoli[t + 2]];
                mesh.Triangolo(A(a, altezza), A(b, altezza), A(c, altezza), Vector3.up, a, b, c);
            }
            return mesh;
        }
    }
}
