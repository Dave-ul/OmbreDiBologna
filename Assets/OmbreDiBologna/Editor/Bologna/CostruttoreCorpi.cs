using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static OmbreDiBologna.Editor.PezziCasa;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Corpi d'angolo con il tetto a padiglione, blocchi unici con la terrazza, muri di cinta e torri gentilizie. Le mesh da
    /// vedere sono provvisorie (finiscono nella mesh unita dell'isolato); quelle dei collider vanno in <see cref="Collisioni"/>
    /// e il builder le salva come asset.
    /// </summary>
    public sealed class CostruttoreCorpi
    {
        const float ImbardataInterna = 180f;
        const float LarghezzaMinimaAppiglio = 0.3f;

        readonly ConfigCitta citta;
        readonly ConfigIsolati config;
        readonly MaterialiCitta materiali;
        readonly Material muro;
        readonly ConfigDettagli dettagli;
        readonly HashSet<string> campanili;
        readonly HashSet<string> osservate;
        readonly List<Mesh> provvisorie = new();

        public readonly List<Mesh> Collisioni = new();

        public CostruttoreCorpi(ConfigCitta citta, ConfigIsolati config, MaterialiCitta materiali, Material muro,
            ConfigDettagli dettagli = null, HashSet<string> campanili = null, HashSet<string> osservate = null)
        {
            this.citta = citta;
            this.config = config;
            this.materiali = materiali;
            this.muro = muro;
            this.dettagli = dettagli ?? ConfigDettagli.Predefinita();
            this.campanili = campanili ?? new HashSet<string>();
            this.osservate = osservate ?? new HashSet<string>();
        }

        /// <summary>Corpo sul suo contorno: pareti nella tinta, tetto a padiglione o, per i blocchi unici, terrazza piana.</summary>
        public void Corpo(CorpoAngolo corpo, Transform isolato, bool terrazza, string nome, int isolatoIndice = 0, int indiceCorpo = 0)
        {
            var stile = SceltaStileCasa.ScegliPerCorpo(corpo, corpo.Via, citta.Seme, dettagli, null, isolatoIndice, indiceCorpo);
            var centro = Geometria2D.Baricentro(corpo.Contorno);
            var radice = new GameObject(nome) { isStatic = true }.transform;
            radice.SetParent(isolato, false);
            radice.position = new Vector3(centro.x, 0f, centro.y);
            var locale = corpo.Contorno.Select(p => p - centro).ToList();
            var pareti = MeshCorpo.Pareti(locale, corpo.AltezzaFacciata);
            var tetto = terrazza ? MeshCorpo.Terrazza(locale, corpo.AltezzaFacciata) : MeshCorpo.Padiglione(locale, corpo.AltezzaFacciata, citta.PendenzaFalde);
            Vedi("Pareti", radice, pareti, materiali.DaMuro(stile.Muro, corpo.Tinta));
            Vedi("Tetto", radice, tetto, terrazza ? materiali.Pietra : materiali.Coppi);
            var collider = radice.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = Collisione(nome, pareti, tetto);
            collider.convex = !terrazza;
            foreach (var tratto in corpo.SullaStrada) AppigliSulTratto(tratto, radice, corpo, centro);
            foreach (var pezzo in DettagliCorpo.Crea(corpo, stile, citta, dettagli))
                Dettaglio(radice, pezzo);
        }

        /// <summary>Un pezzo di dettaglio del corpo: mesh provvisoria, livello Dettagli, senza ombre proiettate.</summary>
        void Dettaglio(Transform radice, DettaglioMesh pezzo) =>
            PezziDettaglio.Crea(radice, pezzo, materiali.DaRuolo(pezzo.Ruolo), provvisorie);

        /// <summary>Sul tratto di facciata: una cornice a portata di salto, i marcapiani e la gronda da scavalcare.</summary>
        void AppigliSulTratto(TrattoFacciata tratto, Transform radice, CorpoAngolo corpo, Vector2 centro)
        {
            var larghezza = Vector2.Distance(tratto.A, tratto.B) - citta.SpazioTraCornici;
            if (larghezza < LarghezzaMinimaAppiglio) return;
            var d = (tratto.B - tratto.A).normalized;
            var fuori = new Vector2(d.y, -d.x);
            var medio = (tratto.A + tratto.B) * 0.5f - centro + fuori * citta.SporgenzaCornice;
            var imbardata = Mathf.Atan2(fuori.x, fuori.y) * Mathf.Rad2Deg;
            Vector3 A(float y) => new(medio.x, y, medio.y);
            Appiglio("Cornice bassa", radice, A(citta.AltezzaPorta + citta.SpessoreCornice), imbardata, larghezza, false, citta, materiali.Cornice);
            for (var piano = 1; piano < corpo.Piani; piano++)
                Appiglio($"Marcapiano {piano}", radice, A(citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano), imbardata, larghezza, false,
                    citta, materiali.Cornice);
            // Il sottotetto alza la gronda sopra l'ultimo piano: la sua cornice resta a portata di salto fra marcapiano e gronda.
            if (citta.AltezzaSottotetto > 0f)
                Appiglio("Marcapiano del sottotetto", radice, A(citta.AltezzaPortico + (corpo.Piani - 1) * citta.AltezzaPiano), imbardata, larghezza,
                    false, citta, materiali.Cornice);
            Appiglio("Gronda", radice, A(corpo.AltezzaFacciata), imbardata, larghezza, true, citta);
        }

        /// <summary>Muro di cinta da A a B, spesso verso l'interno dell'isolato; la cima si prende dai due lati.</summary>
        public void Muro(MuroCinta dati, Transform isolato, string nome, int isolatoIndice = 0, int indice = 0)
        {
            var lunghezza = Vector2.Distance(dati.A, dati.B);
            if (lunghezza < LarghezzaMinimaAppiglio) return;
            var d = (dati.B - dati.A).normalized;
            var medio = (dati.A + dati.B) * 0.5f;
            var radice = new GameObject(nome) { isStatic = true }.transform;
            radice.SetParent(isolato, false);
            radice.SetPositionAndRotation(new Vector3(medio.x, 0f, medio.y), Quaternion.LookRotation(new Vector3(d.y, 0f, -d.x), Vector3.up));
            var h = config.AltezzaMuro;
            var s = config.SpessoreMuro;
            var tipo = SceltaStileCasa.MuroCinta(citta.Seme, isolatoIndice, indice, dettagli);
            Blocco("Muro", radice, new Vector3(0f, h * 0.5f, -s * 0.5f), new Vector3(lunghezza, h, s),
                materiali.DaMuro(tipo, 0), true);
            // Cimasa di coppi solo vista: non supera di più di 6 cm la quota degli appigli in cima.
            var altezzaCimasa = Mathf.Min(dettagli.AltezzaCimasaCoppi, 0.06f);
            Blocco("Cimasa di coppi", radice, new Vector3(0f, h + altezzaCimasa * 0.5f, -s * 0.5f),
                new Vector3(lunghezza, altezzaCimasa, dettagli.LarghezzaCimasaCoppi), materiali.Coppi, false);
            var presa = Mathf.Max(LarghezzaMinimaAppiglio, lunghezza - citta.SpazioTraCornici);
            Appiglio("Cima verso la via", radice, new Vector3(0f, h, 0f), 0f, presa, true, citta);
            Appiglio("Cima verso l'orto", radice, new Vector3(0f, h, -s), ImbardataInterna, presa, true, citta);
        }

        /// <summary>Torre a base quadrata girata come la via, con le riseghe su ogni faccia e la terrazza in cima.</summary>
        public void Torre(TorrePosata dati, Transform isolato)
        {
            var radice = new GameObject(dati.Nome) { isStatic = true }.transform;
            radice.SetParent(isolato, false);
            radice.SetPositionAndRotation(new Vector3(dati.Centro.x, 0f, dati.Centro.y), Quaternion.Euler(0f, dati.Imbardata, 0f));
            Blocco("Fusto", radice, new Vector3(0f, dati.Altezza * 0.5f, 0f), new Vector3(dati.Lato, dati.Altezza, dati.Lato), materiali.Mattone, true);
            var appigli = TorreGentilizia.Appigli(dati.Lato, dati.Altezza, config.PassoAppigliTorre, config.PrimoAppiglioTorre, config.MargineAppigliTorre);
            for (var i = 0; i < appigli.Count; i++)
            {
                var a = appigli[i];
                var fuori = Quaternion.Euler(0f, a.Imbardata, 0f) * Vector3.forward;
                var bordo = a.Posizione + fuori * citta.SporgenzaCornice;
                Appiglio(a.Sommita ? $"Terrazza {i}" : $"Risega {i}", radice, bordo, a.Imbardata, a.Larghezza, a.Sommita, citta,
                    a.Sommita ? null : materiali.Pietra);
            }
            var campanile = campanili.Contains(dati.Nome);
            var conTetto = campanile && !osservate.Contains(dati.Nome);
            foreach (var pezzo in DettagliOpere.Torre(dati.Lato, dati.Altezza, campanile, conTetto, dettagli, dati.Nome))
                Dettaglio(radice, pezzo);
        }

        /// <summary>Le mesh provvisorie servono solo fino all'unione dell'isolato.</summary>
        public void TogliProvvisorie()
        {
            foreach (var mesh in provvisorie) Object.DestroyImmediate(mesh);
            provvisorie.Clear();
        }

        void Vedi(string nome, Transform radice, DatiMesh dati, Material materiale)
        {
            var mesh = Converti(dati, nome);
            provvisorie.Add(mesh);
            var go = new GameObject(nome) { isStatic = true };
            go.transform.SetParent(radice, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
        }

        Mesh Collisione(string nome, DatiMesh pareti, DatiMesh tetto)
        {
            var unione = new UnioneMesh();
            unione.Aggiungi(0, pareti.Vertici, pareti.Normali, pareti.Uv, pareti.Triangoli, Matrix4x4.identity);
            unione.Aggiungi(0, tetto.Vertici, tetto.Normali, tetto.Uv, tetto.Triangoli, Matrix4x4.identity);
            var mesh = new Mesh { name = nome };
            mesh.SetVertices(unione.Vertici.ToList());
            mesh.SetTriangles(unione.Triangoli(0).ToList(), 0);
            mesh.RecalculateBounds();
            Collisioni.Add(mesh);
            return mesh;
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
