using UnityEngine;
using static OmbreDiBologna.Editor.PezziCasa;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Una casa a schiera nello spazio locale della facciata: piano terra arretrato dietro il portico ad archi (o, senza
    /// portico, sul filo della strada con il portone),
    /// piani sopra con marcapiani e finestre, tetto in coppi con le gronde come appigli, comignolo o altana.
    /// </summary>
    public sealed class CostruttoreCasa
    {
        const float RilievoFinestre = 0.04f;
        const float ImbardataCortile = 180f;

        readonly ConfigCitta config;
        readonly MaterialiCitta materiali;
        readonly CatalogoMesh mesh;

        public CostruttoreCasa(ConfigCitta config, MaterialiCitta materiali, CatalogoMesh mesh)
        {
            this.config = config;
            this.materiali = materiali;
            this.mesh = mesh;
        }

        public Transform Crea(Casa casa, Transform genitore)
        {
            var radice = new GameObject($"Casa {casa.Fronte}-{casa.Indice} ({casa.Piani} piani)") { isStatic = true }.transform;
            radice.SetParent(genitore, false);
            radice.SetPositionAndRotation(casa.Origine, casa.Rotazione);
            var tinta = materiali.Tinte[casa.Tinta];
            CreaCorpo(casa, radice, tinta);
            if (casa.Portico) CreaPortico(casa, radice, tinta);
            else CreaPortone(casa, radice);
            CreaFacciata(casa, radice);
            CreaTetto(casa, radice);
            var sopra = new SopraIlTetto(config, materiali);
            if (casa.HaComignolo) sopra.Comignolo(casa, radice, tinta);
            if (casa.HaAltana) sopra.Altana(casa, radice);
            return radice;
        }

        void CreaCorpo(Casa casa, Transform radice, Material tinta)
        {
            var w = casa.Larghezza;
            var d = casa.Profondita;
            var portico = config.AltezzaPortico;
            var arretramento = casa.Portico ? config.ProfonditaPortico : 0f;
            Blocco("Piano terra", radice, new Vector3(0f, portico * 0.5f, -(d + arretramento) * 0.5f),
                new Vector3(w, portico, d - arretramento), tinta, true);
            Blocco("Porta", radice, new Vector3(0f, config.AltezzaPorta * 0.5f, -arretramento + RilievoFinestre * 0.25f),
                new Vector3(config.LarghezzaPorta, config.AltezzaPorta, RilievoFinestre), materiali.Legno, false);
            var sopra = casa.AltezzaFacciata - portico;
            if (sopra <= 0f) return;
            Blocco("Piani", radice, new Vector3(0f, portico + sopra * 0.5f, -d * 0.5f), new Vector3(w, sopra, d), tinta, true);
        }

        /// <summary>Pilastri sul filo della strada, pannelli ad arco tra l'uno e l'altro, capitelli come appigli.</summary>
        void CreaPortico(Casa casa, Transform radice, Material tinta)
        {
            var lato = config.LatoPilastro;
            var altezza = config.AltezzaPortico;
            var pilastri = Portico.Pilastri(casa.Larghezza, config.PassoArchi, lato, casa.PrimaDelFronte, casa.UltimaDelFronte);
            var archi = pilastri.Length - 1;
            var imposte = new float[archi];
            for (var i = 0; i < archi; i++)
            {
                var luce = pilastri[i + 1] - pilastri[i] - lato;
                imposte[i] = Portico.Imposta(luce, altezza, config.FasciaSopraArchi);
                var centro = (pilastri[i] + pilastri[i + 1]) * 0.5f;
                ConMesh($"Arco {i}", radice, new Vector3(centro, imposte[i], 0f), mesh.Arco(luce, altezza - imposte[i]), tinta, false);
            }
            // L'ultimo pilastro è il primo della casa dopo, tranne in coda al fronte.
            var propri = casa.UltimaDelFronte ? pilastri.Length : archi;
            for (var i = 0; i < propri; i++)
            {
                var x = pilastri[i];
                Blocco($"Pilastro {i}", radice, new Vector3(x, altezza * 0.5f, -lato * 0.5f), new Vector3(lato, altezza, lato), tinta, true);
                var imposta = imposte[Mathf.Min(i, archi - 1)];
                Appiglio($"Capitello {i}", radice, new Vector3(x, imposta, config.SporgenzaCornice), 0f, lato, false, config, materiali.Pietra);
            }
        }

        /// <summary>Senza portico: l'architrave del portone, sopra la porta, è il primo appiglio da terra.</summary>
        void CreaPortone(Casa casa, Transform radice)
        {
            var quota = config.AltezzaPorta + config.SpessoreCornice;
            var larghezza = Mathf.Min(config.LarghezzaPorta + config.SpazioTraCornici * 2f, casa.Larghezza - config.SpazioTraCornici);
            Appiglio("Architrave del portone", radice, new Vector3(0f, quota, config.SporgenzaCornice), 0f, larghezza, false, config, materiali.Cornice);
        }

        /// <summary>Per ogni piano sopra il portico: marcapiano, finestre con davanzale e architrave; poi la cornice del sottotetto.</summary>
        void CreaFacciata(Casa casa, Transform radice)
        {
            var sporgenza = config.SporgenzaCornice;
            var finestre = Ripartizione.Centri(casa.Larghezza, Ripartizione.Numero(casa.Larghezza, config.PassoFinestre));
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
                    Blocco($"Finestra {piano}-{f}", radice, new Vector3(x, davanzale + config.AltezzaFinestra * 0.5f, 0f),
                        new Vector3(config.LarghezzaFinestra, config.AltezzaFinestra, RilievoFinestre), materiali.Atlante, false);
                    Appiglio($"Davanzale {piano}-{f}", radice, new Vector3(x, davanzale, sporgenza), 0f, larghezzaDavanzali, false,
                        config, materiali.Cornice);
                    Appiglio($"Architrave {piano}-{f}", radice, new Vector3(x, architrave, sporgenza), 0f, larghezzaDavanzali, false,
                        config, materiali.Cornice);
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
    }
}
