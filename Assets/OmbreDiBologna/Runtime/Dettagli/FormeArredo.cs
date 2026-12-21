using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Materiale con cui si veste una parte di una forma d'arredo (l'Editor lo traduce nei materiali veri).</summary>
    public enum MaterialeArredo
    {
        Legno,
        Pietra,
        Coppi,
        Mattone,
        Atlante,
        TelaBlu,
        TelaRossa,
        TelaBianca,
        TelaAvorio,
    }

    /// <summary>Una parte di una forma d'arredo: mesh pura, materiale e se è un solido chiuso da controllare.</summary>
    public sealed class PezzoForma
    {
        public string Nome = string.Empty;
        public DatiMesh Dati = new();
        public MaterialeArredo Materiale;
        public string Riquadro = string.Empty;
        public bool Chiusa;
    }

    /// <summary>Un tronco della catasta: centro della testa, diametro e lunghezza.</summary>
    public readonly struct TroncoCatasta
    {
        public readonly Vector3 Centro;
        public readonly float Diametro;
        public readonly float Lunghezza;

        public TroncoCatasta(Vector3 centro, float diametro, float lunghezza)
        {
            Centro = centro;
            Diametro = diametro;
            Lunghezza = lunghezza;
        }
    }

    /// <summary>
    /// La geometria pura delle forme d'arredo fatte da codice: botti, casse, secchi, panche, cataste di tronchi,
    /// sacchi, carri, pozze, panni stesi, stenditoi ed edicole. Nessun materiale né scena: solo <see cref="DatiMesh"/>
    /// con normali coerenti col verso dei triangoli.
    /// </summary>
    public static class FormeArredo
    {
        public static float LarghezzaTotaleEdicola(ConfigArredo c) => c.LarghezzaEdicola + c.SporgenzaTettoEdicola * 2f;
        public static float AltezzaTotaleEdicola(ConfigArredo c) => c.AltezzaEdicola + c.AltezzaTettoEdicola + c.AltezzaCroceEdicola;

        public static List<TroncoCatasta> TronchiCatasta(ConfigArredo c)
        {
            var tronchi = new List<TroncoCatasta>();
            var d = c.DiametroTronco;
            var spaziatura = d * Mathf.Sqrt(3f) * 0.5f;
            var file = new[] { 4, 3, 2 };
            for (var riga = 0; riga < file.Length; riga++)
            {
                var quanti = file[riga];
                var y = (riga + 0.5f) * spaziatura;
                for (var i = 0; i < quanti; i++)
                {
                    var z = (i - (quanti - 1) * 0.5f) * d;
                    tronchi.Add(new TroncoCatasta(new Vector3(0f, y, z), d, c.LunghezzaCatasta));
                }
            }
            return tronchi;
        }

        public static List<PezzoForma> Crea(TipoArredo tipo, PostoArredo posto, ConfigArredo c) => tipo switch
        {
            TipoArredo.Botte => Botte(posto, c),
            TipoArredo.Cassa => Cassa(posto, c),
            TipoArredo.Secchio => Secchio(posto, c),
            TipoArredo.Panca => Panca(posto, c),
            TipoArredo.CatastaLegna => Catasta(posto, c),
            TipoArredo.SaccoCesta => Sacco(posto, c),
            TipoArredo.Carro => Carro(posto, c),
            TipoArredo.Pozzo => Pozzo(posto, c),
            TipoArredo.PanniStesi => PanniStesi(posto, c),
            TipoArredo.Stenditoi => Stenditoi(posto, c),
            TipoArredo.Edicola => Edicola(posto, c),
            _ => new List<PezzoForma>(),
        };

        static List<PezzoForma> Botte(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var quanti = Mathf.Max(1, posto.Quantita);
            var passo = posto.Misura.x / quanti;
            for (var i = 0; i < quanti; i++)
            {
                var mesh = new DatiMesh();
                var x = -posto.Misura.x * 0.5f + passo * (i + 0.5f);
                var raggio = Mathf.Min(c.LatoBotte * 0.46f, passo * 0.44f);
                FormeTornite.Botte(mesh, x, raggio, c.AltezzaBotte);
                parti.Add(new PezzoForma { Nome = $"Botte {i}", Dati = mesh, Materiale = MaterialeArredo.Legno, Chiusa = true });
            }
            return parti;
        }

        static List<PezzoForma> Cassa(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var quanti = Mathf.Max(1, posto.Quantita);
            var passo = posto.Misura.x / quanti;
            for (var i = 0; i < quanti; i++)
            {
                var mesh = new DatiMesh();
                var x = -posto.Misura.x * 0.5f + passo * (i + 0.5f);
                var meta = Mathf.Min(passo * 0.44f, c.LatoCassa * 0.5f);
                GeometriaDettagli.Scatola(mesh, x - meta, x + meta, 0f, c.AltezzaCassa, -c.ProfonditaCassa * 0.5f,
                    c.ProfonditaCassa * 0.5f);
                parti.Add(new PezzoForma { Nome = $"Cassa {i}", Dati = mesh, Materiale = MaterialeArredo.Legno, Chiusa = true });
            }
            return parti;
        }

        static List<PezzoForma> Secchio(PostoArredo posto, ConfigArredo c)
        {
            var mesh = new DatiMesh();
            Cilindro(mesh, 0f, 0f, c.LatoSecchio * 0.44f, 0f, c.AltezzaSecchio, 8);
            return new List<PezzoForma> { new() { Nome = "Secchio", Dati = mesh, Materiale = MaterialeArredo.Legno, Chiusa = true } };
        }

        static List<PezzoForma> Panca(PostoArredo posto, ConfigArredo c)
        {
            var mesh = new DatiMesh();
            var meta = c.LunghezzaPanca * 0.5f;
            var d = c.ProfonditaPanca * 0.5f;
            GeometriaDettagli.Scatola(mesh, -meta, meta, c.AltezzaPanca * 0.55f, c.AltezzaPanca, -d, d);
            foreach (var x in new[] { -meta + 0.15f, meta - 0.15f })
                GeometriaDettagli.Scatola(mesh, x - 0.08f, x + 0.08f, 0f, c.AltezzaPanca * 0.55f, -d + 0.05f, d - 0.05f);
            return new List<PezzoForma> { new() { Nome = "Panca", Dati = mesh, Materiale = MaterialeArredo.Legno, Chiusa = true } };
        }

        static List<PezzoForma> Catasta(PostoArredo posto, ConfigArredo c)
        {
            var mesh = new DatiMesh();
            var meta = c.LunghezzaCatasta * 0.5f;
            foreach (var tronco in TronchiCatasta(c))
                PrismaEsagonale(mesh, -meta, meta, tronco.Centro.y, tronco.Centro.z, tronco.Diametro * 0.5f);
            return new List<PezzoForma> { new() { Nome = "Catasta di legna", Dati = mesh, Materiale = MaterialeArredo.Legno, Chiusa = true } };
        }

        static List<PezzoForma> Sacco(PostoArredo posto, ConfigArredo c)
        {
            var mesh = new DatiMesh();
            FormeTornite.Sacco(mesh, c.LarghezzaSacco * 0.45f, c.AltezzaSacco);
            return new List<PezzoForma> { new() { Nome = "Sacco", Dati = mesh, Materiale = MaterialeArredo.TelaAvorio, Chiusa = true } };
        }

        static List<PezzoForma> Carro(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var semif = c.LunghezzaCarro * 0.5f;
            var mezzaLarghezza = c.LarghezzaCarro * 0.5f;
            var raggioRuota = c.DiametroRuotaCarro * 0.5f;
            var spessoreRuota = c.SpessoreRuotaCarro;
            var zRuota = mezzaLarghezza - spessoreRuota * 0.5f;
            var mezzaPiattaforma = mezzaLarghezza - spessoreRuota;
            var yPianale = c.PianaleCarro;
            var spessorePianale = c.SpessorePianaleCarro;
            var spessoreStanga = c.LarghezzaStangaCarro;
            var yStanga = yPianale - spessorePianale * 0.5f;
            var caduta = yStanga - spessoreStanga * 0.5f;
            var avanzamento = Mathf.Sqrt(Mathf.Max(0.01f, c.StangaCarro * c.StangaCarro - caduta * caduta));
            var xFronte = semif - avanzamento;
            var xDietro = -semif;
            var xCentro = (xFronte + xDietro) * 0.5f;

            var pianale = new DatiMesh();
            GeometriaDettagli.Scatola(pianale, xDietro, xFronte, yPianale - spessorePianale, yPianale,
                -mezzaPiattaforma, mezzaPiattaforma);
            parti.Add(new PezzoForma { Nome = "Pianale", Dati = pianale, Materiale = MaterialeArredo.Legno, Chiusa = true });

            var sponde = new DatiMesh();
            var spessoreSponda = 0.05f;
            foreach (var segno in new[] { -1f, 1f })
            {
                var z0 = segno > 0f ? mezzaPiattaforma - spessoreSponda : -mezzaPiattaforma;
                var z1 = segno > 0f ? mezzaPiattaforma : -mezzaPiattaforma + spessoreSponda;
                GeometriaDettagli.Scatola(sponde, xDietro, xFronte, yPianale, yPianale + c.AltezzaSpondeCarro, z0, z1);
            }
            GeometriaDettagli.Scatola(sponde, xDietro, xDietro + spessoreSponda, yPianale, yPianale + c.AltezzaSpondeCarro,
                -mezzaPiattaforma, mezzaPiattaforma);
            parti.Add(new PezzoForma { Nome = "Sponde", Dati = sponde, Materiale = MaterialeArredo.Legno, Chiusa = true });

            var stanghe = new DatiMesh();
            foreach (var z in new[] { -mezzaPiattaforma * 0.6f, mezzaPiattaforma * 0.6f })
                TraveTraPunti(stanghe, new Vector3(xFronte, yStanga, z), new Vector3(semif, spessoreStanga * 0.5f, z),
                    spessoreStanga, spessoreStanga);
            parti.Add(new PezzoForma { Nome = "Stanghe", Dati = stanghe, Materiale = MaterialeArredo.Legno, Chiusa = true });

            foreach (var segno in new[] { -1f, 1f })
            {
                var ruota = new DatiMesh();
                var centroZ = segno * zRuota;
                DiscoAssiale(ruota, xCentro, raggioRuota, centroZ - spessoreRuota * 0.5f, centroZ + spessoreRuota * 0.5f,
                    raggioRuota, 12);
                parti.Add(new PezzoForma
                {
                    Nome = segno < 0f ? "Ruota sinistra" : "Ruota destra", Dati = ruota,
                    Materiale = MaterialeArredo.Legno, Chiusa = true,
                });
            }

            var asse = new DatiMesh();
            GeometriaDettagli.Scatola(asse, xCentro - 0.03f, xCentro + 0.03f, raggioRuota - 0.03f, raggioRuota + 0.03f,
                -zRuota, zRuota);
            parti.Add(new PezzoForma { Nome = "Asse del carro", Dati = asse, Materiale = MaterialeArredo.Legno, Chiusa = true });
            return parti;
        }

        static List<PezzoForma> Pozzo(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var raggio = c.LatoPozzo * 0.42f;
            var pietra = new DatiMesh();
            Cilindro(pietra, 0f, 0f, raggio, 0f, 0.85f, 8);
            foreach (var x in new[] { -raggio * 0.85f, raggio * 0.85f })
                GeometriaDettagli.Scatola(pietra, x - 0.07f, x + 0.07f, 0.85f, 2.3f, -0.07f, 0.07f);
            parti.Add(new PezzoForma { Nome = "Vera del pozzo", Dati = pietra, Materiale = MaterialeArredo.Pietra, Chiusa = true });
            var coppi = new DatiMesh();
            GeometriaDettagli.Scatola(coppi, -raggio - 0.15f, raggio + 0.15f, 2.3f, 2.45f, -raggio - 0.1f, raggio + 0.1f);
            parti.Add(new PezzoForma { Nome = "Tettuccio del pozzo", Dati = coppi, Materiale = MaterialeArredo.Coppi, Chiusa = true });
            var legno = new DatiMesh();
            GeometriaDettagli.Scatola(legno, -raggio * 0.85f, raggio * 0.85f, 2.1f, 2.18f, -0.05f, 0.05f);
            parti.Add(new PezzoForma { Nome = "Carrucola", Dati = legno, Materiale = MaterialeArredo.Legno, Chiusa = true });
            return parti;
        }

        static List<PezzoForma> PanniStesi(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var lunga = Mathf.Max(0.5f, posto.Misura.x);
            var tratti = Mathf.Clamp(c.SegmentiCatenariaPanni, 3, 4);
            for (var i = 0; i < tratti; i++)
            {
                var x0 = -lunga * 0.5f + lunga * i / tratti;
                var x1 = -lunga * 0.5f + lunga * (i + 1) / tratti;
                var mesh = new DatiMesh();
                TraveTraPunti(mesh, new Vector3(x0, QuotaCorda(x0, lunga, c), 0f), new Vector3(x1, QuotaCorda(x1, lunga, c), 0f),
                    0.03f, 0.03f);
                parti.Add(new PezzoForma { Nome = $"Corda dei panni {i}", Dati = mesh, Materiale = MaterialeArredo.Legno, Chiusa = true });
            }
            var colori = new[]
            {
                MaterialeArredo.TelaBianca, MaterialeArredo.TelaAvorio, MaterialeArredo.TelaBlu, MaterialeArredo.TelaRossa,
            };
            var x = -lunga * 0.5f + c.MarginePanno;
            var indice = 0;
            while (x < lunga * 0.5f - c.MarginePanno && indice < 32)
            {
                var dado = Hash01(posto.Seme * 131 + indice * 17 + 5);
                var larghezza = Mathf.Lerp(c.LarghezzaPannoMinima, c.LarghezzaPannoMassima, dado);
                if (x + larghezza > lunga * 0.5f - c.MarginePanno * 0.5f) break;
                var centro = x + larghezza * 0.5f;
                var cima = QuotaCorda(centro, lunga, c);
                var basso = Mathf.Max(0.2f, cima - c.AltezzaPanno);
                var tela = new DatiMesh();
                GeometriaDettagli.Fronte(tela, centro - larghezza * 0.5f, centro + larghezza * 0.5f, basso, cima, 0.02f);
                GeometriaDettagli.Retro(tela, centro - larghezza * 0.5f, centro + larghezza * 0.5f, basso, cima, 0.02f);
                var colore = colori[((posto.Seme + indice) % colori.Length + colori.Length) % colori.Length];
                parti.Add(new PezzoForma { Nome = $"Panno {indice}", Dati = tela, Materiale = colore });
                x += larghezza + c.DistanzaTraPanni + dado * 0.2f;
                indice++;
            }
            return parti;
        }

        static float QuotaCorda(float x, float lunga, ConfigArredo c)
        {
            var t = lunga <= 1e-4f ? 0f : 2f * x / lunga;
            return c.AltezzaPanniStesi - c.CatenariaPanni * (1f - t * t);
        }

        static List<PezzoForma> Stenditoi(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var lunga = c.LunghezzaStenditoi * 0.5f;
            var legno = new DatiMesh();
            foreach (var z in new[] { -lunga, lunga })
                GeometriaDettagli.Scatola(legno, -0.07f, 0.07f, 0f, c.AltezzaStenditoi, z - 0.07f, z + 0.07f);
            GeometriaDettagli.Scatola(legno, -0.05f, 0.05f, c.AltezzaStenditoi - 0.1f, c.AltezzaStenditoi, -lunga, lunga);
            parti.Add(new PezzoForma { Nome = "Pali dello stenditoio", Dati = legno, Materiale = MaterialeArredo.Legno, Chiusa = true });
            var colori = new[]
            {
                MaterialeArredo.TelaBianca, MaterialeArredo.TelaAvorio, MaterialeArredo.TelaBlu, MaterialeArredo.TelaRossa,
            };
            var teli = 3;
            for (var i = 0; i < teli; i++)
            {
                var z0 = -lunga + 0.4f + i * ((c.LunghezzaStenditoi - 0.8f) / teli);
                var z1 = z0 + (c.LunghezzaStenditoi - 0.8f) / teli - 0.2f;
                var tela = new DatiMesh();
                GeometriaDettagli.Fianco(tela, z0, z1, 0.25f, c.AltezzaStenditoi - 0.15f, 0.02f, true);
                GeometriaDettagli.Fianco(tela, z0, z1, 0.25f, c.AltezzaStenditoi - 0.15f, -0.02f, false);
                parti.Add(new PezzoForma { Nome = $"Telo dello stenditoio {i}", Dati = tela, Materiale = colori[i % colori.Length] });
            }
            return parti;
        }

        static List<PezzoForma> Edicola(PostoArredo posto, ConfigArredo c)
        {
            var parti = new List<PezzoForma>();
            var mezza = c.LarghezzaEdicola * 0.5f;
            var quota = posto.Quota > 0f ? posto.Quota : c.QuotaEdicola;
            var cima = quota + c.AltezzaEdicola;
            var spessore = c.SpessoreCorniceEdicola;
            var sporgenza = c.SporgenzaEdicola;
            var cornice = new DatiMesh();
            GeometriaDettagli.Scatola(cornice, -mezza, -mezza + spessore, quota, cima, 0f, sporgenza);
            GeometriaDettagli.Scatola(cornice, mezza - spessore, mezza, quota, cima, 0f, sporgenza);
            GeometriaDettagli.Scatola(cornice, -mezza + spessore, mezza - spessore, quota, quota + spessore, 0f, sporgenza);
            GeometriaDettagli.Scatola(cornice, -mezza + spessore, mezza - spessore, cima - spessore, cima, 0f, sporgenza);
            parti.Add(new PezzoForma
            {
                Nome = "Cornice dell'edicola", Dati = cornice, Materiale = MaterialeArredo.Mattone, Chiusa = true,
            });

            var fondo = new DatiMesh();
            GeometriaDettagli.Fronte(fondo, -mezza + spessore, mezza - spessore, quota + spessore, cima - spessore, 0.02f);
            parti.Add(new PezzoForma { Nome = "Fondo dell'edicola", Dati = fondo, Materiale = MaterialeArredo.TelaBlu });

            var mandorla = new DatiMesh();
            var centroY = quota + c.AltezzaEdicola * 0.5f;
            var larga = (mezza - spessore) * 0.52f;
            var alta = (c.AltezzaEdicola - spessore * 2f) * 0.68f;
            var punti = new[]
            {
                new Vector2(0f, centroY + alta * 0.5f),
                new Vector2(larga, centroY + alta / 6f),
                new Vector2(larga, centroY - alta / 6f),
                new Vector2(0f, centroY - alta * 0.5f),
                new Vector2(-larga, centroY - alta / 6f),
                new Vector2(-larga, centroY + alta / 6f),
            };
            PoligonoFronte(mandorla, punti, 0.03f);
            parti.Add(new PezzoForma { Nome = "Mandorla", Dati = mandorla, Materiale = MaterialeArredo.TelaAvorio });

            var tetto = new DatiMesh();
            GeometriaDettagli.Scatola(tetto, -mezza - c.SporgenzaTettoEdicola, mezza + c.SporgenzaTettoEdicola, cima,
                cima + c.AltezzaTettoEdicola, -0.02f, sporgenza + c.SporgenzaTettoEdicola);
            parti.Add(new PezzoForma { Nome = "Tettuccio di coppi", Dati = tetto, Materiale = MaterialeArredo.Coppi, Chiusa = true });

            var croce = new DatiMesh();
            var baseCroce = cima + c.AltezzaTettoEdicola;
            GeometriaDettagli.Scatola(croce, -0.015f, 0.015f, baseCroce, baseCroce + c.AltezzaCroceEdicola, 0.06f, 0.10f);
            GeometriaDettagli.Scatola(croce, -0.07f, 0.07f, baseCroce + c.AltezzaCroceEdicola * 0.55f,
                baseCroce + c.AltezzaCroceEdicola * 0.72f, 0.06f, 0.10f);
            parti.Add(new PezzoForma { Nome = "Croce dell'edicola", Dati = croce, Materiale = MaterialeArredo.Legno, Chiusa = true });
            return parti;
        }

        static void PoligonoFronte(DatiMesh mesh, Vector2[] punti, float z)
        {
            var centro = Vector2.zero;
            foreach (var p in punti) centro += p;
            centro /= punti.Length;
            for (var i = 0; i < punti.Length; i++)
            {
                var a = punti[i];
                var b = punti[(i + 1) % punti.Length];
                mesh.Triangolo(new Vector3(centro.x, centro.y, z), new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z),
                    Vector3.forward, centro, a, b);
            }
        }

        static void Cilindro(DatiMesh mesh, float cx, float cz, float raggio, float y0, float y1, int lati)
        {
            for (var i = 0; i < lati; i++)
            {
                var a0 = Mathf.PI * 2f * i / lati;
                var a1 = Mathf.PI * 2f * (i + 1) / lati;
                var p0 = new Vector3(cx + Mathf.Cos(a0) * raggio, 0f, cz + Mathf.Sin(a0) * raggio);
                var p1 = new Vector3(cx + Mathf.Cos(a1) * raggio, 0f, cz + Mathf.Sin(a1) * raggio);
                var am = (a0 + a1) * 0.5f;
                var normale = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
                mesh.Quadrilatero(new Vector3(p0.x, y0, p0.z), new Vector3(p1.x, y0, p1.z), new Vector3(p1.x, y1, p1.z),
                    new Vector3(p0.x, y1, p0.z), normale, new Vector2(i, 0f), new Vector2(i + 1, 0f),
                    new Vector2(i + 1, y1 - y0), new Vector2(i, y1 - y0));
            }
            var centroAlto = new Vector3(cx, y1, cz);
            var centroBasso = new Vector3(cx, y0, cz);
            for (var i = 0; i < lati; i++)
            {
                var a0 = Mathf.PI * 2f * i / lati;
                var a1 = Mathf.PI * 2f * (i + 1) / lati;
                var p0 = new Vector3(cx + Mathf.Cos(a0) * raggio, y1, cz + Mathf.Sin(a0) * raggio);
                var p1 = new Vector3(cx + Mathf.Cos(a1) * raggio, y1, cz + Mathf.Sin(a1) * raggio);
                mesh.Triangolo(centroAlto, p0, p1, Vector3.up, new Vector2(cx, cz), new Vector2(p0.x, p0.z), new Vector2(p1.x, p1.z));
                var q0 = new Vector3(p0.x, y0, p0.z);
                var q1 = new Vector3(p1.x, y0, p1.z);
                mesh.Triangolo(centroBasso, q0, q1, Vector3.down, new Vector2(cx, cz), new Vector2(q0.x, q0.z), new Vector2(q1.x, q1.z));
            }
        }

        static void DiscoAssiale(DatiMesh mesh, float cx, float cy, float z0, float z1, float raggio, int lati)
        {
            var centro0 = new Vector3(cx, cy, z0);
            var centro1 = new Vector3(cx, cy, z1);
            for (var i = 0; i < lati; i++)
            {
                var a0 = Mathf.PI * 2f * i / lati;
                var a1 = Mathf.PI * 2f * (i + 1) / lati;
                var p0 = new Vector3(cx + Mathf.Cos(a0) * raggio, cy + Mathf.Sin(a0) * raggio, 0f);
                var p1 = new Vector3(cx + Mathf.Cos(a1) * raggio, cy + Mathf.Sin(a1) * raggio, 0f);
                var q0z0 = new Vector3(p0.x, p0.y, z0);
                var q1z0 = new Vector3(p1.x, p1.y, z0);
                var q1z1 = new Vector3(p1.x, p1.y, z1);
                var q0z1 = new Vector3(p0.x, p0.y, z1);
                var am = (a0 + a1) * 0.5f;
                var radiale = new Vector3(Mathf.Cos(am), Mathf.Sin(am), 0f);
                mesh.Quadrilatero(q0z0, q1z0, q1z1, q0z1, radiale, new Vector2(i, 0f), new Vector2(i + 1, 0f),
                    new Vector2(i + 1, z1 - z0), new Vector2(i, z1 - z0));
                mesh.Triangolo(centro1, q0z1, q1z1, Vector3.forward, new Vector2(cx, cy), new Vector2(p0.x, p0.y), new Vector2(p1.x, p1.y));
                mesh.Triangolo(centro0, q0z0, q1z0, Vector3.back, new Vector2(cx, cy), new Vector2(p0.x, p0.y), new Vector2(p1.x, p1.y));
            }
        }

        static void PrismaEsagonale(DatiMesh mesh, float x0, float x1, float cy, float cz, float raggio)
        {
            const int lati = 6;
            var punti = new Vector3[lati];
            for (var i = 0; i < lati; i++)
            {
                var a = Mathf.PI * 2f * i / lati;
                punti[i] = new Vector3(0f, cy + Mathf.Sin(a) * raggio, cz + Mathf.Cos(a) * raggio);
            }
            for (var i = 0; i < lati; i++)
            {
                var p0 = punti[i];
                var p1 = punti[(i + 1) % lati];
                var am = Mathf.PI * 2f * (i + 0.5f) / lati;
                var normale = new Vector3(0f, Mathf.Sin(am), Mathf.Cos(am));
                mesh.Quadrilatero(new Vector3(x0, p0.y, p0.z), new Vector3(x0, p1.y, p1.z),
                    new Vector3(x1, p1.y, p1.z), new Vector3(x1, p0.y, p0.z), normale,
                    new Vector2(0f, i), new Vector2(0f, i + 1), new Vector2(x1 - x0, i + 1), new Vector2(x1 - x0, i));
            }
            var a1 = new Vector3(x1, punti[0].y, punti[0].z);
            var a0 = new Vector3(x0, punti[0].y, punti[0].z);
            for (var i = 1; i + 1 < lati; i++)
            {
                var bi1 = new Vector3(x1, punti[i].y, punti[i].z);
                var ci1 = new Vector3(x1, punti[i + 1].y, punti[i + 1].z);
                var bi0 = new Vector3(x0, punti[i].y, punti[i].z);
                var ci0 = new Vector3(x0, punti[i + 1].y, punti[i + 1].z);
                mesh.Triangolo(a1, bi1, ci1, Vector3.right, new Vector2(punti[0].y, punti[0].z),
                    new Vector2(punti[i].y, punti[i].z), new Vector2(punti[i + 1].y, punti[i + 1].z));
                mesh.Triangolo(a0, bi0, ci0, Vector3.left, new Vector2(punti[0].y, punti[0].z),
                    new Vector2(punti[i].y, punti[i].z), new Vector2(punti[i + 1].y, punti[i + 1].z));
            }
        }

        static void TraveTraPunti(DatiMesh mesh, Vector3 p0, Vector3 p1, float larghezza, float altezza)
        {
            var dir = (p1 - p0).normalized;
            var riferimento = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
            var destra = Vector3.Cross(dir, riferimento).normalized;
            var alto = Vector3.Cross(destra, dir).normalized;
            var r = destra * (larghezza * 0.5f);
            var u = alto * (altezza * 0.5f);
            var a = p0 - r - u;
            var b = p0 + r - u;
            var c = p0 + r + u;
            var d = p0 - r + u;
            var e = p1 - r - u;
            var f = p1 + r - u;
            var g = p1 + r + u;
            var h = p1 - r + u;
            mesh.Quadrilatero(a, b, c, d, -dir, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
            mesh.Quadrilatero(e, f, g, h, dir, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
            mesh.Quadrilatero(d, c, g, h, alto, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
            mesh.Quadrilatero(b, a, e, f, -alto, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
            mesh.Quadrilatero(c, b, f, g, destra, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
            mesh.Quadrilatero(a, d, h, e, -destra, Vector2.zero, Vector2.one, Vector2.one, Vector2.zero);
        }

        static float Hash01(int seme)
        {
            var x = (uint)seme;
            x ^= x >> 16;
            x *= 0x7feb352du;
            x ^= x >> 15;
            x *= 0x846ca68bu;
            x ^= x >> 16;
            return (x & 0xffffu) / 65535f;
        }
    }
}
