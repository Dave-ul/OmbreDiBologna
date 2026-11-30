using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Quanti pixel della tela sono di ogni categoria; il builder li scrive nel resoconto.</summary>
    public sealed class ConteggiMappa
    {
        public int Campagna;
        public int Carta;
        public int Isolati;
        public int Canali;
        public int Mura;
        public int Inchiostro;
        public int Rubrica;
        public int Altro;

        public int Totale => Campagna + Carta + Isolati + Canali + Mura + Inchiostro + Rubrica + Altro;
    }

    /// <summary>
    /// La pianta antica: dipinge la <see cref="PiantaStorica"/> su una <see cref="TelaPianta"/> come una veduta del Cinquecento,
    /// con la carta dentro le mura, la campagna tratteggiata fuori, gli isolati in coppo con il contorno, i canali
    /// verde-azzurri, le mura spesse con le porte, la cornice doppia e la rosa dei venti. Il disegno è deterministico.
    /// </summary>
    public sealed class PiantaAntica
    {
        const float QuasiZero = 1e-5f;
        const float RientroMassimo = 0.4f;
        const int PunteRosa = 8;
        const float SpallaPunta = 0.34f;
        const float LarghezzaPunta = 0.11f;

        PiantaAntica(TelaPianta tela, Rect mondo)
        {
            Tela = tela;
            Mondo = mondo;
            Proiezione = new ProiezioneMappa(mondo, 0f);
        }

        public TelaPianta Tela { get; }

        /// <summary>Il rettangolo di mondo che finisce nella tela, margine compreso.</summary>
        public Rect Mondo { get; }

        public ProiezioneMappa Proiezione { get; }

        public static PiantaAntica Dipingi(PiantaStorica pianta, ConfigMappa config)
        {
            if (pianta == null) throw new ArgumentNullException(nameof(pianta));
            if (config == null) throw new ArgumentNullException(nameof(config));
            var antica = new PiantaAntica(new TelaPianta(config.LatoPianta, config.LatoPianta), MondoDi(pianta, config.MargineMondo));
            antica.Disegna(pianta, config);
            return antica;
        }

        /// <summary>Il rettangolo quadrato attorno alle mura, con il margine di campagna: la tela non deve deformare la città.</summary>
        public static Rect MondoDi(PiantaStorica pianta, float margine)
        {
            if (pianta?.Confine == null || pianta.Confine.Count == 0)
            {
                var latoVuoto = Mathf.Max(1f, 200f + margine * 2f);
                return new Rect(-latoVuoto * 0.5f, -latoVuoto * 0.5f, latoVuoto, latoVuoto);
            }
            var min = pianta.Confine[0];
            var max = pianta.Confine[0];
            foreach (var punto in pianta.Confine)
            {
                min = Vector2.Min(min, punto);
                max = Vector2.Max(max, punto);
            }
            var centro = (min + max) * 0.5f;
            var lato = Mathf.Max(1f, Mathf.Max(max.x - min.x, max.y - min.y) + margine * 2f);
            return new Rect(centro.x - lato * 0.5f, centro.y - lato * 0.5f, lato, lato);
        }

        static Color32 C(Color colore) => colore;

        float MetriPerPixel => Mondo.width / Tela.Larghezza;

        void Disegna(PiantaStorica pianta, ConfigMappa config)
        {
            Campagna(config);
            CartaDentroLeMura(pianta, config);
            Macchie(config);
            Strade(pianta, config);
            Isolati(pianta, config);
            Buchi(pianta, config);
            Canali(pianta, config);
            Mura(pianta, config);
            Porte(pianta, config);
            Cornice(config.DistanzaCornice, config.SpessoreCornice, C(config.Inchiostro));
            Cornice(config.DistanzaCorniceInterna, config.SpessoreCorniceInterna, C(config.Inchiostro));
            RosaDeiVenti(config);
        }

        void Campagna(ConfigMappa config)
        {
            Tela.Riempi(C(config.Campagna));
            var lato = Tela.Larghezza;
            Tela.Tratteggio(new List<Vector2>
            {
                new(0f, 0f), new(lato, 0f), new(lato, lato), new(0f, lato),
            }, config.PassoTratteggioCampagna, config.SpessoreTratteggioCampagna, C(config.CampagnaTratteggio));
        }

        void CartaDentroLeMura(PiantaStorica pianta, ConfigMappa config)
        {
            if (pianta.Confine == null || pianta.Confine.Count < 3) return;
            Tela.Poligono(Pixel(pianta.Confine), C(config.Carta));
        }

        /// <summary>Macchie leggere di carta, con il seme fisso della config e solo sul foglio della città.</summary>
        void Macchie(ConfigMappa config)
        {
            var caso = new System.Random(config.SemeMacchie);
            var carta = C(config.Carta);
            var macchia = C(config.CartaMacchia);
            for (var i = 0; i < config.NumeroMacchie; i++)
            {
                var centro = new Vector2((float)caso.NextDouble() * Tela.Larghezza, (float)caso.NextDouble() * Tela.Altezza);
                var raggio = Mathf.Lerp(config.RaggioMacchieMinimo, config.RaggioMacchieMassimo, (float)caso.NextDouble());
                var daX = Mathf.Max(0, Mathf.FloorToInt(centro.x - raggio));
                var aX = Mathf.Min(Tela.Larghezza - 1, Mathf.CeilToInt(centro.x + raggio));
                var daY = Mathf.Max(0, Mathf.FloorToInt(centro.y - raggio));
                var aY = Mathf.Min(Tela.Altezza - 1, Mathf.CeilToInt(centro.y + raggio));
                for (var y = daY; y <= aY; y++)
                    for (var x = daX; x <= aX; x++)
                    {
                        if (Tela.Leggi(x, y).r != carta.r || Tela.Leggi(x, y).g != carta.g) continue;
                        if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro) <= raggio) Tela.Colora(x, y, macchia);
                    }
            }
        }

        void Strade(PiantaStorica pianta, ConfigMappa config)
        {
            foreach (var strada in pianta.Strade) Polilinea(strada.Punti, Spessore(strada.Larghezza), C(config.Carta));
            foreach (var piazza in pianta.Piazze)
                if (piazza.Punti.Count >= 3) Tela.Poligono(Pixel(piazza.Punti), C(config.Carta));
        }

        void Isolati(PiantaStorica pianta, ConfigMappa config)
        {
            for (var i = 0; i < pianta.Isolati.Count; i++)
            {
                var contorno = Rientrato(pianta.Isolati[i].Contorno, config.RientroIsolati);
                if (contorno.Count < 3) continue;
                var pixel = Pixel(contorno);
                Tela.Poligono(pixel, C(i % 2 == 0 ? config.IsolatoCoppo : config.IsolatoOcra));
                Tela.Tratteggio(pixel, config.PassoTratteggioIsolati, config.SpessoreTratteggioIsolati, C(config.IsolatoTratteggio));
                Contorno(pixel, config.SpessoreContorno, C(config.Inchiostro));
            }
        }

        void Buchi(PiantaStorica pianta, ConfigMappa config)
        {
            foreach (var buco in pianta.Isolati.SelectMany(i => i.Buchi))
                if (buco.Count >= 3) Tela.Poligono(Pixel(buco), C(config.Carta));
        }

        void Canali(PiantaStorica pianta, ConfigMappa config)
        {
            foreach (var canale in pianta.Canali.Concat(pianta.CanaliFuori))
            {
                if (canale.Coperto) continue;
                Polilinea(canale.Punti, Spessore(canale.Larghezza, config.SpessoreCanale), C(config.Canale));
            }
        }

        void Mura(PiantaStorica pianta, ConfigMappa config)
        {
            if (pianta.Confine == null || pianta.Confine.Count < 3) return;
            var giro = new List<Vector2>(pianta.Confine) { pianta.Confine[0] };
            Polilinea(giro, config.SpessoreMura, C(config.Mura));
        }

        /// <summary>Le porte sono varchi di carta nella cortina, con il contorno d'inchiostro.</summary>
        void Porte(PiantaStorica pianta, ConfigMappa config)
        {
            var mezzo = config.LatoPorta * 0.5f;
            foreach (var porta in pianta.Porte)
            {
                if (porta.Punti.Count == 0) continue;
                var centro = Pixel(porta.Punti[0]);
                var quadrato = new List<Vector2>
                {
                    centro + new Vector2(-mezzo, -mezzo), centro + new Vector2(mezzo, -mezzo),
                    centro + new Vector2(mezzo, mezzo), centro + new Vector2(-mezzo, mezzo),
                };
                Tela.Poligono(quadrato, C(config.Carta));
                Contorno(quadrato, config.SpessoreContorno, C(config.Inchiostro));
            }
        }

        void Cornice(float distanza, float spessore, Color32 colore)
        {
            var a = distanza;
            var b = Tela.Larghezza - distanza;
            var spigoli = new List<Vector2> { new(a, a), new(b, a), new(b, b), new(a, b) };
            Contorno(spigoli, spessore, colore);
        }

        /// <summary>
        /// Rosa dei venti a stella di otto punte piene: il nord è la più lunga, le punte si alternano fra inchiostro e
        /// rubrica e in mezzo resta il tondo scuro.
        /// </summary>
        void RosaDeiVenti(ConfigMappa config)
        {
            var centro = new Vector2(Tela.Larghezza * config.PosizioneRosa.x, Tela.Altezza * config.PosizioneRosa.y);
            for (var i = 0; i < PunteRosa; i++)
            {
                var lungo = LunghezzaPunta(i, config.RaggioRosa);
                var direzione = Direzione(i / (float)PunteRosa);
                // Ogni punta è un aquilone che si chiude nel centro: le punte non si accavallano al centro.
                var spalle = centro + direzione * (lungo * SpallaPunta) ;
                var lato = new Vector2(-direzione.y, direzione.x) * (lungo * LarghezzaPunta);
                var colore = C(i % 2 == 0 ? config.Inchiostro : config.Rubrica);
                Tela.Poligono(new List<Vector2> { centro, spalle + lato, centro + direzione * lungo, spalle - lato }, colore);
            }
            Tela.Cerchio(centro, config.RaggioCentroRosa, C(config.Inchiostro));
        }

        /// <summary>Il nord è lungo tutto il raggio, i punti cardinali un po' meno, le diagonali la metà.</summary>
        static float LunghezzaPunta(int punta, float raggio)
        {
            if (punta == 0) return raggio;
            return punta % 2 == 0 ? raggio * 0.8f : raggio * 0.55f;
        }

        static Vector2 Direzione(float frazione)
        {
            var angolo = frazione * Mathf.PI * 2f;
            return new Vector2(Mathf.Sin(angolo), Mathf.Cos(angolo));
        }

        /// <summary>Gli isolati rientrano verso il centro di poco, per lasciare il posto alle strade fra un blocco e l'altro.</summary>
        static List<Vector2> Rientrato(IReadOnlyList<Vector2> contorno, float metri)
        {
            var rientrato = new List<Vector2>(contorno.Count);
            if (contorno.Count == 0) return rientrato;
            var centro = Vector2.zero;
            foreach (var punto in contorno) centro += punto;
            centro /= contorno.Count;
            foreach (var punto in contorno)
            {
                var verso = centro - punto;
                var distanza = verso.magnitude;
                if (metri <= 0f || distanza <= QuasiZero)
                {
                    rientrato.Add(punto);
                    continue;
                }
                rientrato.Add(punto + verso / distanza * Mathf.Min(metri, distanza * RientroMassimo));
            }
            return rientrato;
        }

        float Spessore(float larghezzaMetri, float minimo = 1f) =>
            larghezzaMetri > 0f ? Mathf.Max(minimo, larghezzaMetri / MetriPerPixel) : minimo;

        void Polilinea(IReadOnlyList<Vector2> punti, float spessore, Color32 colore)
        {
            if (punti == null || punti.Count < 2) return;
            for (var i = 0; i + 1 < punti.Count; i++) Tela.Linea(Pixel(punti[i]), Pixel(punti[i + 1]), spessore, colore);
        }

        void Contorno(IReadOnlyList<Vector2> pixel, float spessore, Color32 colore)
        {
            for (var i = 0; i < pixel.Count; i++) Tela.Linea(pixel[i], pixel[(i + 1) % pixel.Count], spessore, colore);
        }

        Vector2 Pixel(Vector2 mondo) => Proiezione.InUv(mondo) * Tela.Larghezza;

        List<Vector2> Pixel(IReadOnlyList<Vector2> mondo)
        {
            var pixel = new List<Vector2>(mondo.Count);
            foreach (var punto in mondo) pixel.Add(Pixel(punto));
            return pixel;
        }

        /// <summary>Quanti pixel della tela sono di ogni categoria: serve al resoconto del builder.</summary>
        public static ConteggiMappa Conta(PiantaAntica antica, ConfigMappa config)
        {
            if (antica == null) throw new ArgumentNullException(nameof(antica));
            if (config == null) throw new ArgumentNullException(nameof(config));
            var conteggi = new ConteggiMappa();
            foreach (var pixel in antica.Tela.Pixel)
            {
                if (Uno(pixel, config.Carta, config.CartaMacchia)) conteggi.Carta++;
                else if (Uno(pixel, config.Campagna, config.CampagnaTratteggio)) conteggi.Campagna++;
                else if (Uno(pixel, config.IsolatoCoppo, config.IsolatoOcra, config.IsolatoTratteggio)) conteggi.Isolati++;
                else if (Uno(pixel, config.Canale)) conteggi.Canali++;
                else if (Uno(pixel, config.Mura)) conteggi.Mura++;
                else if (Uno(pixel, config.Inchiostro)) conteggi.Inchiostro++;
                else if (Uno(pixel, config.Rubrica)) conteggi.Rubrica++;
                else conteggi.Altro++;
            }
            return conteggi;
        }

        static bool Uno(Color32 pixel, params Color[] colori)
        {
            foreach (var colore in colori)
                if (pixel.r == C(colore).r && pixel.g == C(colore).g && pixel.b == C(colore).b) return true;
            return false;
        }
    }
}
