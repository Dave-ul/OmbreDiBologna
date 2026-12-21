using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I sostegni del portico da vedere al posto dei pilastri attuali, dentro lo stesso ingombro
    /// (<c>ConfigCitta.LatoPilastro</c>): palo quadrato di legno su base di selenite con saettoni e architrave
    /// piano, colonna di mattone ottagonale con capitello, colonna di macigno con capitello semplice.
    /// L'origine della mesh sta al centro della base a terra; il capitello chiude alla quota d'imposta.
    /// </summary>
    public static class SostegnoPortico
    {
        public static List<DettaglioMesh> Crea(TipoSostegno tipo, float lato, float imposta, ConfigDettagli config, bool conArchitrave = true)
        {
            if (config == null) throw new ArgumentException("Manca la configurazione dei dettagli.");
            if (lato <= 0f) throw new ArgumentException($"Lato del pilastro non positivo: {lato}.");
            if (imposta <= 0f) throw new ArgumentException($"Imposta non positiva: {imposta}.");
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errori));
            return tipo switch
            {
                TipoSostegno.Legno => Legno(lato, imposta, config, conArchitrave),
                TipoSostegno.Mattone => Colonna(lato, imposta, RuoloMateriale.Mattone, config.AltezzaCapitello, "Colonna di mattone"),
                TipoSostegno.Macigno => Colonna(lato, imposta, RuoloMateriale.Pietra, config.AltezzaCapitelloMacigno, "Colonna di macigno"),
                _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Sostegno sconosciuto."),
            };
        }

        static List<DettaglioMesh> Legno(float lato, float imposta, ConfigDettagli config, bool conArchitrave)
        {
            var pezzi = new List<DettaglioMesh>();
            var meta = lato * 0.5f;
            var baseAltezza = Mathf.Min(config.BaseSelenite, imposta * 0.4f);
            var basamento = new DettaglioMesh { Nome = "Base di selenite", Ruolo = RuoloMateriale.Pietra };
            var prima = baseAltezza * 0.6f;
            var seconda = baseAltezza * 0.4f;
            GeometriaDettagli.Scatola(basamento.Dati, -meta, meta, 0f, prima, -meta, meta,
                fronte: true, retro: true, alto: true, basso: false, destra: true, sinistra: true);
            var metaAlta = meta * 0.85f;
            GeometriaDettagli.Scatola(basamento.Dati, -metaAlta, metaAlta, prima, prima + seconda, -metaAlta, metaAlta,
                fronte: true, retro: true, alto: true, basso: false, destra: true, sinistra: true);
            pezzi.Add(basamento);
            var architraveAltezza = conArchitrave ? Mathf.Min(config.AltezzaArchitraveLegno, imposta - baseAltezza - 0.05f) : 0f;
            if (architraveAltezza < 0f) architraveAltezza = 0f;
            var cimaPalo = imposta - architraveAltezza;
            var palo = new DettaglioMesh { Nome = "Palo di legno", Ruolo = RuoloMateriale.Legno };
            var metaPalo = meta * config.LatoPaloLegno;
            GeometriaDettagli.Scatola(palo.Dati, -metaPalo, metaPalo, baseAltezza, cimaPalo, -metaPalo, metaPalo,
                fronte: true, retro: true, alto: false, basso: false, destra: true, sinistra: true);
            pezzi.Add(palo);
            if (architraveAltezza > 0f)
            {
                var architrave = new DettaglioMesh { Nome = "Architrave piano", Ruolo = RuoloMateriale.Legno };
                GeometriaDettagli.Scatola(architrave.Dati, -meta, meta, cimaPalo, imposta, -meta, meta,
                    fronte: true, retro: true, alto: false, basso: true, destra: true, sinistra: true);
                pezzi.Add(architrave);
            }
            return pezzi;
        }

        static List<DettaglioMesh> Colonna(float lato, float imposta, RuoloMateriale ruoloColonna, float capitelloAltezza, string nome)
        {
            var pezzi = new List<DettaglioMesh>();
            var meta = lato * 0.5f;
            var cimaFusto = Mathf.Max(0f, imposta - Mathf.Min(capitelloAltezza, imposta));
            var colonna = new DettaglioMesh { Nome = nome, Ruolo = ruoloColonna };
            GeometriaDettagli.Ottagono(colonna.Dati, lato, 0f, cimaFusto);
            pezzi.Add(colonna);
            var capitello = new DettaglioMesh { Nome = "Capitello", Ruolo = RuoloMateriale.Pietra };
            GeometriaDettagli.Scatola(capitello.Dati, -meta, meta, cimaFusto, imposta, -meta, meta,
                fronte: true, retro: true, alto: false, basso: true, destra: true, sinistra: true);
            pezzi.Add(capitello);
            return pezzi;
        }
    }
}
