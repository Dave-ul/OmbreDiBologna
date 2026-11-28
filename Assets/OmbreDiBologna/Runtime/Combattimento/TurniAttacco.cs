using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come sta una guardia in questo fotogramma, per decidere a chi tocca attaccare.</summary>
    public struct CandidatoTurno
    {
        /// <summary>Id stabile della guardia.</summary>
        public int Id;
        /// <summary>Distanza da Lucio in pianta (m).</summary>
        public float Distanza;
        /// <summary>Può cominciare un attacco: aspetta, non barcolla, non è sbilanciata né abbattuta.</summary>
        public bool Pronta;
        /// <summary>Dal caricamento alla fine del recupero.</summary>
        public bool Attacca;
    }

    /// <summary>
    /// I turni delle guardie: attaccano una alla volta, chi ha il turno lo tiene finché il suo attacco non è finito,
    /// poi si aspetta <see cref="ConfigCombattimento.PausaTraTurni"/> e tocca a chi è stato fermo da più tempo.
    /// </summary>
    public sealed class TurniAttacco
    {
        /// <summary>Nessuna guardia ha il turno.</summary>
        public const int Nessuno = -1;

        readonly ConfigCombattimento config;
        /// <summary>Quando ogni guardia ha lasciato il turno l'ultima volta; chi non c'è non l'ha mai avuto.</summary>
        readonly Dictionary<int, float> ultimoTurno = new();

        float tempo;
        bool haAttaccato;

        public TurniAttacco(ConfigCombattimento config) =>
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));

        /// <summary>La guardia che ha il turno, o <see cref="Nessuno"/>.</summary>
        public int DiTurno { get; private set; } = Nessuno;
        /// <summary>Secondi che mancano prima che il turno si possa ridare.</summary>
        public float Pausa { get; private set; }
        /// <summary>Secondi passati da quando il turno è stato dato.</summary>
        public float TempoNelTurno { get; private set; }
        /// <summary>Turni assegnati in tutto, per le prove.</summary>
        public int TurniDati { get; private set; }

        /// <summary>Fa passare un fotogramma di turni e restituisce la guardia che ha il turno.</summary>
        public int Aggiorna(IReadOnlyList<CandidatoTurno> candidati, float dt)
        {
            tempo += dt;
            Pausa = Mathf.Max(0f, Pausa - dt);
            if (DiTurno != Nessuno)
            {
                TempoNelTurno += dt;
                AggiornaTurno(candidati);
            }
            if (DiTurno == Nessuno && Pausa <= 0f) PrendiTurno(candidati);
            return DiTurno;
        }

        /// <summary>La guardia <paramref name="id"/> lascia il turno, se ce l'ha.</summary>
        public void Fine(int id)
        {
            if (id == DiTurno) Lascia();
        }

        void AggiornaTurno(IReadOnlyList<CandidatoTurno> candidati)
        {
            var indice = Trova(candidati, DiTurno);
            if (indice < 0)
            {
                Lascia();
                return;
            }
            var candidato = candidati[indice];
            if (candidato.Attacca)
            {
                haAttaccato = true;
                return;
            }
            if (haAttaccato || !candidato.Pronta || TempoNelTurno >= config.DurataMassimaTurno) Lascia();
        }

        /// <summary>Dà il turno a chi l'ha avuto meno di recente, a parità a chi sta più vicino; mai avuto viene prima di tutti.</summary>
        void PrendiTurno(IReadOnlyList<CandidatoTurno> candidati)
        {
            if (candidati == null) return;
            var scelto = Nessuno;
            var primo = true;
            var ultimoScelto = 0f;
            var distanzaScelta = 0f;
            var maiScelto = false;
            for (var i = 0; i < candidati.Count; i++)
            {
                var candidato = candidati[i];
                if (!candidato.Pronta) continue;
                var mai = !ultimoTurno.TryGetValue(candidato.Id, out var ultimo);
                if (!primo && !Meglio(mai, ultimo, candidato.Distanza, maiScelto, ultimoScelto, distanzaScelta)) continue;
                primo = false;
                scelto = candidato.Id;
                maiScelto = mai;
                ultimoScelto = ultimo;
                distanzaScelta = candidato.Distanza;
            }
            if (scelto == Nessuno) return;
            DiTurno = scelto;
            TempoNelTurno = 0f;
            haAttaccato = false;
            TurniDati++;
        }

        /// <summary>Preferisce chi non ha mai avuto il turno, poi chi è fermo da più tempo, poi chi sta più vicino.</summary>
        static bool Meglio(bool mai, float ultimo, float distanza, bool maiScelto, float ultimoScelto, float distanzaScelta)
        {
            if (mai != maiScelto) return mai;
            if (ultimo != ultimoScelto) return ultimo < ultimoScelto;
            return distanza < distanzaScelta;
        }

        void Lascia()
        {
            ultimoTurno[DiTurno] = tempo;
            DiTurno = Nessuno;
            Pausa = config.PausaTraTurni;
            TempoNelTurno = 0f;
            haAttaccato = false;
        }

        static int Trova(IReadOnlyList<CandidatoTurno> candidati, int id)
        {
            if (candidati == null) return -1;
            for (var i = 0; i < candidati.Count; i++)
                if (candidati[i].Id == id) return i;
            return -1;
        }
    }
}
