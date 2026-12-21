using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoApertura
    {
        Porta,
        Banco,
        Finestra,
        Insegna,
        Marcapiano,
    }

    /// <summary>Un'apertura o una fascia della facciata nello spazio locale della casa: X lungo il muro, Y da terra.</summary>
    public readonly struct AperturaCasa
    {
        public readonly TipoApertura Tipo;
        public readonly float X0;
        public readonly float X1;
        public readonly float Y0;
        public readonly float Y1;

        public AperturaCasa(TipoApertura tipo, float x0, float x1, float y0, float y1)
        {
            Tipo = tipo;
            X0 = Mathf.Min(x0, x1);
            X1 = Mathf.Max(x0, x1);
            Y0 = Mathf.Min(y0, y1);
            Y1 = Mathf.Max(y0, y1);
        }

        public bool Interseca(float x0, float x1, float y0, float y1) =>
            x0 < X1 && x1 > X0 && y0 < Y1 && y1 > Y0;
    }

    /// <summary>
    /// Le misure e le posizioni delle aperture di una facciata: le stesse funzioni che le disegnano in
    /// <see cref="DettagliCasa"/>, usate anche per posare l'arredo senza coprirle.
    /// </summary>
    public static class ApertureCasa
    {
        public static float LarghezzaPorta(float larghezza, ConfigCitta citta) =>
            Mathf.Min(citta.LarghezzaPorta, Mathf.Max(0.5f, larghezza - citta.SpazioTraCornici));

        public static float LarghezzaBanco(float larghezzaPorta, ConfigDettagli config) =>
            Mathf.Max(larghezzaPorta, config.LarghezzaBanco);

        public static float[] CentriFinestre(float larghezza, ConfigCitta citta) =>
            Ripartizione.Centri(larghezza, Ripartizione.Numero(larghezza, citta.PassoFinestre));

        public static bool FinestraPianoTerraAmmessa(float x, float larghezzaPorta, ConfigCitta citta, ConfigDettagli config) =>
            Mathf.Abs(x) >= (larghezzaPorta + citta.LarghezzaFinestra) * 0.5f + config.MarginePortaFinestra;

        public static float AltezzaFinestraPiano(ConfigCitta citta, ConfigDettagli config, int piano, int piani) =>
            piano == piani - 1 && piano >= 2 ? citta.AltezzaFinestra * config.FattoreAltezzaUltimoPiano : citta.AltezzaFinestra;

        public static List<AperturaCasa> Aperture(Casa casa, StileCasa stile, ConfigCitta citta, ConfigDettagli dettagli)
        {
            var aperture = new List<AperturaCasa>();
            var larghezzaPorta = LarghezzaPorta(casa.Larghezza, citta);
            aperture.Add(new AperturaCasa(TipoApertura.Porta, -larghezzaPorta * 0.5f, larghezzaPorta * 0.5f, 0f, citta.AltezzaPorta));
            if (stile.Porta == TipoPortaCasa.Bottega)
            {
                var larghezzaBanco = LarghezzaBanco(larghezzaPorta, dettagli);
                aperture.Add(new AperturaCasa(TipoApertura.Banco, -larghezzaBanco * 0.5f, larghezzaBanco * 0.5f, 0f,
                    dettagli.AltezzaBanco));
                if (stile.HaInsegna)
                {
                    var mezzo = Mathf.Max(dettagli.SpessoreInsegna * 0.5f, 0.05f);
                    aperture.Add(new AperturaCasa(TipoApertura.Insegna, -mezzo, mezzo, dettagli.AltezzaInsegnaMinima,
                        dettagli.AltezzaInsegnaMinima + dettagli.AltezzaInsegna));
                }
            }
            var centri = CentriFinestre(casa.Larghezza, citta);
            var mezzoFinestra = citta.LarghezzaFinestra * 0.5f;
            if (!casa.Portico && stile.Finestre.Length > 0 && !string.IsNullOrEmpty(stile.Finestre[0]))
                foreach (var x in centri)
                {
                    if (!FinestraPianoTerraAmmessa(x, larghezzaPorta, citta, dettagli)) continue;
                    aperture.Add(new AperturaCasa(TipoApertura.Finestra, x - mezzoFinestra, x + mezzoFinestra,
                        citta.AltezzaDavanzale, citta.AltezzaDavanzale + citta.AltezzaFinestra));
                }
            for (var piano = 1; piano < casa.Piani; piano++)
            {
                var pavimento = citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano;
                var sporgenza = Mathf.Max(citta.SpessoreCornice * 0.5f, 0.04f);
                aperture.Add(new AperturaCasa(TipoApertura.Marcapiano, -casa.Larghezza * 0.5f, casa.Larghezza * 0.5f,
                    pavimento - sporgenza, pavimento + sporgenza));
                if (stile.Finestre.Length <= piano || string.IsNullOrEmpty(stile.Finestre[piano])) continue;
                var davanzale = pavimento + citta.AltezzaDavanzale;
                var altezza = AltezzaFinestraPiano(citta, dettagli, piano, casa.Piani);
                foreach (var x in centri)
                    aperture.Add(new AperturaCasa(TipoApertura.Finestra, x - mezzoFinestra, x + mezzoFinestra, davanzale,
                        davanzale + altezza));
            }
            if (citta.AltezzaSottotetto > 0f && casa.Piani >= 1)
            {
                var quota = citta.AltezzaPortico + (casa.Piani - 1) * citta.AltezzaPiano;
                var sporgenza = Mathf.Max(citta.SpessoreCornice * 0.5f, 0.04f);
                aperture.Add(new AperturaCasa(TipoApertura.Marcapiano, -casa.Larghezza * 0.5f, casa.Larghezza * 0.5f,
                    quota - sporgenza, quota + sporgenza));
            }
            return aperture;
        }

        /// <summary>Vero se il riquadro dell'edicola tocca un'apertura o la cornice di una finestra.</summary>
        public static bool ToccaEdicola(IReadOnlyList<AperturaCasa> aperture, float x0, float x1, float y0, float y1,
            ConfigDettagli dettagli)
        {
            foreach (var a in aperture)
            {
                var margineX = a.Tipo == TipoApertura.Finestra
                    ? dettagli.LarghezzaArchivolto + dettagli.SporgenzaDavanzale
                    : 0f;
                var basso = a.Tipo == TipoApertura.Finestra ? dettagli.SpessoreDavanzale : 0f;
                var alto = a.Tipo == TipoApertura.Finestra ? dettagli.AltezzaArchivolto : 0f;
                if (a.Interseca(x0, x1, y0, y1)) return true;
                if (a.Tipo != TipoApertura.Finestra) continue;
                if (x0 < a.X1 + margineX && x1 > a.X0 - margineX && y0 < a.Y1 + alto && y1 > a.Y0 - basso) return true;
            }
            return false;
        }
    }
}
