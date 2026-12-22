using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La testa del livello medio: viso, capelli e barba a facce piane sull'involucro della testa vera, con occhi e sopracciglia posati sopra.
    /// Ridurre il viso del corpo base a duecento triangoli lo deformava.
    /// </summary>
    public static class TestaMedia
    {
        const int Lati = 12;
        const float DuePi = Mathf.PI * 2f;
        const float MezzoViso = 62f;
        const float MezzaBarba = 75f;
        const float AngoloOcchio = 22f;

        public static void Cuci(DatiCapo d, DescrizioneFigura descrizione, MisureFigura m, SagomaCorpo sagoma)
        {
            var centro = sagoma.Centro(ParteCorpo.Testa, m.YOcchi - 0.05f, m.AltezzaTesta);
            var coperta = CopricapiFigura.Bordo(descrizione, m) != null;
            var quote = new[] { coperta ? m.YOcchi + 0.075f : m.AltezzaTesta, m.YOcchi + 0.06f, m.YOcchi + 0.02f, m.YOcchi - 0.035f, m.YOcchi - 0.075f, m.YOcchi - 0.105f, m.YCollo + 0.01f };
            var ultimo = quote.Length - 1;
            var superficie = new SuperficieFigura(centro);
            for (var r = 0; r <= ultimo; r++)
            {
                var riga = r;
                superficie.Aggiungi(quote[r], a => Raggio(sagoma, centro, quote, riga, a, coperta));
            }
            var p = new Vector3[quote.Length, Lati];
            for (var r = 0; r <= ultimo; r++)
            for (var c = 0; c < Lati; c++)
                p[r, c] = superficie.Punto(quote[r], (c + 0.5f) * DuePi / Lati);
            var lunghi = descrizione.Acconciatura == SceltaFigura.CapelliLunghi || descrizione.Corpo == CorpoFigura.Femmina;
            var barba = !string.IsNullOrEmpty(descrizione.Barba);
            StoffaFigura.Griglia(d, p, (r, c) => r == ultimo ? 0.8f : 1f, (r, c) =>
            {
                var daFronte = Mathf.Abs(Mathf.DeltaAngle(0f, (c + 1f) * 360f / Lati));
                if (r == 0 || daFronte > MezzoViso && r < (lunghi ? ultimo : 3)) return ZonaFigura.Capelli;
                return barba && daFronte < MezzaBarba && (r == 3 || r == 4) ? ZonaFigura.Barba : ZonaFigura.Pelle;
            }, Pesi, true);
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var angolo = lato * AngoloOcchio * Mathf.Deg2Rad;
                Tratto(d, superficie, angolo, m.YOcchi, 0.013f, 0.006f, ZonaFigura.Stemma);
                Tratto(d, superficie, angolo, m.YOcchi + 0.022f, 0.019f, 0.004f, ZonaFigura.Capelli);
            }
        }

        static float Raggio(SagomaCorpo sagoma, Vector2 centro, float[] quote, int riga, float angolo, bool coperta)
        {
            if (riga == 0 && !coperta) return 0.02f;
            if (riga == quote.Length - 1) return Mathf.Max(0.045f, sagoma.Raggio(ParteCorpo.Collo, centro, quote[riga], 0.03f, angolo));
            return Mathf.Max(0.05f, sagoma.Raggio(ParteCorpo.Testa, centro, quote[riga], 0.012f, angolo));
        }

        static void Tratto(DatiCapo d, SuperficieFigura superficie, float angolo, float quota, float mezzoLargo, float mezzoAlto, ZonaFigura zona) =>
            StoffaFigura.Toppa(d, superficie, angolo, quota, 0.004f, zona, Pesi, new Vector2(-mezzoLargo, -mezzoAlto), new Vector2(mezzoLargo, -mezzoAlto),
                new Vector2(mezzoLargo, mezzoAlto), new Vector2(-mezzoLargo, mezzoAlto));

        static PesoOsso[] Pesi(Vector3 _) => new[] { new PesoOsso("Head", 1f) };
    }
}
