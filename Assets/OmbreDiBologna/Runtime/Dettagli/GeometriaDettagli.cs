using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Face semplici per i dettagli: solo le facce che si vedono (il retro contro il muro, il fondo a terra e il
    /// dentro del muro non si disegnano). Le facce piatte hanno la normale data; i triangoli li orienta DatiMesh.
    /// </summary>
    public static class GeometriaDettagli
    {
        /// <summary>Pannello dell'atlante nella faccia verso la strada (normale +Z), con UV 0-1 per il riquadro.</summary>
        public static void PannelloAtlante(DatiMesh mesh, float x0, float x1, float y0, float y1, float z)
        {
            mesh.Quadrilatero(
                new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.forward,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
        }

        /// <summary>Pannello dell'atlante na faccia verso il cortile (normale -Z), con UV 0-1 per il riquadro.</summary>
        public static void PannelloAtlanteRetro(DatiMesh mesh, float x0, float x1, float y0, float y1, float z)
        {
            mesh.Quadrilatero(
                new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.back,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
        }

        /// <summary>Faccia verticale verso +Z con UV in metri.</summary>
        public static void Fronte(DatiMesh mesh, float x0, float x1, float y0, float y1, float z) =>
            mesh.Quadrilatero(
                new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.forward,
                new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1));

        /// <summary>Faccia verticale verso -Z (retro di un pezzo isolato), con UV in metri.</summary>
        public static void Retro(DatiMesh mesh, float x0, float x1, float y0, float y1, float z) =>
            mesh.Quadrilatero(
                new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.back,
                new Vector2(-x0, y0), new Vector2(-x1, y0), new Vector2(-x1, y1), new Vector2(-x0, y1));

        /// <summary>Faccia orizzontale rivolta in alto.</summary>
        public static void Alto(DatiMesh mesh, float x0, float x1, float z0, float z1, float y) =>
            mesh.Quadrilatero(
                new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.up,
                new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1));

        /// <summary>Faccia orizzontale rivolta in basso.</summary>
        public static void Basso(DatiMesh mesh, float x0, float x1, float z0, float z1, float y) =>
            mesh.Quadrilatero(
                new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.down,
                new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1));

        /// <summary>Faccia laterale verso +X o -X, con UV in metri.</summary>
        public static void Fianco(DatiMesh mesh, float z0, float z1, float y0, float y1, float x, bool versoDestra)
        {
            var normale = versoDestra ? Vector3.right : Vector3.left;
            var segno = versoDestra ? 1f : -1f;
            mesh.Quadrilatero(
                new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), normale,
                new Vector2(segno * z0, y0), new Vector2(segno * z1, y0), new Vector2(segno * z1, y1), new Vector2(segno * z0, y1));
        }

        /// <summary>Scatola con le sole facce richieste: il retro contro il muro e il fondo a terra si omettono.</summary>
        public static void Scatola(DatiMesh mesh, float x0, float x1, float y0, float y1, float z0, float z1,
            bool fronte = true, bool retro = true, bool alto = true, bool basso = true, bool destra = true, bool sinistra = true)
        {
            if (fronte) Fronte(mesh, x0, x1, y0, y1, z1);
            if (retro) Retro(mesh, x0, x1, y0, y1, z0);
            if (alto) Alto(mesh, x0, x1, z0, z1, y1);
            if (basso) Basso(mesh, x0, x1, z0, z1, y0);
            if (destra) Fianco(mesh, z0, z1, y0, y1, x1, true);
            if (sinistra) Fianco(mesh, z0, z1, y0, y1, x0, false);
        }

        /// <summary>Trave a tre facce (fondo e due lati): le altre sono contro il muro o contro il soffitto.</summary>
        public static void Trave(DatiMesh mesh, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Basso(mesh, x0, x1, z0, z1, y0);
            Fianco(mesh, z0, z1, y0, y1, x1, true);
            Fianco(mesh, z0, z1, y0, y1, x0, false);
        }

        /// <summary>
        /// Porta un pezzo dalla facciata locale (X lungo il muro, Z verso fuori) sulla faccia di un luogo:
        /// <paramref name="origine"/> e' il centro della faccia a terra, <paramref name="fuori"/> la normale
        /// esterna. L'asse X locale viene da Cross(up, fuori), così la terna resta destrorsa e l'alto resta Y.
        /// </summary>
        public static DettaglioMesh SuFaccia(DettaglioMesh pezzo, Vector3 origine, Vector3 fuori)
        {
            var d = fuori.normalized;
            var lungo = Vector3.Cross(Vector3.up, d).normalized;
            var mesh = new DatiMesh();
            var vertici = pezzo.Dati.Vertici;
            var normali = pezzo.Dati.Normali;
            var uv = pezzo.Dati.Uv;
            var triangoli = pezzo.Dati.Triangoli;
            for (var t = 0; t + 2 < triangoli.Count; t += 3)
            {
                var a = triangoli[t];
                var b = triangoli[t + 1];
                var c = triangoli[t + 2];
                var pa = origine + lungo * vertici[a].x + Vector3.up * vertici[a].y + d * vertici[a].z;
                var pb = origine + lungo * vertici[b].x + Vector3.up * vertici[b].y + d * vertici[b].z;
                var pc = origine + lungo * vertici[c].x + Vector3.up * vertici[c].y + d * vertici[c].z;
                var na = lungo * normali[a].x + Vector3.up * normali[a].y + d * normali[a].z;
                mesh.Triangolo(pa, pb, pc, na, uv[a], uv[b], uv[c]);
            }
            return new DettaglioMesh
            {
                Nome = pezzo.Nome, Ruolo = pezzo.Ruolo, Riquadro = pezzo.Riquadro, SulTetto = pezzo.SulTetto,
                Dettaglio = pezzo.Dettaglio, SulCortile = pezzo.SulCortile, Dati = mesh,
            };
        }

        /// <summary>Prisma a base ottagonale inscritto nel quadrato di lato dato, senza il fondo e senza il coperchio.</summary>
        public static void Ottagono(DatiMesh mesh, float lato, float y0, float y1)
        {
            var raggio = lato * 0.5f / Mathf.Cos(Mathf.PI / 8f);
            for (var i = 0; i < 8; i++)
            {
                var a = Mathf.PI / 8f + i * Mathf.PI / 4f;
                var b = a + Mathf.PI / 4f;
                var pa = new Vector3(Mathf.Cos(a) * raggio, 0f, Mathf.Sin(a) * raggio);
                var pb = new Vector3(Mathf.Cos(b) * raggio, 0f, Mathf.Sin(b) * raggio);
                var normale = new Vector3(Mathf.Cos((a + b) * 0.5f), 0f, Mathf.Sin((a + b) * 0.5f));
                var ua = new Vector2(i, 0f);
                var ub = new Vector2(i + 1, 0f);
                mesh.Quadrilatero(
                    new Vector3(pa.x, y0, pa.z), new Vector3(pb.x, y0, pb.z), new Vector3(pb.x, y1, pb.z), new Vector3(pa.x, y1, pa.z),
                    normale, ua, ub, ub + Vector2.up * (y1 - y0), ua + Vector2.up * (y1 - y0));
            }
        }
    }
}
