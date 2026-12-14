using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Pezzi dei luoghi principali nello spazio locale del luogo (origine a terra al centro della base, Z verso la facciata,
    /// X a destra di chi la guarda da dentro): blocchi, forme da <see cref="DatiMesh"/>, tetti a capanna, merli e appigli.
    /// Le mesh delle forme sono provvisorie (finiscono nella mesh unita); quelle dei collider vanno in <see cref="Collisioni"/>.
    /// </summary>
    public sealed class PezziLuoghi
    {
        public readonly struct Materiali
        {
            public readonly Material Mattone, MattoneGrezzo, Marmo, Bronzo, Intonaco, Macerie, Tela, TelaRossa, Pietra, Coppi, Legno, Buio, Cornice;

            /// <summary>
            /// Con la guida di stile mattone, mattone grezzo, marmo e intonaco prendono la loro texture (il marmo quella del
            /// macigno); senza stile restano a tinta unita. Bronzo, macerie e tele restano tinta unita: non sono superfici della tavola.
            /// </summary>
            public Materiali(ConfigLuoghi config, MaterialiCitta citta, ConfigMateriali stile = null, FonteMateriali fonte = FonteMateriali.Config)
            {
                if (stile == null)
                {
                    Mattone = MaterialiPalestra.TintaUnita("Luoghi_Mattone", config.Mattone);
                    MattoneGrezzo = MaterialiPalestra.TintaUnita("Luoghi_MattoneGrezzo", config.MattoneGrezzo);
                    Marmo = MaterialiPalestra.TintaUnita("Luoghi_Marmo", config.Marmo);
                    Intonaco = MaterialiPalestra.TintaUnita("Luoghi_Intonaco", config.Intonaco);
                }
                else
                {
                    Mattone = MaterialiStile.Superficie("Luoghi_Mattone", stile, TipoSuperficie.Mattone, fonte, Color.white);
                    MattoneGrezzo = MaterialiStile.Superficie("Luoghi_MattoneGrezzo", stile, TipoSuperficie.Mattone, fonte,
                        MaterialiStile.Rapporto(config.MattoneGrezzo, config.Mattone));
                    Marmo = MaterialiStile.Superficie("Luoghi_Marmo", stile, TipoSuperficie.Macigno, fonte, config.Marmo);
                    Intonaco = MaterialiStile.Lit("Luoghi_Intonaco",
                        TextureMateriali.TexturePannello(TextureMateriali.NomeIntonacoTinta), config.Intonaco);
                }
                Bronzo = MaterialiPalestra.TintaUnita("Luoghi_Bronzo", config.Bronzo);
                Macerie = MaterialiPalestra.TintaUnita("Luoghi_Macerie", config.Macerie);
                Tela = MaterialiPalestra.TintaUnita("Luoghi_Tela", config.Tela);
                TelaRossa = MaterialiPalestra.TintaUnita("Luoghi_TelaRossa", config.TelaRossa);
                Pietra = citta.Pietra;
                Coppi = citta.Coppi;
                Legno = citta.Legno;
                Buio = citta.Atlante;
                Cornice = citta.Cornice;
            }
        }

        const float LarghezzaMinimaPresa = 0.3f;
        const float GradiPerFaccia = 90f;
        const int FacceBlocco = 4;

        public readonly ConfigLuoghi Config;
        public readonly ConfigCitta Citta;
        public readonly Materiali Mat;
        public readonly List<Mesh> Collisioni = new();
        readonly List<Mesh> provvisorie = new();

        public PezziLuoghi(ConfigLuoghi config, ConfigCitta citta, Materiali materiali)
        {
            Config = config;
            Citta = citta;
            Mat = materiali;
        }

        public static Transform Gruppo(string nome, Transform genitore)
        {
            var gruppo = new GameObject(nome) { isStatic = true }.transform;
            gruppo.SetParent(genitore, false);
            return gruppo;
        }

        /// <summary>Blocco appoggiato: <paramref name="piede"/> è il centro della base.</summary>
        public Transform Blocco(string nome, Transform genitore, Vector3 piede, Vector3 dimensioni, Material materiale, bool solido = true) =>
            PezziCasa.Blocco(nome, genitore, piede + Vector3.up * (dimensioni.y * 0.5f), dimensioni, materiale, solido);

        /// <summary>Forma da vedere con un collider convesso (o no) fatto della stessa mesh.</summary>
        public Transform Forma(string nome, Transform genitore, DatiMesh dati, Material materiale, Vector3 posizione, Quaternion rotazione,
            bool collider, bool convesso = true)
        {
            var go = new GameObject(nome) { isStatic = true };
            go.transform.SetParent(genitore, false);
            go.transform.SetLocalPositionAndRotation(posizione, rotazione);
            var mesh = Converti(dati, nome);
            provvisorie.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
            if (!collider) return go.transform;
            var collisione = Converti(dati, nome + "_Collisione");
            Collisioni.Add(collisione);
            var meshCollider = go.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = collisione;
            meshCollider.convex = convesso;
            return go.transform;
        }

        /// <summary>Tetto a capanna con il colmo lungo Z, sopra la gronda alla quota del piede: <paramref name="lunghezza"/> lungo Z.</summary>
        public Transform Capanna(string nome, Transform genitore, Vector3 piede, float lunghezza, float larghezza, Material materiale)
        {
            var dati = MeshTetto.Capanna(lunghezza, larghezza, Citta.Gronda, Citta.PendenzaFalde);
            return Forma(nome, genitore, dati, materiale, piede + Vector3.right * (larghezza * 0.5f), Quaternion.Euler(0f, GradiPerFaccia, 0f), true);
        }

        /// <summary>Corpo a base rettangolare con il tetto piano: gronde da scavalcare sui quattro lati, facciate scalabili se richiesto.</summary>
        public Transform Corpo(string nome, Transform genitore, Vector3 piede, float larghezza, float profondita, float altezza, Material materiale,
            bool scalabile, bool gronde = true)
        {
            var corpo = Gruppo(nome, genitore);
            corpo.localPosition = piede;
            Blocco("Muri", corpo, Vector3.zero, new Vector3(larghezza, altezza, profondita), materiale);
            for (var f = 0; f < FacceBlocco; f++)
            {
                var (centro, fuori, lato) = Faccia(larghezza, profondita, f);
                if (scalabile) Facciata(corpo, centro, fuori, lato, 0f, altezza);
                else if (gronde) Presa("Gronda", corpo, centro, fuori, altezza, lato, true);
            }
            return corpo;
        }

        /// <summary>Centro della base, normale e lunghezza della faccia f di un rettangolo centrato (0 davanti, poi in senso orario).</summary>
        public static (Vector3 Centro, Vector3 Fuori, float Lato) Faccia(float larghezza, float profondita, int f)
        {
            var fuori = Quaternion.Euler(0f, f * GradiPerFaccia, 0f) * Vector3.forward;
            var mezzo = f % 2 == 0 ? profondita * 0.5f : larghezza * 0.5f;
            return (fuori * mezzo, fuori, f % 2 == 0 ? larghezza : profondita);
        }

        /// <summary>Righe di appigli sulla faccia dal piede <paramref name="da"/> alla cima, con la sommità in alto.</summary>
        public void Facciata(Transform genitore, Vector3 baseFaccia, Vector3 fuori, float lato, float da, float a)
        {
            if (a - da <= Config.PrimoAppiglio || lato <= Config.MargineAppigli * 2f + LarghezzaMinimaPresa) return;
            var righe = GrigliaAppigli.Facciata(lato, a - da, Config.PassoAppigli, Config.PrimoAppiglio, Config.MargineAppigli);
            for (var i = 0; i < righe.Count; i++)
            {
                var r = righe[i];
                Presa(r.Sommita ? "Cima" : $"Risega {i}", genitore, baseFaccia, fuori, da + r.Posizione.y, r.Larghezza, r.Sommita,
                    r.Sommita ? null : Mat.Cornice);
            }
        }

        /// <summary>Appiglio con le mani sul bordo, sporgente di una cornice dalla faccia con normale <paramref name="fuori"/>.</summary>
        public void Presa(string nome, Transform genitore, Vector3 baseFaccia, Vector3 fuori, float quota, float larghezza, bool sommita,
            Material cornice = null)
        {
            var presa = larghezza - Citta.SpazioTraCornici;
            if (presa < LarghezzaMinimaPresa) return;
            var imbardata = Mathf.Atan2(fuori.x, fuori.z) * Mathf.Rad2Deg;
            PezziCasa.Appiglio(nome, genitore, baseFaccia + fuori * Citta.SporgenzaCornice + Vector3.up * quota, imbardata, presa, sommita,
                Citta, cornice);
        }

        /// <summary>Torre a base rettangolare con le riseghe su ogni faccia fino alla terrazza in cima.</summary>
        public Transform Torre(string nome, Transform genitore, Vector3 piede, float larghezza, float profondita, float altezza, Material materiale,
            float da = 0f)
        {
            var torre = Gruppo(nome, genitore);
            torre.localPosition = piede;
            Blocco("Fusto", torre, Vector3.up * da, new Vector3(larghezza, altezza - da, profondita), materiale);
            for (var f = 0; f < FacceBlocco; f++)
            {
                var (centro, fuori, lato) = Faccia(larghezza, profondita, f);
                Facciata(torre, centro, fuori, lato, da, altezza);
            }
            return torre;
        }

        /// <summary>Merli lungo i quattro lati della cima, sul filo esterno; senza collider, così la gronda si scavalca.</summary>
        public void Merlatura(Transform genitore, Vector3 piede, float larghezza, float profondita)
        {
            for (var f = 0; f < FacceBlocco; f++)
            {
                var (centro, fuori, lato) = Faccia(larghezza, profondita, f);
                var lungo = Vector3.Cross(Vector3.up, fuori);
                foreach (var m in CerchiaMura.Merli(lato, Config.PassoMerli, Config.LarghezzaMerlo))
                {
                    var punto = piede + centro - fuori * (Config.SpessoreMerli * 0.5f) + lungo * (m - lato * 0.5f);
                    var merlo = Blocco("Merlo", genitore, punto, new Vector3(Config.LarghezzaMerlo, Config.AltezzaMerli, Config.SpessoreMerli),
                        Mat.Mattone, false);
                    merlo.localRotation = Quaternion.LookRotation(fuori, Vector3.up);
                }
            }
        }

        /// <summary>Cumuli di macerie, solidi, su un rettangolo centrato nel piede.</summary>
        public void Cumuli(Transform genitore, Vector3 piede, float larghezza, float profondita, int quanti, float altezza, int seme)
        {
            var cumuli = Macerie.Cumuli(larghezza, profondita, quanti, seme, altezza * 0.6f, altezza * 2.2f, altezza);
            for (var i = 0; i < cumuli.Count; i++)
            {
                var c = cumuli[i];
                var blocco = Blocco($"Cumulo {i}", genitore, piede + new Vector3(c.Centro.x, 0f, c.Centro.y), c.Dimensioni, Mat.Macerie);
                blocco.localRotation = Quaternion.Euler(0f, c.Imbardata, 0f);
            }
        }

        /// <summary>Le mesh provvisorie servono solo fino all'unione del luogo.</summary>
        public void TogliProvvisorie()
        {
            foreach (var mesh in provvisorie) Object.DestroyImmediate(mesh);
            provvisorie.Clear();
        }

        static Mesh Converti(DatiMesh dati, string nome)
        {
            var mesh = new Mesh { name = nome };
            mesh.SetVertices(dati.Vertici.ToList());
            mesh.SetNormals(dati.Normali.ToList());
            mesh.SetUVs(0, dati.Uv.ToList());
            mesh.SetTriangles(dati.Triangoli.ToList(), 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
