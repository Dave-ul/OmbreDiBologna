using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static OmbreDiBologna.Editor.PezziCasa;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Una casa a schiera nello spazio locale della facciata: piano terra arretrato dietro il portico ad archi (o, senza
    /// portico, sul filo della strada con il portone), piani sopra con marcapiani e finestre, tetto in coppi con le gronde
    /// come appigli, comignolo o altana. Lo stile sceglie muro, finestre, porta, sostegni, soffitto, gronda e tetto; i
    /// pezzi di base stanno nella mesh unita dell'isolato, i dettagli in quelle vicine.
    /// </summary>
    public sealed class CostruttoreCasa
    {
        const float RilievoFinestre = 0.04f;
        const float ImbardataCortile = 180f;

        readonly ConfigCitta config;
        readonly MaterialiCitta materiali;
        readonly CatalogoMesh mesh;
        readonly ConfigDettagli dettagli;
        readonly List<Mesh> provvisorie = new();

        public CostruttoreCasa(ConfigCitta config, MaterialiCitta materiali, CatalogoMesh mesh, ConfigDettagli dettagli)
        {
            this.config = config;
            this.materiali = materiali;
            this.mesh = mesh;
            this.dettagli = dettagli;
        }

        public Transform Crea(Casa casa, Transform genitore)
        {
            var stile = SceltaStileCasa.Scegli(casa, casa.Via, config.Seme, dettagli);
            var muro = materiali.DaMuro(stile.Muro, casa.Tinta);
            var radice = new GameObject($"Casa {casa.Fronte}-{casa.Indice} ({casa.Piani} piani)") { isStatic = true }.transform;
            radice.SetParent(genitore, false);
            radice.SetPositionAndRotation(casa.Origine, casa.Rotazione);
            CreaCorpo(casa, radice, muro);
            if (casa.Portico) CreaPortico(casa, radice, stile, muro);
            else CreaPortone(casa, radice);
            CreaFacciata(casa, radice, stile);
            CreaTetto(casa, radice);
            var sopra = new SopraIlTetto(config, materiali);
            if (casa.HaComignolo) sopra.Comignolo(casa, radice, muro);
            if (casa.HaAltana) sopra.Altana(casa, radice);
            CreaDettagli(casa, radice, stile);
            return radice;
        }

        void CreaCorpo(Casa casa, Transform radice, Material muro)
        {
            var w = casa.Larghezza;
            var d = casa.Profondita;
            var portico = config.AltezzaPortico;
            var arretramento = casa.Portico ? config.ProfonditaPortico : 0f;
            Blocco("Piano terra", radice, new Vector3(0f, portico * 0.5f, -(d + arretramento) * 0.5f),
                new Vector3(w, portico, d - arretramento), muro, true);
            var sopra = casa.AltezzaFacciata - portico;
            if (sopra <= 0f) return;
            Blocco("Piani", radice, new Vector3(0f, portico + sopra * 0.5f, -d * 0.5f), new Vector3(w, sopra, d), muro, true);
        }

        /// <summary>Pilastri sul filo della strada con sostegni, archi o architrave di legno, capitelli come appigli.</summary>
        void CreaPortico(Casa casa, Transform radice, StileCasa stile, Material muro)
        {
            var lato = config.LatoPilastro;
            var altezza = config.AltezzaPortico;
            var pilastri = Portico.Pilastri(casa.Larghezza, config.PassoArchi, lato, casa.PrimaDelFronte, casa.UltimaDelFronte);
            var archi = pilastri.Length - 1;
            var imposte = new float[archi];
            var legno = stile.Sostegno == TipoSostegno.Legno;
            for (var i = 0; i < archi; i++)
            {
                var luce = pilastri[i + 1] - pilastri[i] - lato;
                imposte[i] = Portico.Imposta(luce, altezza, config.FasciaSopraArchi);
                if (legno) continue;
                var centro = (pilastri[i] + pilastri[i + 1]) * 0.5f;
                ConMesh($"Arco {i}", radice, new Vector3(centro, imposte[i], 0f), mesh.Arco(luce, altezza - imposte[i]), muro, false);
            }
            if (legno) CreaArchitraveLegno(radice, pilastri, lato, altezza);
            // L'ultimo pilastro è il primo della casa dopo, tranne in coda al fronte.
            var propri = casa.UltimaDelFronte ? pilastri.Length : archi;
            var impostaSostegno = legno ? altezza - dettagli.AltezzaArchitraveLegno : altezza;
            for (var i = 0; i < propri; i++)
            {
                var x = pilastri[i];
                // Il collider del pilastro resta il box di sempre: il sostegno visibile è un altro pezzo.
                var collider = new GameObject($"Pilastro {i}") { isStatic = true };
                collider.transform.SetParent(radice, false);
                collider.transform.localPosition = new Vector3(x, altezza * 0.5f, -lato * 0.5f);
                collider.AddComponent<BoxCollider>().size = new Vector3(lato, altezza, lato);
                var sostegno = new GameObject($"Sostegno {i}") { isStatic = true }.transform;
                sostegno.SetParent(radice, false);
                sostegno.localPosition = new Vector3(x, 0f, -lato * 0.5f);
                foreach (var pezzo in SostegnoPortico.Crea(stile.Sostegno, lato, impostaSostegno, dettagli, conArchitrave: !legno))
                    AggiungiPezzo(sostegno, pezzo, false);
                var imposta = imposte[Mathf.Min(i, archi - 1)];
                // L'appiglio resta dov'era; la cornice vista prende il materiale del sostegno.
                Appiglio($"Capitello {i}", radice, new Vector3(x, imposta, config.SporgenzaCornice), 0f, lato, false, config);
                CorniceCapitello(radice, x, imposta, lato, stile.Sostegno);
            }
        }


        /// <summary>
        /// La cornice vista del capitello: sul palo di legno un collare poco sporgente centrato sul fusto, sul mattone
        /// una fascia di cotto, sul macigno la pietra di sempre. Collider e appiglio non cambiano.
        /// </summary>
        void CorniceCapitello(Transform radice, float x, float imposta, float lato, TipoSostegno sostegno)
        {
            if (sostegno == TipoSostegno.Legno)
            {
                var larghezza = lato * dettagli.LatoPaloLegno + dettagli.SporgenzaCollareLegno * 2f;
                Blocco($"Collare del capitello", radice,
                    new Vector3(x, imposta - dettagli.AltezzaCollareLegno * 0.5f, -lato * 0.5f),
                    new Vector3(larghezza, dettagli.AltezzaCollareLegno, larghezza), materiali.Legno, false);
                return;
            }
            var materiale = sostegno == TipoSostegno.Mattone ? materiali.Cornice : materiali.Pietra;
            Blocco($"Cornice del capitello", radice,
                new Vector3(x, imposta - config.SpessoreCornice * 0.5f, config.SporgenzaCornice * 0.5f),
                new Vector3(lato, config.SpessoreCornice, config.SporgenzaCornice), materiale, false);
        }

        /// <summary>Architrave di legno continuo da sostegno a sostegno, con le saette corte sotto.</summary>
        void CreaArchitraveLegno(Transform radice, float[] pilastri, float lato, float altezza)
        {
            var x0 = pilastri[0];
            var x1 = pilastri[pilastri.Length - 1];
            if (x1 <= x0) return;
            var pezzo = new DettaglioMesh { Nome = "Architrave di legno", Ruolo = RuoloMateriale.Legno, Dettaglio = false };
            var y0 = altezza - dettagli.AltezzaArchitraveLegno;
            GeometriaDettagli.Scatola(pezzo.Dati, x0, x1, y0, altezza, -lato, 0f,
                fronte: true, retro: true, alto: true, basso: true, destra: true, sinistra: true);
            var lunghezza = dettagli.LunghezzaSaetta;
            var grigio = lato * 0.35f;
            foreach (var x in pilastri)
            foreach (var verso in new[] { -1f, 1f })
            {
                var a = new Vector3(x + verso * grigio, y0, 0.005f);
                var b = new Vector3(x + verso * (grigio + lunghezza), y0, 0.005f);
                var c = new Vector3(x + verso * grigio, y0 - lunghezza, 0.005f);
                pezzo.Dati.Triangolo(a, b, c, Vector3.forward, new Vector2(a.x, a.y), new Vector2(b.x, b.y), new Vector2(c.x, c.y));
                pezzo.Dati.Triangolo(a, c, b, Vector3.back, new Vector2(a.x, a.y), new Vector2(c.x, c.y), new Vector2(b.x, b.y));
            }
            AggiungiPezzo(radice, pezzo, false);
        }

        /// <summary>Senza portico: l'architrave del portone, sopra la porta, è il primo appiglio da terra.</summary>
        void CreaPortone(Casa casa, Transform radice)
        {
            var quota = config.AltezzaPorta + config.SpessoreCornice;
            var larghezza = Mathf.Min(config.LarghezzaPorta + config.SpazioTraCornici * 2f, casa.Larghezza - config.SpazioTraCornici);
            Appiglio("Architrave del portone", radice, new Vector3(0f, quota, config.SporgenzaCornice), 0f, larghezza, false, config, materiali.Cornice);
        }

        /// <summary>Per ogni piano sopra il portico: marcapiano, finestre con davanzale e architrave; poi la cornice del sottotetto.</summary>
        void CreaFacciata(Casa casa, Transform radice, StileCasa stile)
        {
            var sporgenza = config.SporgenzaCornice;
            var finestre = ApertureCasa.CentriFinestre(casa.Larghezza, config);
            var larghezzaCornici = casa.Larghezza - config.SpazioTraCornici;
            var larghezzaDavanzali = config.LarghezzaFinestra + config.SpazioTraCornici;
            for (var piano = 1; piano < casa.Piani; piano++)
            {
                var pavimento = config.AltezzaPortico + (piano - 1) * config.AltezzaPiano;
                Appiglio($"Marcapiano {piano}", radice, new Vector3(0f, pavimento, sporgenza), 0f, larghezzaCornici, false,
                    config, materiali.Cornice);
                var davanzale = pavimento + config.AltezzaDavanzale;
                var architrave = davanzale + config.AltezzaFinestra + config.SpessoreCornice;
                for (var f = 0; f < finestre.Length; f++)
                {
                    var x = finestre[f];
                    Appiglio($"Davanzale {piano}-{f}", radice, new Vector3(x, davanzale, sporgenza), 0f, larghezzaDavanzali, false,
                        config, materiali.Cornice, dettaglio: true);
                    // Sopra le finestre ad arco l'archivolto appoggia direttamente sulla finestra: l'appiglio resta,
                    // ma senza la cornice orizzontale che faceva un doppione staccato.
                    var archivolta = piano == 1 && stile.Finestre.Length > piano && !string.IsNullOrEmpty(stile.Finestre[piano])
                                     && stile.Finestre[piano] != AtlanteEdifici.Inferriata;
                    Appiglio($"Architrave {piano}-{f}", radice, new Vector3(x, architrave, sporgenza), 0f, larghezzaDavanzali, false,
                        config, archivolta ? null : materiali.Cornice, dettaglio: true);
                }
            }
            // Il sottotetto alza la gronda sopra l'ultimo piano: la sua cornice resta a portata di salto fra architravi e gronda.
            if (config.AltezzaSottotetto > 0f)
                Appiglio("Marcapiano del sottotetto", radice, new Vector3(0f, config.AltezzaPortico + (casa.Piani - 1) * config.AltezzaPiano, sporgenza),
                    0f, larghezzaCornici, false, config, materiali.Cornice);
        }

        /// <summary>Tetto a capanna sulla cima della facciata; il bordo delle due gronde è un appiglio da scavalcare.</summary>
        void CreaTetto(Casa casa, Transform radice)
        {
            var cima = casa.AltezzaFacciata;
            var larghezza = casa.Larghezza - config.SpazioTraCornici;
            ConMesh("Tetto", radice, new Vector3(0f, cima, 0f), mesh.Tetto(casa.Larghezza, casa.Profondita), materiali.Coppi, true);
            Appiglio("Gronda sulla strada", radice, new Vector3(0f, cima, config.Gronda), 0f, larghezza, true, config);
            Appiglio("Gronda sul cortile", radice, new Vector3(0f, cima, -casa.Profondita - config.Gronda), ImbardataCortile,
                larghezza, true, config);
        }

        /// <summary>Finestre, porta, cornici, sporto, gronda, soffitto, tetto e cortile dallo stile della casa.</summary>
        void CreaDettagli(Casa casa, Transform radice, StileCasa stile)
        {
            foreach (var pezzo in DettagliCasa.Crea(casa, stile, config, dettagli))
                AggiungiPezzo(radice, pezzo, pezzo.Dettaglio);
        }

        void AggiungiPezzo(Transform radice, DettaglioMesh pezzo, bool dettaglio) =>
            PezziDettaglio.Crea(radice, pezzo, materiali.DaRuolo(pezzo.Ruolo), provvisorie, dettaglio);

        static Mesh Converti(DatiMesh dati, string nome)
        {
            var mesh = new Mesh { name = nome };
            mesh.SetVertices(new List<Vector3>(dati.Vertici));
            mesh.SetNormals(new List<Vector3>(dati.Normali));
            mesh.SetUVs(0, new List<Vector2>(dati.Uv));
            mesh.SetTriangles(new List<int>(dati.Triangoli), 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Le mesh provvisorie dei dettagli servono solo fino all'unione dell'isolato.</summary>
        public void TogliProvvisorie()
        {
            foreach (var m in provvisorie) Object.DestroyImmediate(m);
            provvisorie.Clear();
        }
    }
}
