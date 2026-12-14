using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le superfici della città per cui il generatore sa dipingere una texture.</summary>
    public enum TipoSuperficie
    {
        Mattone,
        Intonaco,
        Cotto,
        Coppi,
        Legno,
        Macigno,
        Selciato,
        TerraBattuta,
        Acqua,
    }

    /// <summary>
    /// Texture dipinte da codice: stile low poly a colori pieni con poco rumore, ripetibili senza cuciture.
    /// Tutto dipende da rumore periodico e da righe sottili, così il bordo della texture combacia con l'altro lato.
    /// </summary>
    public static class GeneratoreTexture
    {
        public const int LatoMinimo = 64;
        public const int LatoMassimo = 1024;

        /// <summary>Quanto il rumore dipinto sposta un canale, in livelli di grigio.</summary>
        const float RumoreChiaro = 10f;
        const float RumoreScuro = 9f;

        /// <summary>Ciottoli per lato del selciato: a 1,5 m per ripetizione fanno 12-18 cm.</summary>
        public const int CelleSelciato = 9;

        /// <summary>
        /// Il mattone bolognese del 1506 (circa 28x6 cm) esagerato poco per lo stile: 36x9 cm con malta da 1,5 cm. La
        /// texture contiene 25 righe per 7 mattoni, sfalsati di mezzo: 25 x 10,5 cm = 7 x 37,5 cm = 2,625 m per ripetizione.
        /// </summary>
        public const float LarghezzaMattone = 0.36f;
        public const float AltezzaMattone = 0.09f;
        public const float MaltaMattone = 0.015f;
        public const int RigheMattone = 25;
        public const int MattoniMattone = 7;
        public const float RipetizioneMattone = 2.625f;

        /// <summary>Il cotto delle cornici: stessi corsi sfalsati, 12 righe per 3 mattoni, 1,26 m per ripetizione.</summary>
        public const float LarghezzaCotto = 0.405f;
        public const float AltezzaCotto = 0.09f;
        public const float MaltaCotto = 0.015f;
        public const int RigheCotto = 12;
        public const int MattoniCotto = 3;
        public const float RipetizioneCotto = 1.26f;

        /// <summary>Vero sul pixel di malta del mattone, con i corsi sfalsati di mezzo mattoni.</summary>
        public static bool GiuntoMattone(int x, int y, int lato) =>
            GiuntoCorsi(x, y, lato, RigheMattone, MattoniMattone, RipetizioneMattone, MaltaMattone);

        /// <summary>Vero sul pixel di malta del cotto, con gli stessi corsi sfalsati.</summary>
        public static bool GiuntoCotto(int x, int y, int lato) =>
            GiuntoCorsi(x, y, lato, RigheCotto, MattoniCotto, RipetizioneCotto, MaltaCotto);
        /// <summary>Il riquadro dell'atlante senza disegno, macigno pieno per i fianchi (ottavo, contando da zero).</summary>
        const int IndiceMacigno = 7;

        public static Color32[] Genera(TipoSuperficie tipo, int lato, int seme, PaletteStile palette)
        {
            if (!PotenzaDiDue(lato))
                throw new ArgumentException(
                    $"Lato {lato}: serve una potenza di 2 fra {LatoMinimo} e {LatoMassimo}.", nameof(lato));
            var pixel = new Color32[lato * lato];
            for (var y = 0; y < lato; y++)
            for (var x = 0; x < lato; x++)
                pixel[y * lato + x] = Colore(tipo, x, y, lato, seme, palette);
            return pixel;
        }

        /// <summary>Fasce orizzontali del trim sheet, una per <see cref="FasciaTrim"/>, con le righe di stacco.</summary>
        public static Color32[] GeneraTrimSheet(int larghezza, int altezza, int seme, PaletteStile palette,
            System.Collections.Generic.IReadOnlyList<FasciaTrim> fasce)
        {
            if (larghezza <= 0 || altezza <= 0)
                throw new ArgumentException($"Trim sheet di {larghezza}x{altezza} pixel: servono misure positive.", nameof(larghezza));
            if (fasce == null || fasce.Count == 0)
                throw new ArgumentException("Servono le fasce del trim sheet.", nameof(fasce));
            var colori = new[] { palette.Cotto, palette.Macigno, palette.Legno, palette.Selciato, palette.Ocra };
            var pixel = new Color32[larghezza * altezza];
            for (var y = 0; y < altezza; y++)
            for (var x = 0; x < larghezza; x++)
                pixel[y * larghezza + x] = Variato(palette.Malta, RumoreFrequenza((float)x / larghezza, (float)y / altezza, 8, seme), RumoreScuro * 0.4f);
            for (var i = 0; i < fasce.Count; i++)
            {
                var fascia = fasce[i];
                var primo = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(fascia.VMin, fascia.VMax) * altezza), 0, altezza);
                var ultimo = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(fascia.VMin, fascia.VMax) * altezza), 0, altezza);
                var baseColore = colori[i % colori.Length];
                for (var y = primo; y < ultimo; y++)
                for (var x = 0; x < larghezza; x++)
                {
                    var rumore = RumoreFrequenza((float)x / larghezza * 4f, (float)y / altezza * 4f, 8, seme + i);
                    var colore = Variato(baseColore, rumore, RumoreScuro);
                    if (y == primo) colore = Scurito(colore, 0.35f);
                    pixel[y * larghezza + x] = colore;
                }
            }
            return pixel;
        }

        /// <summary>Atlante dei pezzi non ripetuti: quattro colonne per due righe di finestre, scuri, portoni e botteghe.</summary>
        public static Color32[] GeneraAtlante(int lato, int seme, PaletteStile palette)
        {
            if (!PotenzaDiDue(lato))
                throw new ArgumentException(
                    $"Lato {lato}: serve una potenza di 2 fra {LatoMinimo} e {LatoMassimo}.", nameof(lato));
            const int colonne = 4;
            const int righe = 2;
            var cellaX = lato / colonne;
            var cellaY = lato / righe;
            var pixel = new Color32[lato * lato];
            for (var y = 0; y < lato; y++)
            for (var x = 0; x < lato; x++)
            {
                var indice = (y / cellaY) * colonne + x / cellaX;
                var u = (x % cellaX) / (float)cellaX;
                var v = (y % cellaY) / (float)cellaY;
                pixel[y * lato + x] = ColoreAtlante(indice, u, v, seme, palette);
            }
            return pixel;
        }

        /// <summary>Riquadro del pezzo <paramref name="indice"/> nell'atlante generato: quattro colonne, due righe.</summary>
        public static Rect RiquadroAtlanteGenerato(int indice)
        {
            const int colonne = 4;
            const int righe = 2;
            return new Rect(indice % colonne / (float)colonne, indice / colonne / (float)righe, 1f / colonne, 1f / righe);
        }

        /// <summary>
        /// Il colore del pixel (x, y). È pubblica perché il test della ripetizione la interroga un giro più in là: con
        /// x + lato il generatore deve dare lo stesso colore, se no il bordo della texture fa una cucitura.
        /// </summary>
        public static Color32 Colore(TipoSuperficie tipo, int x, int y, int lato, int seme, PaletteStile palette)
        {
            var u = (x + 0.5f) / lato;
            var v = (y + 0.5f) / lato;
            return tipo switch
            {
                TipoSuperficie.Mattone => Mattone(x, y, lato, seme, palette),
                TipoSuperficie.Intonaco => Intonaco(u, v, seme, palette),
                TipoSuperficie.Cotto => Cotto(x, y, lato, seme, palette),
                TipoSuperficie.Coppi => Coppi(x, y, lato, seme, palette, u, v),
                TipoSuperficie.Legno => Legno(x, y, lato, seme, palette, u, v),
                TipoSuperficie.Macigno => Macigno(x, y, lato, seme, palette, u, v),
                TipoSuperficie.Selciato => Selciato(x, y, lato, seme, palette, u, v),
                TipoSuperficie.TerraBattuta => Terra(x, y, lato, u, v, seme, palette),
                TipoSuperficie.Acqua => Acqua(u, v, seme, palette),
                _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Superficie senza generatore."),
            };
        }

        /// <summary>Mattone a corsi sfalsati, con la malta appena più chiara e ogni mattone col suo tono.</summary>
        static Color32 Mattone(int x, int y, int lato, int seme, PaletteStile palette) =>
            Corsi(x, y, lato, seme, palette.Mattone, RigheMattone, MattoniMattone, RipetizioneMattone, MaltaMattone);

        /// <summary>Cotto a corsi sfalsati, come il mattone ma con la sua tinta.</summary>
        static Color32 Cotto(int x, int y, int lato, int seme, PaletteStile palette) =>
            Corsi(x, y, lato, seme, palette.Cotto, RigheCotto, MattoniCotto, RipetizioneCotto, MaltaCotto);

        /// <summary>
        /// Corsi di mattoni sfalsati di mezzo. La malta è solo un quarto più chiara del mattone (non fa la griglia) e ogni
        /// mattone ha un tono suo nel ±6%, con qualcuno più scuro di cotto bruciato.
        /// </summary>
        static Color32 Corsi(int x, int y, int lato, int seme, Color32 baseColore, int righe, int mattoni,
            float ripetizione, float malta)
        {
            var passoY = ripetizione / righe;
            var passoX = ripetizione / mattoni;
            var fy = y / (float)lato * ripetizione;
            var riga = Mathf.FloorToInt(fy / passoY);
            var fx = x / (float)lato * ripetizione + riga % 2 * passoX * 0.5f;
            var u = (x + 0.5f) / lato;
            var v = (y + 0.5f) / lato;
            if (GiuntoCorsi(x, y, lato, righe, mattoni, ripetizione, malta))
                return Variato(Tinto(baseColore, MaltaPiuChiara), RumoreFrequenza(u, v, 16, seme + 3), RumoreScuro * 0.3f);
            var colonna = Mod(Mathf.FloorToInt(fx / passoX), mattoni);
            var rigaMod = Mod(riga, righe);
            var variazione = (Caso(colonna, rigaMod, seme) - 0.5f) * 2f * VariazioneMattone;
            if (Caso(colonna, rigaMod, seme + 1) < 0.15f) variazione -= Bruciato;
            return Variato(Tinto(baseColore, variazione), (RumoreFrequenza(u, v, 24, seme + 2) - 0.5f) * 2f, RumoreChiaro * 0.4f);
        }

        /// <summary>La malta è il 25% più chiara del mattone: contrasto basso, niente griglia.</summary>
        const float MaltaPiuChiara = 0.25f;
        /// <summary>Scarto di tono di ogni mattone: ±6%.</summary>
        const float VariazioneMattone = 0.06f;
        /// <summary>Quanto è più scuro un mattone di cotto bruciato.</summary>
        const float Bruciato = 0.10f;

        static bool GiuntoCorsi(int x, int y, int lato, int righe, int mattoni, float ripetizione, float malta)
        {
            var passoY = ripetizione / righe;
            var passoX = ripetizione / mattoni;
            var fy = y / (float)lato * ripetizione;
            var riga = Mathf.FloorToInt(fy / passoY);
            if (fy - riga * passoY < malta) return true;
            var fx = x / (float)lato * ripetizione + riga % 2 * passoX * 0.5f;
            var colonna = Mathf.FloorToInt(fx / passoX);
            return fx - colonna * passoX < malta;
        }

        /// <summary>Moltiplica i canali per (1 + fattore): la variazione di tono in percentuale.</summary>
        static Color32 Tinto(Color32 colore, float fattore) => new(
            Canale(colore.r * (1f + fattore)), Canale(colore.g * (1f + fattore)), Canale(colore.b * (1f + fattore)), 255);

        static Color32 Coppi(int x, int y, int lato, int seme, PaletteStile palette, float u, float v)
        {
            var passo = Mathf.Max(4, lato / 8);
            var dentro = Mod(x - passo / 2, passo) / (float)passo;
            var luce = Mathf.Sin(Mathf.PI * dentro);
            var riga = Mod(y - passo / 2, passo) / (float)passo;
            var colore = Variato(palette.Coppi, LuceCoppo(luce, u, v, seme), RumoreChiaro * 2.6f);
            return riga < 0.25f ? Scurito(colore, 0.28f) : colore;
        }

        /// <summary>La luce del coppo va da 0 ai lati ad 1 sulla schiena, con la sporcizia del tempo sopra.</summary>
        static float LuceCoppo(float luce, float u, float v, int seme) =>
            (luce - 0.5f) * 1.2f + (RumoreFrequenza(u, v, 8, seme) - 0.5f) * 0.4f;

        static Color32 Legno(int x, int y, int lato, int seme, PaletteStile palette, float u, float v)
        {
            var passo = Mathf.Max(4, lato / 4);
            var spessore = Mathf.Max(1, lato / 128);
            if (SuGiunto(x, y, passo, lato, spessore))
                return Scurito(palette.Legno, 0.4f);
            var asse = Mathf.Sin(2f * Mathf.PI * 4f * u);
            var vena = RumoreFrequenza(u * 3f, v, 8, seme);
            return Variato(palette.Legno, asse * 0.35f + (vena - 0.5f) * 0.4f, RumoreChiaro);
        }

        /// <summary>
        /// Arenaria grigio-beige a corsi sfalsati: blocchi rettangolari larghi la metà del lato, giunti chiari di Malta.
        /// Il quarto di blocco di sfalsamento e il tono scelto sul numero di blocco modulo due tengono la texture
        /// ripetibile anche dove un blocco attraversa il bordo.
        /// </summary>
        static Color32 Macigno(int x, int y, int lato, int seme, PaletteStile palette, float u, float v)
        {
            const int blocchi = 2;
            var larghezza = Mathf.Max(4, lato / blocchi);
            var altezza = Mathf.Max(4, lato / 4);
            var riga = Mod((y + altezza / 2) / altezza, Mathf.Max(1, lato / altezza));
            var sfalsamento = riga % 2 * (larghezza / 4);
            var spessore = Mathf.Max(1, lato / 128);
            if (Mod(x + sfalsamento + larghezza / 2, larghezza) < spessore || Mod(y + altezza / 2, altezza) < spessore)
                return Variato(palette.Malta, RumoreFrequenza(u, v, 16, seme), RumoreScuro * 0.4f);
            var indice = (x + sfalsamento + larghezza / 2) / larghezza;
            var tono = Caso(Mod(indice, blocchi), riga, seme + 12);
            return Variato(palette.Macigno, (tono - 0.5f) * 2f, 14f);
        }

        /// <summary>
        /// Ciottoli irregolari da celle di Voronoi ripetibili: i punti sono seminati nella cella e nelle otto vicine, con
        /// il modulo, così il bordo combacia. Ogni ciottolo è un colore pieno con un piccolo scarto di tono, i giunti sono
        /// scuri e stretti (2-3 px a 512) e un filo di luce corre sul lato in alto a sinistra.
        /// </summary>
        static Color32 Selciato(int x, int y, int lato, int seme, PaletteStile palette, float u, float v)
        {
            var (prima, seconda, dx, dy, indice) = CiottoloPiuVicino(u, v, seme);
            var giunto = Mathf.Max(1f, Mathf.RoundToInt(lato / 256f)) / lato * CelleSelciato;
            if (seconda - prima < giunto) return Scurito(palette.Selciato, 0.25f);
            var tono = Caso(indice % CelleSelciato, indice / CelleSelciato, seme + 11);
            var colore = Variato(palette.Selciato, (tono - 0.5f) * 2f, 13f);
            if (seconda - prima < giunto * 3f && dx <= 0f && dy >= 0f) colore = Variato(colore, 1f, 18f);
            return colore;
        }

        /// <summary>
        /// Il ciottolo più vicino al punto: distanza dal centro, distanza dal secondo, verso dal centro al punto (dx, dy)
        /// e indice della cella. Le nove celle guardate si piegano col modulo, quindi il campo è periodico.
        /// </summary>
        static (float prima, float seconda, float dx, float dy, int indice) CiottoloPiuVicino(float u, float v, int seme)
        {
            var celle = CelleSelciato;
            var (fx, fy) = (u * celle, v * celle);
            var (cx, cy) = (Mathf.FloorToInt(fx), Mathf.FloorToInt(fy));
            var prima = float.MaxValue;
            var seconda = float.MaxValue;
            var (versoX, versoY, indice) = (0f, 0f, 0);
            for (var i = -1; i <= 1; i++)
            for (var j = -1; j <= 1; j++)
            {
                var (gx, gy) = (cx + i, cy + j);
                var (mx, my) = (Mod(gx, celle), Mod(gy, celle));
                var puntoX = gx + 0.15f + 0.7f * Caso(mx, my, seme);
                var puntoY = gy + 0.15f + 0.7f * Caso(mx, my, seme + 1);
                var (ox, oy) = (puntoX - fx, puntoY - fy);
                var distanza = Mathf.Sqrt(ox * ox + oy * oy);
                if (distanza < prima)
                {
                    seconda = prima;
                    prima = distanza;
                    (versoX, versoY, indice) = (-ox, -oy, my * celle + mx);
                }
                else if (distanza < seconda)
                {
                    seconda = distanza;
                }
            }
            return (prima, seconda, versoX, versoY, indice);
        }

        /// <summary>
        /// Intonaco: rumore di valore frattale a tre ottave, periodico nella texture, con la variazione di luminosità entro
        /// il ±4%. Niente forme tonde: le ottave tolgono le bolle che faceva il rumore a una frequenza sola.
        /// </summary>
        static Color32 Intonaco(float u, float v, int seme, PaletteStile palette)
        {
            var macchia = Frattale(u, v, seme);
            return Variato(palette.Ocra, (macchia - 0.5f) * 2f, VariazioneIntonaco);
        }

        /// <summary>Scarto massimo dell'intonaco in livelli di grigio: il 4% di un ocra da 217.</summary>
        const float VariazioneIntonaco = 9f;

        /// <summary>Somma pesata di tre ottave di rumore periodico: 1, 1/2, 1/4, divisa per il peso totale.</summary>
        static float Frattale(float u, float v, int seme)
        {
            const float seconda = 0.5f;
            const float terza = 0.25f;
            var somma = RumoreFrequenza(u, v, 2, seme)
                        + seconda * RumoreFrequenza(u, v, 4, seme + 1)
                        + terza * RumoreFrequenza(u, v, 8, seme + 2);
            return somma / (1f + seconda + terza);
        }

        /// <summary>Terra battuta: macchie larghe e radi sassolini chiari di un pixel.</summary>
        static Color32 Terra(int x, int y, int lato, float u, float v, int seme, PaletteStile palette)
        {
            var grosso = RumoreFrequenza(u, v, 2, seme);
            var colore = Variato(palette.Terra, (grosso - 0.5f) * 0.6f, RumoreChiaro);
            if (Sassolino(x, y, lato, seme)) colore = Variato(colore, 0.8f, 30f);
            return colore;
        }

        /// <summary>Un sassolino in una cella su sei circa, in un punto qualsiasi della cella: la griglia si ripete.</summary>
        static bool Sassolino(int x, int y, int lato, int seme)
        {
            var cella = Mathf.Max(4, lato / 16);
            var celle = Mathf.Max(1, lato / cella);
            var (gx, gy) = (x / cella, y / cella);
            var (mx, my) = (Mod(gx, celle), Mod(gy, celle));
            if (Caso(mx, my, seme + 5) > 0.16f) return false;
            var px = gx * cella + Mathf.FloorToInt(Caso(mx, my, seme + 6) * cella);
            var py = gy * cella + Mathf.FloorToInt(Caso(mx, my, seme + 7) * cella);
            return x == px && y == py;
        }

        static Color32 Acqua(float u, float v, int seme, PaletteStile palette)
        {
            var onda = Mathf.Sin(2f * Mathf.PI * 4f * v + (RumoreFrequenza(u, v, 4, seme) - 0.5f) * 1.5f);
            var riflesso = RumoreFrequenza(u * 2f, v, 8, seme + 1);
            return Variato(palette.Acqua, onda * 0.5f + (riflesso - 0.5f) * 0.3f, RumoreChiaro);
        }

        /// <summary>
        /// Il riquadro dell'atlante: cornice di macigno larga il 12% per lato, poi il disegno del tipo dentro. L'ottavo
        /// riquadro è macigno pieno, per i fianchi dei pezzi.
        /// </summary>
        /// <summary>Il bordo del riquadro: 12% ai lati, 10% sopra e sotto, così l'apertura è il 76% per l'80%.</summary>
        const float AperturaMinX = 0.12f;
        const float AperturaMaxX = 0.88f;
        const float AperturaMinY = 0.10f;
        const float AperturaMaxY = 0.90f;

        static Color32 ColoreAtlante(int indice, float u, float v, int seme, PaletteStile palette)
        {
            if (indice == IndiceMacigno || Cornice(u, v)) return MacignoPieno(u, v, seme, palette);
            return indice switch
            {
                0 or 1 or 2 or 3 => Finestra(Apertura(indice, u, v), u, v, seme, palette),
                4 => Scuri(u, v, seme, palette),
                5 => LegnoPieno(u, v, seme, palette),
                6 => LegnoPieno(u, v, seme, palette),
                _ => MacignoPieno(u, v, seme, palette),
            };
        }

        /// <summary>Il buio del tipo di apertura: l'arco sta solo nella parte alta, il resto è pieno.</summary>
        static bool Apertura(int indice, float u, float v) => indice switch
        {
            0 => Punta(u, v, AperturaMinX, AperturaMaxX, 0.58f, AperturaMaxY),
            1 => Piena(u, v, AperturaMinX, AperturaMaxX, AperturaMinY, 0.66f)
                 || Arco(u, v, 0.5f, 0.38f, 0.66f, 0.24f),
            2 => Punta(u, v, AperturaMinX, 0.47f, 0.62f, AperturaMaxY)
                 || Punta(u, v, 0.53f, AperturaMaxX, 0.62f, AperturaMaxY),
            3 => (Piena(u, v, AperturaMinX, AperturaMaxX, AperturaMinY, 0.70f)
                  || Arco(u, v, 0.5f, 0.38f, 0.70f, 0.20f)) && !Barra(u),
            _ => false,
        };

        static bool Cornice(float u, float v) =>
            u < AperturaMinX || u > AperturaMaxX || v < AperturaMinY || v > AperturaMaxY;

        static Color32 MacignoPieno(float u, float v, int seme, PaletteStile palette) =>
            Variato(palette.Macigno, RumoreFrequenza(u, v, 12, seme + 3), RumoreScuro * 0.5f);

        /// <summary>L'apertura buia del tipo, con il macigno attorno.</summary>
        static Color32 Finestra(bool dentro, float u, float v, int seme, PaletteStile palette) =>
            dentro
                ? Variato(palette.Apertura, RumoreFrequenza(u, v, 12, seme), RumoreScuro * 0.15f)
                : MacignoPieno(u, v, seme, palette);

        /// <summary>Scuri di legno ai lati dell'apertura, buio in mezzo.</summary>
        static Color32 Scuri(float u, float v, int seme, PaletteStile palette)
        {
            if (u < 0.4f || u > 0.6f) return LegnoPieno(u, v, seme, palette);
            return Variato(palette.Apertura, RumoreFrequenza(u, v, 12, seme), RumoreScuro * 0.15f);
        }

        /// <summary>Portone e bottega: assi di legno dentro la cornice di macigno.</summary>
        static Color32 LegnoPieno(float u, float v, int seme, PaletteStile palette)
        {
            const int assi = 6;
            var asse = Mathf.FloorToInt(u * assi);
            var tono = Caso(Mod(asse, assi), 0, seme + 13);
            var colore = Variato(palette.Legno, (tono - 0.5f) * 2f, 10f);
            if (Mod(Mathf.RoundToInt(u * assi * 16f), 16) == 0) colore = Scurito(colore, 0.15f);
            return colore;
        }

        static bool Piena(float u, float v, float x0, float x1, float y0, float y1) =>
            u >= x0 && u <= x1 && v >= y0 && v <= y1;

        /// <summary>Una luce a tutto sesto in basso e a punta sopra: l'arco acuto della finestra e delle bifore.</summary>
        static bool Punta(float u, float v, float x0, float x1, float imposta, float cima)
        {
            if (u < x0 || u > x1) return false;
            if (v < imposta) return true;
            if (v > cima) return false;
            var centro = (x0 + x1) * 0.5f;
            var semi = (x1 - x0) * 0.5f;
            return Mathf.Abs(u - centro) <= semi * (cima - v) / (cima - imposta);
        }

        /// <summary>Arco a tutto sesto ribassato: <paramref name="altezza"/> è quanto sale sopra l'imposta.</summary>
        static bool Arco(float u, float v, float centro, float semi, float imposta, float altezza)
        {
            var d = (u - centro) / semi;
            if (Mathf.Abs(d) > 1f || v < imposta) return false;
            return v < imposta + altezza * Mathf.Sqrt(1f - d * d);
        }

        static bool Barra(float u) => Mod(Mathf.RoundToInt(u * 20f), 4) == 0;

        static bool SuGiunto(int x, int y, int passoX, int passoY, int spessore) =>
            Mod(x - passoX / 2, passoX) < spessore || Mod(y - passoY / 2, passoY) < spessore;

        static bool PotenzaDiDue(int lato) =>
            lato >= LatoMinimo && lato <= LatoMassimo && (lato & (lato - 1)) == 0;

        static int Mod(int valore, int modulo) => ((valore % modulo) + modulo) % modulo;

        /// <summary>Rumore continuo e periodico: il bordo della texture combacia con l'altro lato.</summary>
        static float RumoreFrequenza(float u, float v, int periodi, int seme)
        {
            var x = u * periodi;
            var y = v * periodi;
            var x0 = Mathf.FloorToInt(x);
            var y0 = Mathf.FloorToInt(y);
            var fx = Morbido(x - x0);
            var fy = Morbido(y - y0);
            var a = Caso(Mod(x0, periodi), Mod(y0, periodi), seme);
            var b = Caso(Mod(x0 + 1, periodi), Mod(y0, periodi), seme);
            var c = Caso(Mod(x0, periodi), Mod(y0 + 1, periodi), seme);
            var d = Caso(Mod(x0 + 1, periodi), Mod(y0 + 1, periodi), seme);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Morbido(float t) => t * t * (3f - 2f * t);

        static float Caso(int x, int y, int seme)
        {
            var h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seme * 83492791);
            h ^= h >> 13;
            h *= 2654435761u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }

        /// <summary>Sposta i tre canali della stessa quantità; <paramref name="differenza"/> va da -1 a 1.</summary>
        static Color32 Variato(Color32 colore, float differenza, float ampiezza)
        {
            var scarto = differenza * ampiezza;
            return new Color32(Canale(colore.r + scarto), Canale(colore.g + scarto), Canale(colore.b + scarto), 255);
        }

        static Color32 Scurito(Color32 colore, float quanto) => Variato(colore, -1f, quanto * 255f);

        static byte Canale(float valore) => (byte)Mathf.Clamp(Mathf.RoundToInt(valore), 0, 255);
    }
}
