using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OmbreDiBologna.Editor.PezziOrientati;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Canali e fossato nella scena: acqua con il componente <see cref="Acqua"/>, fondo e sponde solide con il cordolo, testate
    /// dove un canale finisce, volte sotto le strade; sulle Moline i mulini a cavallo dell'acqua con la ruota e le tintorie con le
    /// vasche, da cui ci si tuffa come nel prompt 1.4.
    /// </summary>
    public sealed class CostruttoreCanali
    {
        public readonly struct Materiali
        {
            public readonly Material Acqua, Sponda, Legno, Pietra, Muro, Robbia, Guado, Atlante, Cornice, Coppi, Stemmi;

            public Materiali(Material acqua, Material sponda, Material legno, Material pietra, Material muro, Material robbia, Material guado,
                Material atlante = null, Material cornice = null, Material coppi = null, Material stemmi = null)
            {
                Acqua = acqua;
                Sponda = sponda;
                Legno = legno;
                Pietra = pietra;
                Muro = muro;
                Robbia = robbia;
                Guado = guado;
                Atlante = atlante ?? muro;
                Cornice = cornice ?? pietra;
                Coppi = coppi ?? muro;
                Stemmi = stemmi ?? muro;
            }
        }

        /// <summary>Sotto il fondo resta una platea spessa così.</summary>
        const float SpessoreFondo = 0.5f;
        /// <summary>La cima della volta sta appena sotto il selciato, che le passa sopra.</summary>
        const float SottoIlSelciato = 0.02f;
        const float SpessoreTerrazza = 0.2f;
        const float SpessoreCoperturaCoppi = 0.04f;
        const float RientroTuffo = 0.4f;
        const float LarghezzaPioli = 0.9f;
        const float PrimoPiolo = 2.4f;
        const float PassoPioli = 1.2f;
        /// <summary>Il bersaglio del tuffo dal mulino sta a questa parte della distanza libera oltre il mulino.</summary>
        const float QuotaBersaglio = 0.6f;
        /// <summary>Di quanto il mozzo della ruota sta sopra l'acqua, in raggi.</summary>
        const float MozzoSopraAcqua = 0.4f;
        const float StaccoRuota = 0.2f;
        /// <summary>Due capi più vicini di così sono la stessa giunta.</summary>
        const float GiuntaStessoPunto = 1e-3f;

        readonly ConfigCanali config;
        readonly ConfigCitta citta;
        readonly Materiali materiali;
        readonly ConfigDettagli dettagli;
        readonly List<Mesh> provvisorie = new();

        public CostruttoreCanali(ConfigCanali config, ConfigCitta citta, in Materiali materiali)
        {
            this.config = config;
            this.citta = citta;
            this.materiali = materiali;
            dettagli = AssetGenerati.Configurazione<ConfigDettagli>("ConfigDettagli");
        }

        void Aggiungi(Transform gruppo, IEnumerable<DettaglioMesh> pezzi)
        {
            foreach (var pezzo in pezzi)
            {
                var materiale = pezzo.Ruolo switch
                {
                    RuoloMateriale.Stemmi => materiali.Stemmi,
                    RuoloMateriale.Atlante => materiali.Atlante,
                    RuoloMateriale.Coppi => materiali.Coppi,
                    RuoloMateriale.Cornice => materiali.Cornice,
                    RuoloMateriale.Legno => materiali.Legno,
                    RuoloMateriale.Mattone => materiali.Muro,
                    _ => materiali.Pietra,
                };
                PezziDettaglio.Crea(gruppo, pezzo, materiale, provvisorie);
            }
        }

        /// <summary>Le mesh provvisorie servono solo fino all'unione dei gruppi.</summary>
        public void TogliProvvisorie()
        {
            foreach (var mesh in provvisorie) Object.DestroyImmediate(mesh);
            provvisorie.Clear();
        }

        /// <summary>
        /// Acqua e fondo di ogni tratto. Il fondo si allunga di mezza larghezza per capo; l'acqua, trasparente, solo quanto
        /// serve a chiudere la piega con il tratto che continua, così le due acque non si sovrappongono e non scuriscono.
        /// </summary>
        public void Acque(Transform gruppo, IReadOnlyList<TrattoCanale> tratti, float fondo)
        {
            for (var i = 0; i < tratti.Count; i++)
            {
                var t = tratti[i];
                var lungo = (t.B - t.A).normalized;
                var lunghezza = Vector2.Distance(t.A, t.B);
                var allungoA = Allungo(tratti, i, t.A, -lungo);
                var allungoB = Allungo(tratti, i, t.B, lungo);
                var centroAcqua = (t.A + t.B) * 0.5f + lungo * ((allungoB - allungoA) * 0.5f);
                Specchio($"Acqua {i}", gruppo, centroAcqua, lungo, lunghezza + allungoA + allungoB, t.Larghezza, fondo, config.Superficie,
                    materiali.Acqua, false);
                Scatola($"Fondo {i}", gruppo, (t.A + t.B) * 0.5f, lungo, lunghezza + t.Larghezza, t.Larghezza + 2f * config.SpessoreSponda,
                    fondo - SpessoreFondo, fondo, materiali.Sponda, true);
            }
        }

        /// <summary>
        /// Di quanto l'acqua va oltre il capo: se un altro tratto ci comincia o finisce, mezza larghezza per la tangente di metà
        /// svolta (lo spicchio esterno della piega); se no mezza larghezza.
        /// </summary>
        static float Allungo(IReadOnlyList<TrattoCanale> tratti, int proprio, Vector2 capo, Vector2 fuori)
        {
            var mezza = tratti[proprio].Larghezza * 0.5f;
            for (var j = 0; j < tratti.Count; j++)
            {
                if (j == proprio) continue;
                var altro = tratti[j];
                Vector2? avanti = Vector2.Distance(altro.A, capo) < GiuntaStessoPunto ? (altro.B - altro.A).normalized
                    : Vector2.Distance(altro.B, capo) < GiuntaStessoPunto ? (altro.A - altro.B).normalized : null;
                if (avanti is not { } direzione) continue;
                var svolta = Vector2.Angle(fuori, direzione);
                return Mathf.Min(mezza, mezza * Mathf.Tan(svolta * 0.5f * Mathf.Deg2Rad));
            }
            return mezza;
        }

        /// <summary>Le sponde di tutti i tratti insieme, così dove due acque si toccano la sponda si apre.</summary>
        public int Sponde(Transform gruppo, IReadOnlyList<TrattoCanale> tratti, float fondo)
        {
            var sponde = CostruzioneCanali.Sponde(tratti, config.SpessoreSponda, config.Cella * 0.5f);
            for (var i = 0; i < sponde.Count; i++)
                Tra($"Sponda {i}", gruppo, sponde[i].A, sponde[i].B, config.SpessoreSponda, fondo - SpessoreFondo, config.AltezzaCordolo,
                    materiali.Sponda, true);
            return sponde.Count;
        }

        /// <summary>Muro che chiude il capo del canale e copre lo scavo tondo oltre l'acqua.</summary>
        public void Testate(Transform gruppo, IReadOnlyList<CapoCanale> capi)
        {
            var oltre = config.MargineScavo + config.Cella + config.SpessoreSponda;
            for (var i = 0; i < capi.Count; i++)
            {
                var capo = capi[i];
                var lunghezza = capo.Larghezza * 0.5f + oltre;
                Scatola($"Testata {i}", gruppo, capo.Punto + capo.Verso * (lunghezza * 0.5f), capo.Verso, lunghezza,
                    capo.Larghezza + 2f * config.SpessoreSponda, config.Fondo - SpessoreFondo, config.AltezzaCordolo, materiali.Sponda, true);
            }
        }

        /// <summary>Volte piene sotto le strade: il canale ci passa sotto, in gioco non si attraversano.</summary>
        public void Volte(Transform gruppo, IReadOnlyList<VoltaCanale> volte)
        {
            for (var i = 0; i < volte.Count; i++)
            {
                var v = volte[i];
                Scatola($"Volta sotto {v.Strada}", gruppo, v.Centro, v.Lungo, v.Lunghezza, v.Larghezza, config.Fondo - SpessoreFondo,
                    -SottoIlSelciato, materiali.Sponda, true);
            }
        }

        /// <summary>Corpo a cavallo del canale con la terrazza, la ruota a valle, una scala sul fianco e il tuffo a monte.</summary>
        public Transform Mulino(Transform radice, Mulino mulino, int indice, Transform tuffi)
        {
            var gruppo = new GameObject($"Mulino {indice}") { isStatic = true }.transform;
            gruppo.SetParent(radice, false);
            var lungo = mulino.Lungo;
            var traverso = Facciate.Sinistra(lungo);
            var altezza = config.AltezzaMulino;
            Scatola("Corpo", gruppo, mulino.Centro, lungo, mulino.Lunghezza, mulino.Larghezza, 0f, altezza, materiali.Muro, true);
            Scatola("Copertura di coppi", gruppo, mulino.Centro, lungo, mulino.Lunghezza, mulino.Larghezza, altezza, altezza + SpessoreTerrazza,
                materiali.Coppi, false);
            Scatola("Sotto il mulino", gruppo, mulino.Centro, lungo, mulino.Lunghezza, mulino.LarghezzaCanale + 2f * config.SpessoreSponda,
                config.Fondo - SpessoreFondo, -SottoIlSelciato, materiali.Sponda, true);
            Ruota(gruppo, mulino, lungo);
            var porte = new List<DettaglioMesh>();
            foreach (var pezzo in DettagliOpere.PortaFinestreOpera(dettagli, $"Mulino {indice}"))
            {
                porte.Add(GeometriaDettagli.SuFaccia(pezzo, In3D(mulino.Centro - lungo * (mulino.Lunghezza * 0.5f), 0f), new Vector3(-lungo.x, 0f, -lungo.y)));
            }
            Aggiungi(gruppo, porte);
            Gronde(gruppo, mulino.Centro, lungo, mulino.Lunghezza, mulino.Larghezza, altezza);
            var fianco = mulino.Centro + traverso * (mulino.Larghezza * 0.5f);
            Pioli("Scala", gruppo, fianco, traverso, PrimoPiolo, PassoPioli, altezza, LarghezzaPioli, citta, materiali.Legno);
            var mezzo = mulino.Lunghezza * 0.5f;
            Tuffo($"Tuffo dal mulino {indice}", tuffi, In3D(mulino.Centro - lungo * (mezzo - RientroTuffo), altezza), -lungo,
                In3D(mulino.Centro - lungo * (mezzo + config.DistanzaLibera * QuotaBersaglio), config.Superficie));
            return gruppo;
        }

        /// <summary>Ruota verticale nell'acqua appena a valle: cerchione, raggi e pale al posto del cilindro pieno.</summary>
        void Ruota(Transform gruppo, Mulino mulino, Vector2 lungo)
        {
            var raggio = config.RaggioRuota;
            var traverso = Facciate.Sinistra(lungo);
            var centro = mulino.Centro + lungo * (mulino.Lunghezza * 0.5f + raggio + StaccoRuota);
            var rotazione = Quaternion.LookRotation(In3D(traverso, 0f), Vector3.up);
            var ruota = DettagliOpere.Trasforma(DettagliOpere.RuotaMulino(dettagli, raggio, config.LarghezzaRuota),
                In3D(centro, config.Superficie + raggio * MozzoSopraAcqua), rotazione);
            PezziDettaglio.Crea(gruppo, ruota, materiali.Legno, provvisorie);
        }

        /// <summary>Una presa con la sommità su ognuno dei quattro bordi in cima a un corpo rettangolare.</summary>
        void Gronde(Transform gruppo, Vector2 centro, Vector2 lungo, float lunghezza, float larghezza, float altezza)
        {
            var traverso = Facciate.Sinistra(lungo);
            foreach (var (normale, mezzo, bordo) in new[]
                     {
                         (lungo, lunghezza * 0.5f, larghezza), (-lungo, lunghezza * 0.5f, larghezza),
                         (traverso, larghezza * 0.5f, lunghezza), (-traverso, larghezza * 0.5f, lunghezza),
                     })
                Presa("Gronda", gruppo, centro + normale * mezzo, normale, altezza, bordo - citta.SpazioTraCornici, true, citta);
        }

        /// <summary>Le vasche della robbia e del guado, scavate nel cortile, e il casotto dei tintori dietro.</summary>
        public Transform Tintoria(Transform radice, Tintoria tintoria, int indice, Transform tuffi)
        {
            var gruppo = new GameObject($"Tintoria {indice}") { isStatic = true }.transform;
            gruppo.SetParent(radice, false);
            var colori = new[] { (Nome: "robbia", Materiale: materiali.Robbia), (Nome: "guado", Materiale: materiali.Guado) };
            var casotto = Rettangolo.Di(tintoria.Casotto);
            var altezza = config.AltezzaCasotto;
            Scatola("Casotto", gruppo, casotto.Centro, casotto.Lungo, casotto.Lunghezza, casotto.Larghezza, 0f, altezza, materiali.Muro, true);
            Scatola("Copertura di coppi", gruppo, casotto.Centro, casotto.Lungo, casotto.Lunghezza, casotto.Larghezza, altezza - SpessoreCoperturaCoppi, altezza,
                materiali.Coppi, false);
            var davantiTintoria = In3D(casotto.Centro - tintoria.Lato * (casotto.Larghezza * 0.5f), 0f);
            var fuoriTintoria = In3D(-tintoria.Lato, 0f);
            var pezziTintoria = new List<DettaglioMesh>();
            foreach (var pezzo in DettagliOpere.PortaFinestreOpera(dettagli, $"Tintoria {indice}"))
                pezziTintoria.Add(GeometriaDettagli.SuFaccia(pezzo, davantiTintoria, fuoriTintoria));
            var compagnia = DettagliOpere.Stemma(GeneratoreTexture.StemmaCompagnia, dettagli.LarghezzaStemmaCompagnia,
                dettagli.AltezzaStemmaCompagnia, dettagli, "Stemma della Compagnia");
            pezziTintoria.Add(GeometriaDettagli.SuFaccia(compagnia, davantiTintoria + Vector3.up * 2.9f, fuoriTintoria));
            Aggiungi(gruppo, pezziTintoria);
            Gronde(gruppo, casotto.Centro, casotto.Lungo, casotto.Lunghezza, casotto.Larghezza, altezza);
            var dietro = casotto.Centro + tintoria.Lato * (casotto.Larghezza * 0.5f);
            Pioli("Scala", gruppo, dietro, tintoria.Lato, PrimoPiolo, PassoPioli, altezza, LarghezzaPioli, citta, materiali.Legno);
            var davanti = casotto.Centro - tintoria.Lato * (casotto.Larghezza * 0.5f - RientroTuffo);
            for (var i = 0; i < tintoria.Vasche.Count; i++)
            {
                var vasca = Rettangolo.Di(tintoria.Vasche[i]);
                var (nome, materiale) = colori[i % colori.Length];
                Vasca(gruppo, vasca, nome, materiale);
                var lungoVasca = Vector2.Dot(vasca.Centro - casotto.Centro, tintoria.Lungo);
                Tuffo($"Tuffo nel {nome} {indice}", tuffi, In3D(davanti + tintoria.Lungo * lungoVasca, altezza), -tintoria.Lato,
                    In3D(vasca.Centro, config.SuperficieVasca));
            }
            return gruppo;
        }

        void Vasca(Transform gruppo, Rettangolo vasca, string nome, Material tinta)
        {
            var bordo = config.BordoVasche;
            Specchio($"Vasca del {nome}", gruppo, vasca.Centro, vasca.Lungo, vasca.Lunghezza, vasca.Larghezza, config.FondoVasca,
                config.SuperficieVasca, tinta, true);
            Scatola("Fondo", gruppo, vasca.Centro, vasca.Lungo, vasca.Lunghezza + 2f * bordo, vasca.Larghezza + 2f * bordo,
                config.FondoVasca - SpessoreFondo, config.FondoVasca, materiali.Sponda, true);
            var traverso = Facciate.Sinistra(vasca.Lungo);
            foreach (var (normale, mezzo, lungo, lunghezza) in new[]
                     {
                         (vasca.Lungo, vasca.Lunghezza * 0.5f, traverso, vasca.Larghezza + 2f * bordo),
                         (-vasca.Lungo, vasca.Lunghezza * 0.5f, traverso, vasca.Larghezza + 2f * bordo),
                         (traverso, vasca.Larghezza * 0.5f, vasca.Lungo, vasca.Lunghezza),
                         (-traverso, vasca.Larghezza * 0.5f, vasca.Lungo, vasca.Lunghezza),
                     })
                Scatola("Bordo", gruppo, vasca.Centro + normale * (mezzo + bordo * 0.5f), lungo, lunghezza, bordo, config.FondoVasca,
                    config.AltezzaCordolo, materiali.Sponda, true);
        }

        /// <summary>Un rettangolo dato come quattro punti in fila: centro, direzione del primo lato e misure.</summary>
        public readonly struct Rettangolo
        {
            public readonly Vector2 Centro;
            public readonly Vector2 Lungo;
            public readonly float Lunghezza;
            public readonly float Larghezza;

            Rettangolo(Vector2 centro, Vector2 lungo, float lunghezza, float larghezza)
            {
                Centro = centro;
                Lungo = lungo;
                Lunghezza = lunghezza;
                Larghezza = larghezza;
            }

            public static Rettangolo Di(IReadOnlyList<Vector2> punti) =>
                new(Geometria2D.Baricentro(punti), (punti[1] - punti[0]).normalized, Vector2.Distance(punti[0], punti[1]),
                    Vector2.Distance(punti[1], punti[2]));
        }
    }
}
