using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static OmbreDiBologna.Editor.PezziOrientati;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La terza cerchia nella scena: cortine merlate con il camminamento, scale a pioli e feritoie per tuffarsi nel fossato;
    /// le porte con cassero, rivellino e ponte levatoio (Peradelli murata); i torresotti in città; le grate dove i canali
    /// passano sotto le mura; la barriera invisibile oltre il fossato. Ogni gruppo poi si unisce in una mesh sola.
    /// </summary>
    public sealed class CostruttoreMura
    {
        public readonly struct Materiali
        {
            public readonly Material Mattone, Pietra, Legno, Ferro;

            public Materiali(Material mattone, Material pietra, Material legno, Material ferro)
            {
                Mattone = mattone;
                Pietra = pietra;
                Legno = legno;
                Ferro = ferro;
            }
        }

        /// <summary>I piedi sul punto di tuffo stanno così dentro il filo esterno del camminamento.</summary>
        const float RientroTuffo = 0.3f;
        const float LarghezzaPioli = 0.9f;
        const float PassoSbarre = 0.3f;
        const float SpessoreSbarre = 0.08f;
        /// <summary>Le catene del ponte salgono al cassero un metro sopra il varco.</summary>
        const float AttaccoCatene = 1f;
        const float SopraIlPonte = 0.02f;
        const string NomeGrada = "Grada";

        readonly ConfigMura config;
        readonly ConfigCitta citta;
        readonly Materiali materiali;
        readonly float superficieFossato;
        readonly ConfigDettagli dettagli;
        readonly List<Mesh> provvisorie = new();

        public int Merli { get; private set; }
        public int Scale { get; private set; }
        public int Tuffi { get; private set; }

        public CostruttoreMura(ConfigMura config, ConfigCitta citta, in Materiali materiali, float superficieFossato)
        {
            this.config = config;
            this.citta = citta;
            this.materiali = materiali;
            this.superficieFossato = superficieFossato;
            dettagli = AssetGenerati.Configurazione<ConfigDettagli>("ConfigDettagli");
        }

        /// <summary>Pezzi di solo disegno: nessun collider, uniti poi con il gruppo.</summary>
        void Aggiungi(Transform gruppo, IEnumerable<DettaglioMesh> pezzi)
        {
            foreach (var pezzo in pezzi)
                PezziDettaglio.Crea(gruppo, pezzo, MaterialeDi(pezzo), provvisorie);
        }

        Material MaterialeDi(DettaglioMesh pezzo)
        {
            var nome = pezzo.Nome ?? string.Empty;
            if (nome.Contains("Grata") || nome.Contains("grata")) return materiali.Ferro;
            if (nome.Contains("portone")) return materiali.Legno;
            if (nome.Contains("feritoie") || nome.Contains("feritoia")) return materiali.Ferro;
            if (nome.Contains("cordolo") || nome.Contains("ghiera")) return materiali.Mattone;
            if (pezzo.Ruolo == RuoloMateriale.Stemmi) return MaterialiStile.Lit("Mura_Stemmi", TextureMateriali.TexturePannello(GeneratoreTexture.NomeStemmi), Color.white);
            return materiali.Mattone;
        }

        /// <summary>Le mesh provvisorie servono solo fino all'unione dei gruppi.</summary>
        public void TogliProvvisorie()
        {
            foreach (var mesh in provvisorie) Object.DestroyImmediate(mesh);
            provvisorie.Clear();
        }

        /// <summary>Le cortine tra le porte sulle mura, ognuna nel suo gruppo; i tuffi in un gruppo a parte, che non si unisce.</summary>
        public List<Transform> Cortine(Transform radice, AnelloMura anello, IReadOnlyList<PortaPosata> porte, Transform tuffi)
        {
            var sulleMura = porte.Where(p => p.Tipo is TipoPorta.Porta or TipoPorta.Murata).OrderBy(p => p.Ascissa).ToList();
            var cortine = CerchiaMura.Cortine(anello.Interno, sulleMura.Select(p => (p.Ascissa, p.Larghezza * 0.5f)).ToList());
            var gruppi = new List<Transform>();
            for (var i = 0; i < cortine.Count; i++)
            {
                var nome = sulleMura.Count == 0 ? "Mura" : $"Mura dopo {sulleMura[i % sulleMura.Count].Nome}";
                var gruppo = new GameObject(nome) { isStatic = true }.transform;
                gruppo.SetParent(radice, false);
                Cortina(gruppo, cortine[i], anello, tuffi);
                gruppi.Add(gruppo);
            }
            return gruppi;
        }

        void Cortina(Transform gruppo, CortinaMura cortina, AnelloMura anello, Transform tuffi)
        {
            var feritoie = CerchiaMura.Ascisse(cortina.Da, cortina.A, config.PassoTuffi, config.DistanzaDallePorte);
            var scale = CerchiaMura.Ascisse(cortina.Da, cortina.A, config.PassoScale, config.DistanzaDallePorte)
                .Select(s => s + config.PassoTuffi * 0.5f).Where(s => s < cortina.A - config.DistanzaDallePorte).ToList();
            var inizio = cortina.Da;
            for (var i = 0; i < cortina.Tratti.Count; i++)
            {
                var tratto = cortina.Tratti[i];
                var lunghezza = Vector2.Distance(tratto.A, tratto.B);
                Tratto(gruppo, tratto, inizio, lunghezza, feritoie, i);
                inizio += lunghezza;
            }
            foreach (var s in scale) Scala(gruppo, anello, s);
            foreach (var s in feritoie) Feritoia(tuffi, anello, s);
        }

        /// <summary>Muro con il camminamento in cima, merli sul filo esterno (tranne nelle feritoie) e la presa sul filo interno.</summary>
        void Tratto(Transform gruppo, TrattoMura tratto, float inizio, float lunghezza, List<float> feritoie, int indice)
        {
            if (lunghezza < 1e-3f) return;
            var lungo = (tratto.B - tratto.A) / lunghezza;
            var fuori = CerchiaMura.Destra(lungo);
            var cinta = config.SpessoreCinta;
            var medio = (tratto.A + tratto.B) * 0.5f;
            Scatola($"Muro {indice}", gruppo, medio + fuori * (cinta * 0.5f), lungo, lunghezza + cinta, cinta, 0f, config.AltezzaCammino,
                materiali.Mattone, true);
            var cammino = config.AltezzaCammino;
            foreach (var m in CerchiaMura.Merli(lunghezza, config.PassoMerli, config.LarghezzaMerlo))
            {
                if (feritoie.Any(f => Mathf.Abs(inizio + m - f) < config.PassoMerli)) continue;
                var centro = tratto.A + lungo * m + fuori * (cinta - config.SpessoreMerli * 0.5f);
                Scatola("Merlo", gruppo, centro, lungo, config.LarghezzaMerlo, config.SpessoreMerli, cammino, cammino + config.AltezzaMerli,
                    materiali.Mattone, true);
                Merli++;
            }
            Presa($"Camminamento {indice}", gruppo, medio, -fuori, cammino, lunghezza - citta.SpazioTraCornici, true, citta);
            var dettagliCortina = new List<DettaglioMesh>();
            foreach (var pezzo in DettagliOpere.MuraCortina(lunghezza, cammino, dettagli, $"Cortina {indice}"))
                dettagliCortina.Add(GeometriaDettagli.SuFaccia(pezzo, In3D(medio + fuori * cinta, 0f), new Vector3(fuori.x, 0f, fuori.y)));
            Aggiungi(gruppo, dettagliCortina);
        }

        /// <summary>Scala a pioli sulla faccia interna fino al camminamento.</summary>
        void Scala(Transform gruppo, AnelloMura anello, float ascissa)
        {
            var piede = CerchiaMura.PuntoA(anello.Interno, ascissa, out var lungo);
            Pioli($"Scala {Scale++}", gruppo, piede, -CerchiaMura.Destra(lungo), config.PrimoPiolo, config.PassoPioli, config.AltezzaCammino,
                LarghezzaPioli, citta, materiali.Legno);
        }

        /// <summary>Tuffo da una feritoia del camminamento nel mezzo del fossato.</summary>
        void Feritoia(Transform tuffi, AnelloMura anello, float ascissa)
        {
            var piede = CerchiaMura.PuntoA(anello.Interno, ascissa, out var lungo);
            var fuori = CerchiaMura.Destra(lungo);
            var partenza = piede + fuori * (config.SpessoreCinta - RientroTuffo);
            CerchiaMura.Ascissa(anello.FossatoDentro, partenza, out var bordo, out var versoFossato);
            var bersaglio = bordo + versoFossato * (anello.LarghezzaFossato * 0.5f);
            Tuffo($"Tuffo nel fossato {Tuffi++}", tuffi, In3D(partenza, config.AltezzaCammino), fuori, In3D(bersaglio, superficieFossato));
        }

        /// <summary>Cassero sulle mura; se la porta è aperta anche varco, rivellino fino al fossato e ponte levatoio abbassato.</summary>
        public Transform Porta(Transform radice, PortaPosata porta, AnelloMura anello)
        {
            var gruppo = new GameObject(porta.Nome) { isStatic = true }.transform;
            gruppo.SetParent(radice, false);
            var fuori = porta.Avanti;
            var lungoMura = Facciate.Sinistra(fuori);
            var dentro = config.SporgenzaDentro;
            var esterno = config.SpessoreCinta + config.SporgenzaFuori;
            var profondita = dentro + esterno;
            var centro = porta.Centro + fuori * ((esterno - dentro) * 0.5f);
            var aperta = porta.Tipo == TipoPorta.Porta;
            var varco = aperta ? config.LarghezzaVarco : 0f;
            var pilastro = (porta.Larghezza - varco) * 0.5f;
            var altezza = config.AltezzaCassero;
            if (aperta)
            {
                foreach (var lato in new[] { -1f, 1f })
                    Scatola("Pilastro", gruppo, centro + lungoMura * (lato * (varco + pilastro) * 0.5f), fuori, profondita, pilastro, 0f, altezza,
                        materiali.Mattone, true);
                Scatola("Volta del varco", gruppo, centro, fuori, profondita, varco, config.AltezzaVarco, altezza, materiali.Mattone, true);
                Rivellino(gruppo, porta, anello, esterno);
            }
            else Scatola("Cassero murato", gruppo, centro, fuori, profondita, porta.Larghezza, 0f, altezza, materiali.Mattone, true);
            CimaCassero(gruppo, centro, fuori, lungoMura, profondita, porta.Larghezza, altezza);
            var dettagliPorta = new GameObject("Dettagli della porta") { isStatic = true }.transform;
            dettagliPorta.SetParent(gruppo, false);
            dettagliPorta.SetPositionAndRotation(In3D(centro, 0f), Quaternion.LookRotation(In3D(fuori, 0f), Vector3.up));
            Aggiungi(dettagliPorta, DettagliOpere.Cassero(porta.Larghezza, profondita, altezza, config.AltezzaVarco, varco, aperta, dettagli,
                porta.Nome));
            if (aperta)
            {
                var stemma = DettagliOpere.Stemma(GeneratoreTexture.StemmaOrdine, dettagli.LarghezzaStemma, dettagli.AltezzaStemma, dettagli,
                    "Stemma dell'Ordine");
                var quota = Mathf.Min(config.AltezzaVarco + 0.5f, altezza - dettagli.AltezzaStemma - 0.3f);
                Aggiungi(dettagliPorta, new[] { GeometriaDettagli.SuFaccia(stemma, new Vector3(0f, quota, profondita * 0.5f), Vector3.forward) });
            }
            var facciaCitta = porta.Centro - fuori * dentro + lungoMura * ((varco + pilastro) * 0.5f);
            Pioli("Scala del cassero", gruppo, facciaCitta, -fuori, config.PrimoPiolo, config.PassoPioli, altezza, LarghezzaPioli, citta,
                materiali.Legno);
            return gruppo;
        }

        /// <summary>Merli sui quattro lati della cima e una presa con la sommità su ognuno.</summary>
        void CimaCassero(Transform gruppo, Vector2 centro, Vector2 fuori, Vector2 lungoMura, float profondita, float larghezza, float altezza)
        {
            var lati = new[]
            {
                (Normale: fuori, Lungo: lungoMura, Mezzo: profondita * 0.5f, Lunghezza: larghezza),
                (Normale: -fuori, Lungo: -lungoMura, Mezzo: profondita * 0.5f, Lunghezza: larghezza),
                (Normale: lungoMura, Lungo: -fuori, Mezzo: larghezza * 0.5f, Lunghezza: profondita),
                (Normale: -lungoMura, Lungo: fuori, Mezzo: larghezza * 0.5f, Lunghezza: profondita),
            };
            foreach (var lato in lati)
            {
                var faccia = centro + lato.Normale * lato.Mezzo;
                var a = faccia - lato.Lungo * (lato.Lunghezza * 0.5f);
                foreach (var m in CerchiaMura.Merli(lato.Lunghezza, config.PassoMerli, config.LarghezzaMerlo))
                {
                    Scatola("Merlo", gruppo, a + lato.Lungo * m - lato.Normale * (config.SpessoreMerli * 0.5f), lato.Lungo, config.LarghezzaMerlo,
                        config.SpessoreMerli, altezza, altezza + config.AltezzaMerli, materiali.Mattone, true);
                    Merli++;
                }
                Presa("Cima", gruppo, faccia, lato.Normale, altezza, lato.Lunghezza - citta.SpazioTraCornici, true, citta);
            }
        }

        /// <summary>Due muri dal cassero al bordo del fossato e, oltre, il ponte levatoio con le catene.</summary>
        void Rivellino(Transform gruppo, PortaPosata porta, AnelloMura anello, float esterno)
        {
            var fuori = porta.Avanti;
            var lungoMura = Facciate.Sinistra(fuori);
            var frontale = porta.Centro + fuori * esterno;
            CerchiaMura.Ascissa(anello.FossatoDentro, porta.Centro, out var bordo, out _);
            var lunghezza = Vector2.Dot(bordo - frontale, fuori);
            var mezzoVarco = config.LarghezzaVarco * 0.5f;
            if (lunghezza > config.SpessoreRivellino)
                foreach (var lato in new[] { -1f, 1f })
                {
                    var medio = frontale + fuori * (lunghezza * 0.5f) + lungoMura * (lato * (mezzoVarco + config.SpessoreRivellino * 0.5f));
                    Scatola("Rivellino", gruppo, medio, fuori, lunghezza, config.SpessoreRivellino, 0f, config.AltezzaRivellino, materiali.Mattone, true);
                }
            var riva = frontale + fuori * Mathf.Max(0f, lunghezza);
            var luce = anello.LarghezzaFossato + 2f * config.AppoggioPonte;
            var ponte = riva + fuori * (anello.LarghezzaFossato * 0.5f);
            Scatola("Ponte levatoio", gruppo, ponte, fuori, luce, config.LarghezzaVarco, SopraIlPonte - config.SpessorePonte, SopraIlPonte,
                materiali.Legno, true);
            var capo = riva + fuori * (anello.LarghezzaFossato + config.AppoggioPonte);
            foreach (var lato in new[] { -1f, 1f })
            {
                var da = In3D(capo + lungoMura * (lato * mezzoVarco), SopraIlPonte);
                var a = In3D(frontale + lungoMura * (lato * mezzoVarco), config.AltezzaVarco + AttaccoCatene);
                Catena(gruppo, da, a);
            }
        }

        void Catena(Transform gruppo, Vector3 da, Vector3 a)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Catena";
            go.isStatic = true;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiali.Ferro;
            go.transform.SetParent(gruppo, false);
            go.transform.SetPositionAndRotation((da + a) * 0.5f, Quaternion.LookRotation(a - da));
            go.transform.localScale = new Vector3(config.SpessoreCatene, config.SpessoreCatene, Vector3.Distance(da, a));
        }

        /// <summary>Torre a cavallo della strada con il varco lungo la strada e la scala su un pilastro.</summary>
        public Transform Torresotto(Transform radice, PortaPosata torresotto)
        {
            var gruppo = new GameObject(torresotto.Nome) { isStatic = true }.transform;
            gruppo.SetParent(radice, false);
            var lungo = torresotto.Avanti;
            var traverso = Facciate.Sinistra(lungo);
            var varco = Mathf.Min(config.LarghezzaVarcoTorresotto, torresotto.Larghezza * 0.6f);
            var pilastro = (torresotto.Larghezza - varco) * 0.5f;
            var altezza = config.AltezzaTorresotto;
            foreach (var lato in new[] { -1f, 1f })
                Scatola("Pilastro", gruppo, torresotto.Centro + traverso * (lato * (varco + pilastro) * 0.5f), lungo, torresotto.Profondita, pilastro,
                    0f, altezza, materiali.Mattone, true);
            Scatola("Volta del varco", gruppo, torresotto.Centro, lungo, torresotto.Profondita, varco, config.AltezzaVarcoTorresotto, altezza,
                materiali.Mattone, true);
            CimaCassero(gruppo, torresotto.Centro, lungo, traverso, torresotto.Profondita, torresotto.Larghezza, altezza);
            var dettagliTorresotto = new GameObject("Dettagli del torresotto") { isStatic = true }.transform;
            dettagliTorresotto.SetParent(gruppo, false);
            dettagliTorresotto.SetPositionAndRotation(In3D(torresotto.Centro, 0f), Quaternion.LookRotation(In3D(lungo, 0f), Vector3.up));
            Aggiungi(dettagliTorresotto, DettagliOpere.Cassero(torresotto.Larghezza, torresotto.Profondita, altezza,
                config.AltezzaVarcoTorresotto, varco, true, dettagli, torresotto.Nome));
            var faccia = torresotto.Centro - lungo * (torresotto.Profondita * 0.5f) + traverso * ((varco + pilastro) * 0.5f);
            Pioli("Scala", gruppo, faccia, -lungo, config.PrimoPiolo, config.PassoPioli, altezza, LarghezzaPioli, citta, materiali.Legno);
            return gruppo;
        }

        /// <summary>Sbarre di ferro sotto le mura, di traverso al canale: l'acqua passa, Lucio no.</summary>
        public void Grata(Transform gruppo, CapoCanale varco, IReadOnlyList<PortaPosata> porte, float fondo)
        {
            var nome = porte.Any(p => p.Tipo == TipoPorta.Grada && Vector2.Distance(p.Centro, varco.Punto) < config.DistanzaMassimaPorta)
                ? NomeGrada
                : $"Grata del {varco.Nome}";
            var grata = new GameObject(nome) { isStatic = true }.transform;
            grata.SetParent(gruppo, false);
            var traverso = Facciate.Sinistra(varco.Verso);
            var larghezza = varco.Larghezza;
            var sbarre = Mathf.Max(2, Mathf.CeilToInt(larghezza / PassoSbarre));
            for (var i = 0; i <= sbarre; i++)
            {
                var punto = varco.Punto + traverso * (larghezza * (i / (float)sbarre - 0.5f));
                Scatola("Sbarra", grata, punto, varco.Verso, SpessoreSbarre, SpessoreSbarre, fondo, 0f, materiali.Ferro, true);
            }
        }

        /// <summary>Muro invisibile oltre il fossato: la città giocabile finisce lì.</summary>
        public static void Barriera(Transform radice, AnelloMura anello, ConfigMura config)
        {
            var barriera = new GameObject("Confine giocabile") { isStatic = true }.transform;
            barriera.SetParent(radice, false);
            var punti = anello.Barriera;
            for (var i = 0; i < punti.Count; i++)
                Invisibile($"Confine {i}", barriera, punti[i], punti[(i + 1) % punti.Count], config.SpessoreBarriera, config.AltezzaBarriera);
        }
    }
}
