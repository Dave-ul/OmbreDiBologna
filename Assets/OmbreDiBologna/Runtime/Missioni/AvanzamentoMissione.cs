using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'avanzamento di una missione, senza scena: riceve il mondo a ogni fotogramma, tiene l'obiettivo attivo e decide quando
    /// passare al successivo, quando la missione è riuscita e quando è fallita. Finita (riuscita o fallita) non cambia più niente;
    /// il primo motivo di fallimento vince.
    /// </summary>
    public sealed class AvanzamentoMissione
    {
        public Missione Missione { get; }

        public StatoMissione Stato { get; private set; } = StatoMissione.InCorso;
        /// <summary><see cref="CondizioneFallimento.Nessuna"/> finché la missione non fallisce.</summary>
        public CondizioneFallimento Motivo { get; private set; } = CondizioneFallimento.Nessuna;
        public int IndiceObiettivo { get; private set; }
        /// <summary>Secondi dall'inizio o dalla ripresa.</summary>
        public float Tempo { get; private set; }
        /// <summary>Secondi passati di fila dentro il raggio dell'Ascolta attivo; uscire lo azzera.</summary>
        public float SecondiAscolto { get; private set; }
        /// <summary>Secondi dall'inizio dell'obiettivo attivo; si azzera a ogni cambio, ripresa e ricomincio.</summary>
        public float SecondiObiettivo { get; private set; }

        /// <summary>Null a missione finita o senza obiettivi (dati non validi: <see cref="Missione.Valida"/> lo dice prima).</summary>
        public ObiettivoMissione ObiettivoCorrente =>
            Missione.Obiettivi != null && IndiceObiettivo >= 0 && IndiceObiettivo < Missione.Obiettivi.Count
                ? Missione.Obiettivi[IndiceObiettivo]
                : null;

        public event Action<int> ObiettivoCompletato;
        public event Action MissioneRiuscita;
        public event Action<CondizioneFallimento> MissioneFallita;

        public AvanzamentoMissione(Missione missione) =>
            Missione = missione != null ? missione : throw new ArgumentNullException(nameof(missione));

        public void Aggiorna(float dt, in StatoMondoMissione mondo)
        {
            if (Stato != StatoMissione.InCorso) return;
            var obiettivo = ObiettivoCorrente;
            if (obiettivo == null) return;

            var passo = Mathf.Max(0f, dt);
            Tempo += passo;
            SecondiObiettivo += passo;

            // Il tempo limite dell'obiettivo vale da solo: non serve elencarlo fra i suoi fallimenti.
            if (obiettivo.TempoLimite > 0f && SecondiObiettivo >= obiettivo.TempoLimite)
            {
                Fallisci(CondizioneFallimento.TempoScaduto);
                return;
            }

            if (ProvaFallimenti(Missione.Fallimenti, obiettivo, mondo)) return;
            if (ProvaFallimenti(obiettivo.Fallimenti, obiettivo, mondo)) return;

            // Nel Segui perdere il bersaglio è un fallimento del tipo, non una condizione da elencare ogni volta.
            if (obiettivo.Tipo == TipoObiettivo.Segui && !mondo.BersaglioArrivato && FuoriDistanza(obiettivo, mondo))
            {
                Fallisci(CondizioneFallimento.BersaglioPerso);
                return;
            }

            if (Avanzato(obiettivo, mondo, passo)) Completa();
        }

        /// <summary>Riprende da un obiettivo salvato; falso se quell'indice non esiste (e allora non cambia niente).</summary>
        public bool Riprendi(int indice)
        {
            var obiettivi = Missione.Obiettivi;
            if (obiettivi == null || indice < 0 || indice >= obiettivi.Count) return false;
            IndiceObiettivo = indice;
            Stato = StatoMissione.InCorso;
            Motivo = CondizioneFallimento.Nessuna;
            Tempo = 0f;
            SecondiAscolto = 0f;
            SecondiObiettivo = 0f;
            return true;
        }

        public void Ricomincia() => Riprendi(0);

        bool ProvaFallimenti(System.Collections.Generic.List<CondizioneFallimento> condizioni, ObiettivoMissione obiettivo,
            in StatoMondoMissione mondo)
        {
            if (condizioni == null) return false;
            foreach (var condizione in condizioni)
            {
                if (!Scattata(condizione, obiettivo, mondo)) continue;
                Fallisci(condizione);
                return true;
            }
            return false;
        }

        bool Scattata(CondizioneFallimento condizione, ObiettivoMissione obiettivo, in StatoMondoMissione mondo) => condizione switch
        {
            CondizioneFallimento.LucioSconfitto => mondo.LucioSconfitto,
            CondizioneFallimento.Avvistato => mondo.LucioVisto,
            CondizioneFallimento.Allarme => mondo.Allarme,
            CondizioneFallimento.BersaglioUcciso => !mondo.BersaglioVivo,
            CondizioneFallimento.BersaglioPerso => obiettivo.Tipo == TipoObiettivo.Segui && FuoriDistanza(obiettivo, mondo),
            CondizioneFallimento.TempoScaduto => Missione.HaTempoLimite && Tempo >= Missione.TempoLimite,
            CondizioneFallimento.CorteoDisturbato => mondo.GuardieInseguono > 0 &&
                                                      mondo.DistanzaInseguitoriDalPapa <= obiettivo.RaggioCorteo,
            _ => false,
        };

        bool Avanzato(ObiettivoMissione obiettivo, in StatoMondoMissione mondo, float dt)
        {
            switch (obiettivo.Tipo)
            {
                case TipoObiettivo.Raggiungi:
                    // Il bersaglio in cima a una torre non si raggiunge restando in strada sotto di esso.
                    var inQuota = obiettivo.DislivelloMassimo <= 0f ||
                                  mondo.PosizioneLucio.y >= mondo.PosizioneBersaglio.y - obiettivo.DislivelloMassimo;
                    return inQuota && (!obiettivo.SenzaInseguitori || mondo.GuardieInseguono <= 0) &&
                           DistanzaInPianta(mondo.PosizioneLucio, mondo.PosizioneBersaglio) <= obiettivo.Raggio;

                case TipoObiettivo.Ascolta:
                    if (FuoriDistanza(obiettivo, mondo))
                    {
                        SecondiAscolto = 0f;
                        return false;
                    }
                    if (obiettivo.UsaDialogo) return DialogoConcluso(mondo, obiettivo.IdDialogo);
                    SecondiAscolto += dt;
                    return SecondiAscolto >= obiettivo.Durata;

                case TipoObiettivo.Segui:
                    return mondo.BersaglioArrivato;

                case TipoObiettivo.Elimina:
                    return !mondo.BersaglioVivo;

                case TipoObiettivo.Ruba:
                    return string.Equals(mondo.OggettoRubato, obiettivo.IdBersaglio, StringComparison.Ordinal);

                case TipoObiettivo.Fuggi:
                    return AlLuogoDiFuga(obiettivo, mondo) || FuoriDalleRicerche(obiettivo, mondo);

                case TipoObiettivo.Parla:
                    return DialogoConcluso(mondo, obiettivo.IdDialogo);

                default:
                    return false;
            }
        }

        static bool AlLuogoDiFuga(ObiettivoMissione obiettivo, in StatoMondoMissione mondo) =>
            !string.IsNullOrWhiteSpace(obiettivo.IdBersaglio) &&
            DistanzaInPianta(mondo.PosizioneLucio, mondo.PosizioneBersaglio) <= obiettivo.Raggio;

        static bool FuoriDalleRicerche(ObiettivoMissione obiettivo, in StatoMondoMissione mondo) =>
            mondo.GuardieInseguono <= 0 && mondo.DistanzaGuardieInseguono > obiettivo.Raggio;

        static bool FuoriDistanza(ObiettivoMissione obiettivo, in StatoMondoMissione mondo) =>
            DistanzaInPianta(mondo.PosizioneLucio, mondo.PosizioneBersaglio) > obiettivo.Raggio;

        /// <summary>Vero se quel dialogo è fra quelli finiti in questo fotogramma.</summary>
        static bool DialogoConcluso(in StatoMondoMissione mondo, string id)
        {
            if (string.IsNullOrWhiteSpace(id) || mondo.DialoghiConclusi == null) return false;
            foreach (var concluso in mondo.DialoghiConclusi)
                if (string.Equals(concluso, id, StringComparison.Ordinal)) return true;
            return false;
        }

        static float DistanzaInPianta(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void Completa()
        {
            var completato = IndiceObiettivo;
            IndiceObiettivo++;
            SecondiAscolto = 0f;
            SecondiObiettivo = 0f;
            ObiettivoCompletato?.Invoke(completato);
            if (IndiceObiettivo < Missione.Obiettivi.Count) return;
            Stato = StatoMissione.Riuscita;
            MissioneRiuscita?.Invoke();
        }

        void Fallisci(CondizioneFallimento motivo)
        {
            Stato = StatoMissione.Fallita;
            Motivo = motivo;
            MissioneFallita?.Invoke(motivo);
        }
    }
}
