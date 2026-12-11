using System;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quello che il mondo dice ai suggerimenti in un dato momento: le condizioni si leggono nel MonoBehaviour, qui si decide
    /// solo quale abilità merita il prossimo suggerimento. È pura, così le prove non hanno bisogno di una scena.
    /// </summary>
    public struct SituazioneSuggerimenti
    {
        public float SecondiDallInizio;
        public bool SopraUnTetto;
        public bool DavantiAOstacolo;
        public bool InterazioneAVicino;
        public bool GuardiaSospettosa;
        public bool NascondiglioVicino;
        /// <summary>L'obiettivo attivo è un Ascolta o un Segui: prima o poi bisogna accovacciarsi.</summary>
        public bool ObiettivoFurtivo;
        /// <summary>La missione è dalla quarta in poi, dove gli attrezzi servono davvero.</summary>
        public bool MissioneConAttrezzi;
        public bool GuardiaAllaStrada;
        public bool HaSassi;
        public bool GuardiaInCaccia;
        public bool InAcqua;
        public bool TorreScoperta;
        public bool ScortaNonVuota;
        /// <summary>Un dialogo con scelte o una schermata aperta: il suggerimento aspetterebbe.</summary>
        public bool Fermo;
    }

    /// <summary>
    /// La scelta del suggerimento: si guarda prima ciò che serve subito (muoversi, l'acqua, una guardia che attacca) e poi il
    /// resto. Di ogni condizione si dicono anche le abilità collegate (sul tetto servono corsa libera e salto), e chi chiama
    /// prende la prima che non è ancora stata mostrata.
    /// </summary>
    public static class RegoleSuggerimenti
    {
        /// <summary>Quanto si aspetta dall'inizio prima di dire come ci si muove.</summary>
        public const float AttesaIniziale = 2f;

        /// <summary>Passato questo tempo dall'inizio, se nessuna torre è stata osservata, si mostra la mappa.</summary>
        public const float AttesaMappa = 60f;

        /// <summary>
        /// La prima abilità da suggerire in questa situazione, o <see cref="Abilita.Nessuna"/> se non c'è niente da dire o
        /// sono già state viste tutte; <paramref name="visto"/> dice quali sono già comparse. Si comincia sempre dal
        /// movimento e dallo sguardo (dopo <see cref="AttesaIniziale"/>), anche su un tetto: gli ostacoli arrivano dopo.
        /// </summary>
        public static Abilita PrimaNonVista(in SituazioneSuggerimenti situazione, Func<Abilita, bool> visto)
        {
            if (situazione.Fermo) return Abilita.Nessuna;
            var giaVisto = visto ?? (_ => false);
            var basiViste = giaVisto(Abilita.Muoversi) && giaVisto(Abilita.Guardarsi);
            if (!basiViste)
            {
                // Nei primi secondi si guarda la città senza suggerimenti; poi vengono movimento e sguardo, uno alla volta.
                return situazione.SecondiDallInizio >= AttesaIniziale
                    ? giaVisto(Abilita.Muoversi) ? Abilita.Guardarsi : Abilita.Muoversi
                    : Abilita.Nessuna;
            }
            if (situazione.InAcqua && !giaVisto(Abilita.Nuoto)) return Abilita.Nuoto;
            if (situazione.GuardiaInCaccia)
            {
                if (!giaVisto(Abilita.Attacco)) return Abilita.Attacco;
                if (!giaVisto(Abilita.Parata)) return Abilita.Parata;
                if (!giaVisto(Abilita.Schivata)) return Abilita.Schivata;
            }
            // Una guardia sospettosa viene prima di tutto; sul tetto della partenza servono invece prima corsa libera e salto,
            // e la furtività arriva quando c'è un nascondiglio vicino o l'obiettivo la chiede.
            var furtivitaSubito = situazione.GuardiaSospettosa;
            var furtivitaPresto = situazione.NascondiglioVicino || situazione.ObiettivoFurtivo;
            if (furtivitaSubito)
            {
                if (!giaVisto(Abilita.Accovacciata)) return Abilita.Accovacciata;
                if (!giaVisto(Abilita.Nascondersi)) return Abilita.Nascondersi;
            }
            if (situazione.SopraUnTetto || situazione.DavantiAOstacolo)
            {
                if (!giaVisto(Abilita.CorsaLibera)) return Abilita.CorsaLibera;
                if (!giaVisto(Abilita.Salto)) return Abilita.Salto;
            }
            if (furtivitaPresto)
            {
                if (!giaVisto(Abilita.Accovacciata)) return Abilita.Accovacciata;
                if (!giaVisto(Abilita.Nascondersi)) return Abilita.Nascondersi;
            }
            if (situazione.InterazioneAVicino && !giaVisto(Abilita.Interagisci)) return Abilita.Interagisci;
            if (situazione.GuardiaAllaStrada && situazione.HaSassi && !giaVisto(Abilita.Distrazioni))
                return Abilita.Distrazioni;
            if (situazione.TorreScoperta || situazione.SecondiDallInizio >= AttesaMappa)
                if (!giaVisto(Abilita.Mappa))
                    return Abilita.Mappa;
            // Gli attrezzi (coltelli, fumo, rampino) arrivano con Nerina nella missione 4; prima servono solo se una
            // guardia è addosso e c'è qualcosa nella scorta.
            if (situazione.ScortaNonVuota && (situazione.MissioneConAttrezzi || situazione.GuardiaInCaccia) &&
                !giaVisto(Abilita.Attrezzi))
                return Abilita.Attrezzi;
            return Abilita.Nessuna;
        }
    }
}
