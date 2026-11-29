using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove degli attrezzi: il coltello contro una guardia e poi contro un muro, la bomba di fumo su una guardia in caccia,
    /// il rampino su un tetto e verso il cielo vuoto, il mercante con e senza soldi. Ogni riga aggiunge scelta, scorta, soldi,
    /// guardie accecate, stato dell'arrampicata e ultimo coltello.
    /// </summary>
    public static partial class ProvaGuardie
    {
        /// <summary>A sei metri dalla sentinella, che guarda verso ovest.</summary>
        static readonly Vector3 DavantiAllaSentinellaColtello = new(17.5f, 0f, 0f);
        /// <summary>A dieci metri e mezzo dalla sentinella, per gettare la bomba davanti a lei.</summary>
        static readonly Vector3 DavantiAllaSentinellaFumo = new(13f, 0f, 0f);
        /// <summary>Sotto il bordo del tetto nord (appiglio a 8, 9, 25), guardando in su.</summary>
        static readonly Vector3 DavantiAlTetto = new(8f, 0f, 19f);

        /// <summary>Un giro della telecamera a un tempo dato della prova.</summary>
        sealed class Giro
        {
            public float Da;
            public float Imbardata;
            public float Beccheggio;
        }

        static Giro GiroA(float da, float imbardata, float beccheggio) =>
            new() { Da = da, Imbardata = imbardata, Beccheggio = beccheggio };

        static int prossimoGiro;
        static float inizioSalita = -1f;
        static float tempoSalita = -1f;

        static void AggiungiProgrammiAttrezzi()
        {
            Programmi["attrezzo-coltello"] = new Prova
            {
                Durata = 9f, Partenza = () => DavantiAllaSentinellaColtello, Imbardata = Est, Beccheggio = -5f,
                Guardie = new[] { Sentinella }, Combattimento = true, Attrezzi = true,
                Programma = new[]
                {
                    Premi(0.5f, 0.65f, Key.Digit1), Premi(1f, 1.15f, Key.V), Premi(2f, 2.15f, Key.V),
                },
                // Prima il muro a sud-est (la guardia non è sulla linea), poi la guardia che nel frattempo si è avvicinata a est.
                Giri = new[] { GiroA(1.9f, -45f, -10f) },
            };
            Programmi["attrezzo-fumo"] = new Prova
            {
                Durata = 20f, Partenza = () => DavantiAllaSentinellaFumo, Imbardata = Est, Beccheggio = 25f,
                Guardie = new[] { Sentinella }, Attrezzi = true,
                Programma = new[] { Premi(0.6f, 0.75f, Key.Digit2), Premi(1f, 1.15f, Key.V) },
            };
            Programmi["attrezzo-rampino"] = new Prova
            {
                Durata = 9f, Partenza = () => DavantiAlTetto, Imbardata = 0f, Beccheggio = -30f, Attrezzi = true,
                Programma = new[]
                {
                    Premi(0.5f, 0.65f, Key.Digit3), Premi(1f, 1.15f, Key.V), Premi(3.2f, 4f, Key.W),
                },
            };
            Programmi["attrezzo-rampino-vuoto"] = new Prova
            {
                Durata = 5f, Partenza = () => DavantiAlTetto, Imbardata = 180f, Beccheggio = -30f, Attrezzi = true,
                Programma = new[] { Premi(0.5f, 0.65f, Key.Digit3), Premi(1f, 1.15f, Key.V) },
            };
            Programmi["attrezzo-mercante"] = new Prova
            {
                Durata = 7f, Partenza = () => MercantePiazza.DavantiAlMercante, Imbardata = Ovest, Beccheggio = 0f,
                Attrezzi = true,
                Programma = new[]
                {
                    Premi(0.4f, 0.55f, Key.Digit1), Premi(1f, 1.15f, Key.V), Premi(1.7f, 1.85f, Key.V),
                    Premi(3f, 3.15f, Key.E),
                },
            };
            Programmi["attrezzo-mercante-povero"] = new Prova
            {
                Durata = 7f, Partenza = () => MercantePiazza.DavantiAlMercante, Imbardata = Ovest, Beccheggio = 0f,
                Attrezzi = true, Soldi = 0,
                Programma = new[]
                {
                    Premi(0.4f, 0.55f, Key.Digit1), Premi(1f, 1.15f, Key.V), Premi(1.7f, 1.85f, Key.V),
                    Premi(3f, 3.15f, Key.E),
                },
            };
        }

        /// <summary>Azzera giri e tempi del rampino all'inizio di ogni prova.</summary>
        static void PreparaAttrezzi(Prova prova)
        {
            prossimoGiro = 0;
            inizioSalita = -1f;
            tempoSalita = -1f;
            if (prova.Giri == null) prova.Giri = System.Array.Empty<Giro>();
        }

        /// <summary>Gira la telecamera ai tempi dati: per mirare al tetto o cambiare bersaglio a metà prova.</summary>
        static void ApplicaGiri(ControlloreLucio lucio, Prova prova, float t)
        {
            if (prova.Giri == null) return;
            while (prossimoGiro < prova.Giri.Length && t >= prova.Giri[prossimoGiro].Da)
            {
                var giro = prova.Giri[prossimoGiro++];
                lucio.Telecamera.Orienta(giro.Imbardata, giro.Beccheggio);
            }
        }

        static void AggiornaTempiRampino(ControlloreLucio lucio)
        {
            if (lucio.StatoArrampicata == StatoArrampicata.InSalita && inizioSalita < 0f)
            {
                inizioSalita = Time.time;
                tempoSalita = -1f;
            }
            else if (lucio.StatoArrampicata == StatoArrampicata.Aggrappato && inizioSalita >= 0f && tempoSalita < 0f)
                tempoSalita = Time.time - inizioSalita;
        }

        static string RigaAttrezzi(ControlloreLucio lucio, Prova prova)
        {
            if (!lucio.TryGetComponent<AttrezziLucio>(out var attrezzi) || attrezzi.Scorta == null) return "";
            AggiornaTempiRampino(lucio);
            var scorta = attrezzi.Scorta;
            var notorieta = lucio.GetComponent<NotorietaLucio>();
            var accecate = GuardieDellaProva(prova).Count(g => g.Accecata);
            var senzaVista = string.Join("/", GuardieDellaProva(prova).Select(g => g.SenzaVista.ToString("0.00",
                CultureInfo.InvariantCulture)));
            var nubi = NubiFumo.Nubi.Count(n => n.Attiva(Time.time));
            var interazioni = lucio.TryGetComponent<InterazioniLucio>(out var i) ? i.Fatte : -1;
            var salita = tempoSalita >= 0f ? tempoSalita.ToString("0.00", CultureInfo.InvariantCulture) : "-";
            var testo = string.Format(CultureInfo.InvariantCulture,
                " | attrezzo {0} scorta {1}/{2}/{3} soldi {4} uso {5} usi {6} arrampicata {7} quota {8:0.00} salita {9} " +
                "accecate {10} nubi {11} interazioni {12} senza vista {13}",
                attrezzi.Ruota.Scelto, scorta.Quanti(TipoAttrezzo.Coltelli), scorta.Quanti(TipoAttrezzo.Fumo),
                scorta.Quanti(TipoAttrezzo.Rampino), notorieta != null ? notorieta.Soldi : -1, attrezzi.UltimoUso, attrezzi.Usi,
                lucio.StatoArrampicata, lucio.transform.position.y, salita, accecate, nubi, interazioni, senzaVista);

            var mercante = Object.FindAnyObjectByType<Mercante>();
            if (mercante != null)
                testo += string.Format(CultureInfo.InvariantCulture, " | mercante costo {0} aggiunti {1} spesi {2} ricariche {3}",
                    mercante.UltimoCosto, mercante.UltimiAggiunti, mercante.UltimiSpesi, mercante.Ricariche);

            var coltello = ColtelloLanciato.Ultimo;
            if (coltello != null)
                testo += string.Format(CultureInfo.InvariantCulture, " | ultimo coltello {0} conficcato {1} colpito {2} bersaglio {3}",
                    coltello.Conficcato ? "fermo" : "in volo", coltello.Conficcato, coltello.HaColpito,
                    string.IsNullOrEmpty(coltello.Bersaglio) ? "-" : coltello.Bersaglio);

            return testo + string.Concat(GuardieDellaProva(prova).Select(g => string.Format(CultureInfo.InvariantCulture,
                " | {0} accecata {1} senza vista {2:0.000} nello stato {3:0.00} vede {4:0.000} richiami {5}", g.name,
                g.Accecata, g.SenzaVista, g.TempoNelloStato, g.UltimaVisibilita, g.Richiami)));
        }
    }
}
