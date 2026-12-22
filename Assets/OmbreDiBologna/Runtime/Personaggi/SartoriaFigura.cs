using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Cuce i capi del 1506 sul corpo vestito (prompt 9.4). Ogni figura ha una veste principale: saio corto, tabarro, veste lunga o
    /// gonna col corpetto. È una <see cref="SuperficieFigura"/> che segue l'involucro del corpo, e cintura, stemma, grembiule, fascia
    /// e macchie si posano su di essa. I copricapi stanno in <see cref="CopricapiFigura"/>.
    /// </summary>
    public sealed class SartoriaFigura
    {
        const float DuePi = Mathf.PI * 2f;
        const float Gradi = Mathf.Deg2Rad;
        const float Agio = 0.008f;
        const float AgioVita = 0.004f;
        const float FasciaMisura = 0.035f;
        const float TonoValle = 0.72f;

        readonly DescrizioneFigura descrizione;
        readonly MisureFigura m;
        readonly SagomaCorpo sagoma;
        readonly bool fine;
        readonly int colonne;
        readonly DatiCapo d = new DatiCapo();
        readonly float yVita;
        readonly float yOrlo;
        readonly int pieghe;
        readonly float ampiezzaPieghe;

        SartoriaFigura(DescrizioneFigura descrizione, MisureFigura misure, SagomaCorpo sagoma, bool fine)
        {
            this.descrizione = descrizione;
            m = misure;
            this.sagoma = sagoma;
            this.fine = fine;
            colonne = fine ? 24 : 10;
            yVita = Mathf.Lerp(m.YBacino, m.YPetto, 0.45f);
            var lunga = descrizione.VesteLunga;
            yOrlo = lunga ? m.YCaviglia + (descrizione.Corpo == CorpoFigura.Femmina ? 0.0f : 0.03f)
                : Mathf.Lerp(m.YBacino, m.YGinocchio, descrizione.HaCapo(CapoFigura.TabarroPartito) ? 0.62f : 0.42f);
            pieghe = fine ? 12 : 5;
            ampiezzaPieghe = lunga ? 0.055f : 0.04f;
            Veste = Superficie();
        }

        public SuperficieFigura Veste { get; }
        public float YOrlo => yOrlo;

        public static DatiCapo Cuci(DescrizioneFigura descrizione, MisureFigura misure, SagomaCorpo sagoma, bool fine,
            out SuperficieFigura veste)
        {
            var sarta = new SartoriaFigura(descrizione, misure, sagoma, fine);
            sarta.VestePrincipale();
            ArtiFigura.Maniche(sarta.d, descrizione, misure, sagoma, fine);
            if (!descrizione.VesteLunga) ArtiFigura.Calze(sarta.d, misure, sagoma, sarta.YOrlo + 0.12f, fine);
            ArtiFigura.Scarpe(sarta.d, misure, sagoma, fine);
            if (!fine)
            {
                ArtiFigura.Mani(sarta.d, descrizione, misure, sagoma);
                TestaMedia.Cuci(sarta.d, descrizione, misure, sagoma);
            }
            sarta.Cintura();
            if (fine) sarta.Colletto();
            if (descrizione.HaCapo(CapoFigura.StemmaPetto)) sarta.Stemma();
            if (descrizione.HaCapo(CapoFigura.Fascia)) sarta.FasciaTracolla();
            if (descrizione.HaCapo(CapoFigura.Grembiule)) sarta.Grembiule(fine);
            if (descrizione.HaCapo(CapoFigura.ManichePendenti)) sarta.ManichePendenti(fine);
            if (descrizione.HaCapo(CapoFigura.MantelloCorto)) sarta.MantelloCorto(fine);
            if (descrizione.HaCapo(CapoFigura.Mozzetta)) sarta.Mozzetta();
            CopricapiFigura.Cuci(sarta.d, descrizione, misure, sagoma, fine);
            veste = sarta.Veste;
            return sarta.d;
        }

        PesoOsso[] Pesi(Vector3 p) => FaldeFigura.PesiVeste(m, p.y, p.x);

        // ---------- la veste principale ----------

        SuperficieFigura Superficie()
        {
            var centro = new Vector2(0f, sagoma.Centro(ParteCorpo.Tronco, m.YBacino, m.YSpalle).y);
            var s = new SuperficieFigura(centro);
            float Busto(float y, float a) => sagoma.Raggio(ParteCorpo.Busto, centro, y, FasciaMisura, a);
            float Tronco(float y, float a) => sagoma.Raggio(ParteCorpo.Tronco, centro, y, FasciaMisura, a);
            var yCollo = m.YCollo + 0.01f;
            s.Aggiungi(yCollo, a => sagoma.Raggio(ParteCorpo.Collo, centro, yCollo + 0.03f, 0.04f, a) + 0.012f);
            var ySpalla = m.YSpalle + 0.03f;
            s.Aggiungi(Mathf.Lerp(yCollo, ySpalla, 0.6f), a => Mathf.Lerp(sagoma.Raggio(ParteCorpo.Collo, centro, yCollo + 0.03f, 0.04f, a),
                Busto(ySpalla, a), 0.55f) + Agio);
            s.Aggiungi(ySpalla, a => Busto(ySpalla - 0.01f, a) + Agio);
            s.Aggiungi(m.YSpalle - 0.05f, a => Busto(m.YSpalle - 0.05f, a) + Agio);
            foreach (var t in new[] { 0.55f, 0f })
            {
                var y = Mathf.Lerp(m.YPetto, m.YSpalle - 0.05f, t);
                s.Aggiungi(y, a => Tronco(y, a) + Agio);
            }
            s.Aggiungi(yVita, a => Tronco(yVita, a) + AgioVita);
            Gonna(s, centro);
            return s;
        }

        /// <summary>Dalla vita in giù la stoffa cade: mai più stretta di sopra, larga almeno quanto le gambe, con le pieghe che crescono verso l'orlo.</summary>
        void Gonna(SuperficieFigura s, Vector2 centro)
        {
            var yAnca = m.YBacino - 0.02f;
            float Anca(float a) => Mathf.Max(sagoma.Raggio(ParteCorpo.Tronco | ParteCorpo.Gambe, centro, yAnca, 0.06f, a),
                sagoma.Raggio(ParteCorpo.Tronco, centro, yVita, FasciaMisura, a)) + 0.012f;
            s.Aggiungi(Mathf.Lerp(yVita, yAnca, 0.35f), a => Mathf.Lerp(sagoma.Raggio(ParteCorpo.Tronco, centro, yVita, FasciaMisura, a), Anca(a), 0.6f) + 0.01f);
            var svasatura = descrizione.Corpo == CorpoFigura.Femmina ? 0.55f : descrizione.VesteLunga ? 0.34f : 0.5f;
            var righe = descrizione.VesteLunga ? 5 : 3;
            for (var r = 0; r < righe; r++)
            {
                var t = r / (float)(righe - 1);
                var y = Mathf.Lerp(yAnca, yOrlo, t);
                var giu = (yAnca - y) * svasatura;
                s.Aggiungi(y, a =>
                {
                    var gamba = sagoma.Raggio(ParteCorpo.Gambe, centro, y, 0.05f, a) + 0.02f;
                    var liscio = Mathf.Max(Anca(a) + giu * (descrizione.VesteLunga ? 0.55f : 0.6f), gamba);
                    return liscio * (1f + ampiezzaPieghe * Mathf.Lerp(0.35f, 1f, t) * Mathf.Cos(a * pieghe));
                });
            }
        }

        void VestePrincipale()
        {
            var righe = Veste.Anelli;
            var p = new Vector3[righe, colonne];
            for (var r = 0; r < righe; r++)
            for (var c = 0; c < colonne; c++)
                p[r, c] = Veste.Punto(Veste.Quota(r), Angolo(c));
            StoffaFigura.Griglia(d, p, Tono, ZonaVeste, Pesi, true);
        }

        float Angolo(int colonna) => colonna * DuePi / colonne;

        /// <summary>Il chiaroscuro dipinto: valli delle pieghe, ombra sotto la cintura, l'orlo più scuro, i fianchi sotto le braccia.</summary>
        float Tono(int r, int c)
        {
            var y = Veste.Quota(r);
            var tono = 1f;
            if (y < yVita)
            {
                var giu = Mathf.InverseLerp(yVita, yOrlo, y);
                var valle = 0.5f - 0.5f * Mathf.Cos(Angolo(c) * pieghe);
                tono *= Mathf.Lerp(1f, TonoValle, valle * Mathf.Lerp(0.6f, 1f, giu));
                tono *= Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(giu * 5f));
                if (r == Veste.Anelli - 1) tono *= 0.85f;
            }
            else if (y < m.YSpalle - 0.06f) tono *= Mathf.Lerp(1f, 0.82f, Mathf.Abs(Mathf.Sin(Angolo(c))));
            return tono;
        }

        ZonaFigura ZonaVeste(int r, int c)
        {
            var angolo = (c + 0.5f) * DuePi / colonne;
            var davanti = Mathf.Min(angolo, DuePi - angolo);
            var y = 0.5f * (Veste.Quota(r) + Veste.Quota(r + 1));
            if (descrizione.HaCapo(CapoFigura.TabarroPartito))
                return Mathf.Sin(angolo) * m.SegnoSinistra > 0f ? ZonaFigura.VesteSecondaria : ZonaFigura.Veste;
            if (descrizione.HaCapo(CapoFigura.GonnaLunga))
            {
                if (y < yVita) return ZonaFigura.Veste;
                return davanti < 48f * Gradi && y > Mathf.Lerp(m.YPetto, m.YSpalle, 0.7f) ? ZonaFigura.Bianco : ZonaFigura.VesteSecondaria;
            }
            if (descrizione.HaCapo(CapoFigura.VesteLungaMaschile) && davanti < DuePi / colonne) return ZonaFigura.VesteSecondaria;
            return ZonaFigura.Veste;
        }

        void Cintura()
        {
            var alta = descrizione.VesteLunga ? 0.012f : 0.018f;
            Anello(yVita + alta, yVita - alta, 0.007f, ZonaFigura.Cuoio);
        }

        void Anello(float su, float giu, float fuori, ZonaFigura zona)
        {
            var profilo = fine ? new[] { (su, -0.004f), (su, fuori), (giu, fuori), (giu, -0.004f) } : new[] { (su, fuori), (giu, fuori) };
            var p = new Vector3[profilo.Length, colonne];
            for (var r = 0; r < profilo.Length; r++)
            for (var c = 0; c < colonne; c++)
                p[r, c] = Veste.Punto(profilo[r].Item1, Angolo(c), profilo[r].Item2);
            StoffaFigura.Griglia(d, p, (r, c) => r < profilo.Length / 2 ? 1f : 0.8f, (r, c) => zona, Pesi, true);
        }

        /// <summary>La camicia che spunta dallo scollo.</summary>
        void Colletto()
        {
            var lati = colonne / 2;
            var centro = sagoma.Centro(ParteCorpo.Collo, m.YCollo, m.YCollo + 0.06f);
            var p = new Vector3[2, lati];
            for (var c = 0; c < lati; c++)
            {
                var a = c * DuePi / lati;
                var raggio = sagoma.Raggio(ParteCorpo.Collo, centro, m.YCollo + 0.035f, 0.03f, a);
                p[0, c] = SuperficieFigura.Punto(centro, raggio + 0.012f, m.YCollo + 0.045f, a);
                p[1, c] = SuperficieFigura.Punto(centro, raggio + 0.016f, m.YCollo - 0.005f, a);
            }
            StoffaFigura.Griglia(d, p, (r, c) => r == 0 ? 1f : 0.8f, (r, c) => ZonaFigura.Bianco, _ => Osso("neck_01"), true, true);
        }

        static PesoOsso[] Osso(string nome) => new[] { new PesoOsso(nome, 1f) };

        // ---------- sopra la veste ----------

        /// <summary>Lo scudo inventato dell'Ordine del Torrione: una torre mozza chiara in campo scuro.</summary>
        void Stemma()
        {
            var y = Mathf.Lerp(m.YPetto, m.YSpalle, 0.48f);
            Scudo(y, 0.022f, 1.14f, ZonaFigura.Oro);
            Scudo(y, 0.026f, 1f, ZonaFigura.Stemma);
            void Pezzo(params Vector2[] punti) => StoffaFigura.Toppa(d, Veste, 0f, y, 0.031f, ZonaFigura.Bianco, Pesi, punti);
            Pezzo(new Vector2(-0.034f, -0.05f), new Vector2(0.034f, -0.05f), new Vector2(0.026f, 0.022f), new Vector2(-0.026f, 0.022f));
            Pezzo(new Vector2(-0.036f, 0.022f), new Vector2(-0.008f, 0.022f), new Vector2(-0.012f, 0.052f), new Vector2(-0.036f, 0.062f));
            Pezzo(new Vector2(0.008f, 0.022f), new Vector2(0.036f, 0.022f), new Vector2(0.036f, 0.034f), new Vector2(0.012f, 0.044f));
        }

        void Scudo(float y, float fuori, float scala, ZonaFigura zona) =>
            StoffaFigura.Toppa(d, Veste, 0f, y, fuori, zona, Pesi,
                new Vector2(-0.074f, 0.08f) * scala, new Vector2(-0.074f, -0.02f) * scala, new Vector2(-0.045f, -0.075f) * scala,
                new Vector2(0f, -0.105f) * scala, new Vector2(0.045f, -0.075f) * scala, new Vector2(0.074f, -0.02f) * scala,
                new Vector2(0.074f, 0.08f) * scala);

        /// <summary>La tracolla del capitano: dalla spalla sinistra al fianco destro, davanti e dietro.</summary>
        void FasciaTracolla()
        {
            var passi = fine ? 28 : 12;
            var linea = new List<Vector3>();
            var angoli = new List<float>();
            for (var i = 0; i <= passi; i++)
            {
                // Un giro intero attorno al busto: alta sulla spalla sinistra, bassa sul fianco destro.
                var a = m.SegnoSinistra * 90f * Gradi + i * DuePi / passi;
                var alto = 0.5f + 0.5f * Mathf.Cos(a - m.SegnoSinistra * 90f * Gradi);
                linea.Add(Veste.Punto(Mathf.Lerp(yVita - 0.02f, Mathf.Lerp(m.YSpalle, m.YCollo, 0.45f), alto), a, 0.02f));
                angoli.Add(a);
            }
            var p = new Vector3[2, linea.Count];
            for (var i = 0; i < linea.Count; i++)
            {
                p[0, i] = Veste.Punto(Mathf.Min(Veste.Alto, linea[i].y + 0.05f), angoli[i], 0.02f);
                p[1, i] = Veste.Punto(linea[i].y - 0.05f, angoli[i], 0.02f);
            }
            StoffaFigura.Griglia(d, p, (r, c) => r == 0 ? 1f : 0.82f, (r, c) => ZonaFigura.Fascia, Pesi, false, true);
        }

        void Grembiule(bool fine)
        {
            var righe = fine ? 6 : 3;
            var larghe = fine ? 9 : 5;
            var mezzo = fine ? 60f : 72f;
            var yBasso = Mathf.Lerp(m.YGinocchio, yOrlo, descrizione.VesteLunga ? 0.35f : -0.2f);
            yBasso = Mathf.Max(yBasso, Veste.Basso + 0.01f);
            var p = new Vector3[righe, larghe];
            for (var r = 0; r < righe; r++)
            for (var c = 0; c < larghe; c++)
            {
                var a = Mathf.Lerp(-mezzo, mezzo, c / (float)(larghe - 1)) * Gradi;
                p[r, c] = Veste.Punto(Mathf.Lerp(yVita + 0.01f, yBasso, r / (float)(righe - 1)), a, 0.02f);
            }
            StoffaFigura.Griglia(d, p, (r, c) => (c % 2 == 0 ? 1f : 0.88f) * (r == 0 ? 0.85f : 1f), (r, c) => ZonaFigura.Grembiule, Pesi, false, true);
            if (descrizione.ManiTinte) Macchie(yBasso, fine);
        }

        /// <summary>Schizzi dei tre colori delle vasche: macchie irregolari con seme fisso.</summary>
        void Macchie(float yBasso, bool fine)
        {
            var zone = new[] { ZonaFigura.MacchiaGuado, ZonaFigura.MacchiaRobbia, ZonaFigura.MacchiaGuaderella };
            var quante = fine ? 11 : 4;
            for (var i = 0; i < quante; i++)
            {
                var y = Mathf.Lerp(yVita - 0.08f, yBasso + 0.07f, Mathf.Repeat(i * 0.382f + 0.1f, 1f));
                var a = Mathf.Lerp(-44f, 44f, Mathf.Repeat(i * i * 0.37f + 0.2f, 1f)) * Gradi;
                var grande = Mathf.Lerp(0.022f, 0.052f, Mathf.Repeat(i * 0.73f, 1f));
                var punti = new Vector2[7];
                for (var k = 0; k < punti.Length; k++)
                {
                    var giro = k * DuePi / punti.Length;
                    var raggio = grande * Mathf.Lerp(0.72f, 1.2f, Mathf.Repeat((i * 7 + k * 3) * 0.37f, 1f));
                    punti[k] = new Vector2(Mathf.Cos(giro) * raggio, Mathf.Sin(giro) * raggio * 1.25f);
                }
                StoffaFigura.Toppa(d, Veste, a, y, 0.031f, zone[i % zone.Length], Pesi, punti);
            }
        }

        /// <summary>Le maniche delle robe dei signori: aperte al gomito, il braccio esce e la stoffa pende vuota fino a mezza coscia.</summary>
        void ManichePendenti(bool fine)
        {
            var lati = fine ? 8 : 5;
            var yGomito = m.YSpalle - 0.27f;
            for (var lato = -1; lato <= 1; lato += 2)
            {
                var osso = "upperarm" + FaldeFigura.Lato(m, lato);
                var alto = sagoma.Centro(ParteCorpo.BraccioAlto, m.YSpalle - 0.12f, m.YSpalle, lato);
                var basso = sagoma.Centro(ParteCorpo.BraccioAlto | ParteCorpo.Avambraccio, yGomito - 0.04f, yGomito + 0.04f, lato);
                var righe = new (float Y, Vector2 Centro, float Rx, float Rz)[]
                {
                    (yGomito + 0.09f, Vector2.Lerp(basso, alto, 0.3f), 0.074f, 0.08f),
                    (yGomito + 0.02f, basso + new Vector2(0f, -0.02f), 0.078f, 0.1f),
                    (yGomito - 0.12f, basso + new Vector2(lato * 0.015f, -0.075f), 0.035f, 0.095f),
                    (m.YGinocchio + 0.16f, basso + new Vector2(lato * 0.03f, -0.09f), 0.03f, 0.1f),
                };
                var p = new Vector3[righe.Length, lati];
                for (var r = 0; r < righe.Length; r++)
                for (var c = 0; c < lati; c++)
                {
                    var a = c * DuePi / lati;
                    p[r, c] = new Vector3(righe[r].Centro.x + Mathf.Sin(a) * righe[r].Rx, righe[r].Y, righe[r].Centro.y + Mathf.Cos(a) * righe[r].Rz);
                }
                StoffaFigura.Griglia(d, p, (r, c) => (c % 2 == 0 ? 1f : 0.86f) * (r == righe.Length - 1 ? 0.8f : 1f),
                    (r, c) => ZonaFigura.Mantello, _ => Osso(osso), true, true);
            }
        }

        // ---------- panni che cadono dalle spalle ----------

        /// <summary>
        /// Un panno che scende dal collo: a ogni quota sta fuori da tutto quello che ha sopra, braccia comprese, e si allarga un poco.
        /// </summary>
        static readonly (float Sopra, float Larga)[] CrestaFine = { (0f, 0f), (0.075f, 0.5f), (0.04f, 0.86f) };
        static readonly (float Sopra, float Larga)[] CrestaRada = { (0f, 0f), (0.055f, 0.78f) };

        void Drappo(float yBasso, int righe, int larghe, Func<float, float> da, Func<float, float> a, float allarga, float onda,
            ZonaFigura zona, bool chiuso, float fuori)
        {
            var centro = Veste.Centro;
            var p = new Vector3[righe, larghe];
            var ampiezza = new float[larghe];
            // Quota sopra le spalle e quanto è già larga la stoffa (0 collo, 1 spalla piena): la spalla scende tonda, non a scatola.
            var cresta = fine ? CrestaFine : CrestaRada;
            var spalla = cresta.Length;
            for (var r = 0; r < righe; r++)
            {
                var t = r / (float)(righe - 1);
                // Collo, cresta della spalla, spalla piena, poi giù fino all'orlo.
                var y = r < spalla ? r == 0 ? m.YCollo + 0.02f : m.YSpalle + cresta[r].Sopra
                    : Mathf.Lerp(m.YSpalle - 0.035f, yBasso, (r - spalla) / (float)(righe - 1 - spalla));
                for (var c = 0; c < larghe; c++)
                {
                    var angolo = Mathf.Lerp(da(t), a(t), c / (float)(chiuso ? larghe : larghe - 1)) * Gradi;
                    var parti = r < spalla ? ParteCorpo.Collo : ParteCorpo.Busto | ParteCorpo.BraccioAlto | (y < m.YSpalle - 0.2f ? ParteCorpo.Avambraccio : 0);
                    var corpo = sagoma.Raggio(parti, centro, r < spalla ? m.YCollo + 0.03f : y, 0.05f, angolo);
                    if (r > 0 && r < spalla)
                        corpo = Mathf.Lerp(corpo, sagoma.Raggio(ParteCorpo.Busto | ParteCorpo.BraccioAlto, centro, m.YSpalle, 0.05f, angolo), cresta[r].Larga);
                    if (r >= spalla && y <= Veste.Alto && y >= Veste.Basso) corpo = Mathf.Max(corpo, Veste.Raggio(y, angolo));
                    ampiezza[c] = Mathf.Max(ampiezza[c], corpo + fuori);
                    var piega = 1f + onda * t * (c % 2 == 0 ? 1f : -1f);
                    p[r, c] = SuperficieFigura.Punto(centro, ampiezza[c] * piega + allarga * t, y, angolo);
                }
            }
            StoffaFigura.Griglia(d, p, (r, c) => (c % 2 == 0 ? 1f : Mathf.Lerp(0.95f, 0.75f, r / (float)(righe - 1))) * (r == righe - 1 ? 0.85f : 1f),
                (r, c) => zona, Pesi, chiuso, fine);
        }

        /// <summary>Il mantello corto di Lucio: fermato sulla spalla destra, copre la sinistra e la schiena e lascia vedere il petto.</summary>
        void MantelloCorto(bool fine)
        {
            var yBasso = Mathf.Lerp(m.YBacino, m.YGinocchio, 0.3f);
            // Con la sinistra a x negativo il panno va dal fianco destro dietro (angolo 110) a quello sinistro davanti (330).
            var s = m.SegnoSinistra;
            float Da(float t) => s < 0f ? Mathf.Lerp(62f, 128f, t) : Mathf.Lerp(18f, 48f, t);
            float A(float t) => s < 0f ? Mathf.Lerp(342f, 312f, t) : Mathf.Lerp(298f, 232f, t);
            Drappo(yBasso, fine ? 8 : 5, fine ? 15 : 7, Da, A, 0.03f, 0.035f, ZonaFigura.Mantello, false, fine ? 0.03f : 0.05f);
            var angolo = (s < 0f ? 48f : 312f) * Gradi;
            StoffaFigura.Toppa(d, Veste, angolo, m.YSpalle + 0.02f, 0.045f, ZonaFigura.Oro, Pesi,
                new Vector2(0f, -0.024f), new Vector2(0.024f, 0f), new Vector2(0f, 0.024f), new Vector2(-0.024f, 0f));
        }

        void Mozzetta() =>
            Drappo(m.YPetto - 0.02f, fine ? 6 : 4, colonne, _ => 0f, _ => 360f, 0.015f, 0.012f, ZonaFigura.Mantello, true, 0.03f);
    }
}
